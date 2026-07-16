using System.Data;
using CMS.API.Data;
using Dapper;
using Microsoft.Data.Sqlite;

namespace CMS.API.Tests.Auditing;

/// <summary>
/// An in-memory SQLite database that stands in for the SQL Server <c>dbo</c> schema so a real
/// Dapper repository can be exercised without a database server. The business tables and
/// <c>dbo.RowAudit</c> live in a shared-cache in-memory database attached under the alias
/// <c>dbo</c>, which is exactly how the repositories qualify their SQL (<c>dbo.PublishStatus</c>,
/// <c>dbo.RowAudit</c>). Each handed-out connection is a real <see cref="SqliteConnection"/> so
/// Dapper's async path (which casts to <see cref="System.Data.Common.DbConnection"/>) works, and
/// transactions commit/roll back exactly as they would against SQL Server.
/// </summary>
internal sealed class SqliteAuditTestDb : IDbConnectionFactory, IDisposable
{
    // Private per-connection "main" db; everything the repositories touch lives in the shared "dbo".
    private const string MainConnectionString = "Data Source=:memory:";

    private readonly string _dboUri;
    private readonly SqliteConnection _keeper;

    public SqliteAuditTestDb(string schema)
    {
        // Unique shared-cache name per instance so parallel test classes stay isolated.
        _dboUri = $"file:cms_audit_{Guid.NewGuid():N}?mode=memory&cache=shared";

        // The keeper holds the shared "dbo" database alive for the lifetime of this test db.
        _keeper = OpenConnection();
        using var cmd = _keeper.CreateCommand();
        cmd.CommandText = schema;
        cmd.ExecuteNonQuery();
    }

    public IDbConnection CreateConnection() => new DboSqliteConnection(MainConnectionString, _dboUri);

    /// <summary>Rows currently in <c>dbo.RowAudit</c>, oldest first.</summary>
    public IReadOnlyList<AuditRow> ReadAudits()
    {
        using var conn = OpenConnection();
        return conn.Query<AuditRow>("""
            SELECT TableName, UserName, PrimaryKeyValues, ActionType, ActionDesc
            FROM   dbo.RowAudit
            ORDER BY pkid
            """).ToList();
    }

    /// <summary>Row count of a <c>dbo</c> business table, for asserting a write was rolled back.
    /// Uses the test db's own connection (like <see cref="ReadAudits"/>), which stays reliable after
    /// a repository transaction fails.</summary>
    public long CountRows(string table)
    {
        using var conn = OpenConnection();
        return conn.ExecuteScalar<long>($"SELECT COUNT(1) FROM dbo.{table}");
    }

    private SqliteConnection OpenConnection()
    {
        var conn = new DboSqliteConnection(MainConnectionString, _dboUri);
        conn.Open();
        return conn;
    }

    public void Dispose() => _keeper.Dispose();

    /// <summary>A snapshot of one dbo.RowAudit row for assertions.</summary>
    public sealed record AuditRow(string TableName, string UserName, string PrimaryKeyValues, string ActionType, string? ActionDesc);

    /// <summary>
    /// A <see cref="SqliteConnection"/> that attaches the shared "dbo" database on open, so
    /// <c>dbo.*</c> table references resolve. Attaching on open (rather than eagerly) lets the
    /// connection be handed out closed — repositories call <c>Open()</c>, Dapper calls
    /// <c>OpenAsync()</c>; both funnel through here.
    /// </summary>
    private sealed class DboSqliteConnection : SqliteConnection
    {
        private readonly string _dboUri;

        public DboSqliteConnection(string connectionString, string dboUri) : base(connectionString) => _dboUri = dboUri;

        public override void Open()
        {
            if (State == ConnectionState.Open)
            {
                return;
            }
            base.Open();
            Attach();
        }

        public override async Task OpenAsync(CancellationToken cancellationToken)
        {
            if (State == ConnectionState.Open)
            {
                return;
            }
            await base.OpenAsync(cancellationToken);
            Attach();
        }

        private void Attach()
        {
            using var cmd = CreateCommand();
            cmd.CommandText = $"ATTACH DATABASE '{_dboUri}' AS dbo";
            cmd.ExecuteNonQuery();
        }
    }
}
