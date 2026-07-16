using System.Data;
using CMS.API.Models;
using Dapper;
using Microsoft.AspNetCore.Http;

namespace CMS.API.Auditing;

/// <summary>
/// Cross-cutting writer that records ONE dbo.RowAudit row per business-table change. It is fully
/// generic — the shape of the audited entity is discovered by reflection, so a single instance
/// serves every repository. Repositories call the <c>LogInsertAsync</c> / <c>LogUpdateAsync</c> /
/// <c>LogDeleteAsync</c> connection/transaction overloads after a successful write.
///
/// The reflection logic is split from the DB insert (the <c>Build*</c> methods and the static
/// helpers are pure) so it is unit-testable without a database or an HTTP request.
/// </summary>
public class RowAuditWriter
{
    /// <summary>ActionDesc column is varchar(1000); longer values are truncated to fit.</summary>
    public const int MaxActionDescLength = 1000;

    /// <summary>UserName column is nvarchar(100); the JWT name can be longer, so it is truncated to fit.</summary>
    public const int MaxUserNameLength = 100;

    /// <summary>PrimaryKeyValues column is nvarchar(100); truncated defensively to fit.</summary>
    public const int MaxPrimaryKeyValuesLength = 100;

    private const string FallbackUserName = "system";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public RowAuditWriter(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// Record an insert on the caller's own connection/transaction, so the audit row commits (or
    /// rolls back) atomically with the change. Repositories always audit on their write transaction.
    /// </summary>
    public Task LogInsertAsync<T>(string tableName, T entity, IDbConnection conn, IDbTransaction? tx = null) =>
        InsertAsync(BuildInsert(tableName, entity), conn, tx);

    /// <summary>
    /// Record an update on the caller's own connection/transaction, describing exactly which
    /// properties changed between <paramref name="before"/> and <paramref name="after"/>. When
    /// nothing changed, no row is written.
    /// </summary>
    public Task LogUpdateAsync<T>(string tableName, T before, T after, IDbConnection conn, IDbTransaction? tx = null)
    {
        var audit = BuildUpdate(tableName, before, after);
        return audit is null ? Task.CompletedTask : InsertAsync(audit, conn, tx);
    }

    /// <summary>Record a delete on the caller's own connection/transaction (see the insert overload).</summary>
    public Task LogDeleteAsync<T>(string tableName, T entity, IDbConnection conn, IDbTransaction? tx = null) =>
        InsertAsync(BuildDelete(tableName, entity), conn, tx);

    /// <summary>Build (but do not persist) the audit row for an insert.</summary>
    public RowAudit BuildInsert<T>(string tableName, T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return new RowAudit
        {
            TableName = tableName,
            UserName = ResolveUserName(),
            PrimaryKeyValues = PrimaryKeyValue(entity),
            ActionType = "Insert",
            ActionDesc = Truncate(FirstStringPropertyValue(entity), MaxActionDescLength),
            DateTime = DateTime.Now
        };
    }

    /// <summary>Build the audit row for a delete (same description rule as insert).</summary>
    public RowAudit BuildDelete<T>(string tableName, T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return new RowAudit
        {
            TableName = tableName,
            UserName = ResolveUserName(),
            PrimaryKeyValues = PrimaryKeyValue(entity),
            ActionType = "Delete",
            ActionDesc = Truncate(FirstStringPropertyValue(entity), MaxActionDescLength),
            DateTime = DateTime.Now
        };
    }

    /// <summary>
    /// Build the audit row for an update, or <c>null</c> when no property changed (so the caller
    /// skips writing a row).
    /// </summary>
    public RowAudit? BuildUpdate<T>(string tableName, T before, T after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);

        var changed = ChangedProperties(before, after);
        if (changed.Count == 0)
        {
            return null;
        }

        return new RowAudit
        {
            TableName = tableName,
            UserName = ResolveUserName(),
            PrimaryKeyValues = PrimaryKeyValue(after),
            ActionType = "Update",
            ActionDesc = Truncate(string.Join(", ", changed), MaxActionDescLength),
            DateTime = DateTime.Now
        };
    }

    /// <summary>
    /// The signed-in user's UserName, read from the current request's JWT ("userName" claim, set at
    /// login), falling back to <c>ClaimTypes.Name</c> and finally "system" when unauthenticated.
    /// </summary>
    public string ResolveUserName()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userName = user?.FindFirst("userName")?.Value
            ?? user?.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;
        // Truncate to the column width so an over-long name can never fail the audit insert (which
        // runs inside the write transaction, so a failure would roll back the business write).
        return Truncate(string.IsNullOrWhiteSpace(userName) ? FallbackUserName : userName, MaxUserNameLength)!;
    }

    /// <summary>The entity's <c>pkid</c> property value (case-insensitive) as a string (truncated to
    /// the column width), or "".</summary>
    public static string PrimaryKeyValue(object entity)
    {
        var prop = entity.GetType().GetProperties()
            .FirstOrDefault(p => string.Equals(p.Name, "pkid", StringComparison.OrdinalIgnoreCase));
        return Truncate(prop?.GetValue(entity)?.ToString(), MaxPrimaryKeyValuesLength) ?? string.Empty;
    }

    /// <summary>
    /// The value of the entity's FIRST string-typed property in declaration order (a Name / Title /
    /// Code field), or <c>null</c> when the entity has none. <c>GetProperties()</c> returns
    /// declared members in metadata order, which matches source declaration order for these flat
    /// entity classes.
    /// </summary>
    public static string? FirstStringPropertyValue(object entity)
    {
        var prop = entity.GetType().GetProperties()
            .FirstOrDefault(p => p.PropertyType == typeof(string));
        return prop?.GetValue(entity) as string;
    }

    /// <summary>
    /// The names of the properties whose value differs between <paramref name="before"/> and
    /// <paramref name="after"/>, compared property by property in declaration order. Empty when
    /// nothing changed. Only column-like properties are compared — <c>string</c> and value types;
    /// navigation objects and child collections (reference types) are skipped, since they are not
    /// real columns and reference-equality would flag them as changed on every update.
    /// </summary>
    public static IReadOnlyList<string> ChangedProperties(object before, object after)
    {
        var changed = new List<string>();
        foreach (var prop in before.GetType().GetProperties())
        {
            if (!prop.CanRead || prop.GetIndexParameters().Length > 0 || !IsAuditableColumn(prop.PropertyType))
            {
                continue;
            }

            if (!Equals(prop.GetValue(before), prop.GetValue(after)))
            {
                changed.Add(prop.Name);
            }
        }
        return changed;
    }

    /// <summary>A property maps to a real column when it is a <c>string</c> or any value type
    /// (int, bool, byte, DateOnly, decimal, enums, and their nullables) — not a nav object or list.</summary>
    private static bool IsAuditableColumn(Type type) => type == typeof(string) || type.IsValueType;

    /// <summary>Trim <paramref name="value"/> to at most <paramref name="maxLength"/> characters.</summary>
    public static string? Truncate(string? value, int maxLength) =>
        value is not null && value.Length > maxLength ? value[..maxLength] : value;

    private const string InsertSql = """
        INSERT INTO dbo.RowAudit (TableName, UserName, PrimaryKeyValues, ActionType, ActionDesc, [DateTime])
        VALUES (@TableName, @UserName, @PrimaryKeyValues, @ActionType, @ActionDesc, @DateTime)
        """;

    private static Task InsertAsync(RowAudit audit, IDbConnection conn, IDbTransaction? tx) =>
        conn.ExecuteAsync(new CommandDefinition(InsertSql, audit, tx));
}
