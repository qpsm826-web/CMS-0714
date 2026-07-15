using System.Data;
using CMS.API.Data;
using CMS.API.Models;
using Dapper;

namespace CMS.API.Repositories;

public class FeaturedPromoItemRepository : IFeaturedPromoItemRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public FeaturedPromoItemRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    // Promotion_pkid is NOT NULL, so the join is inner and PromoCode is always present — a flat
    // column rather than a nav object, so there is no multi-map splitOn to get wrong.
    private const string SelectList = """
        SELECT  f.pkid                AS Pkid,
                f.ScheduleOn          AS ScheduleOn,
                f.TrainingCenter_pkid AS TrainingCenterPkid,
                f.Slot                AS Slot,
                f.Promotion_pkid      AS PromotionPkid,
                f.Topic               AS Topic,
                f.Description         AS Description,
                p.PromoCode           AS PromoCode
        FROM    dbo.FeaturedPromoItem f
        JOIN    dbo.Promotion2 p ON p.pkid = f.Promotion_pkid
        """;

    private const string OrderBy = " ORDER BY f.ScheduleOn ASC, f.Slot ASC";

    public async Task<IEnumerable<FeaturedPromoItem>> GetAllAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<FeaturedPromoItem>($"{SelectList}{OrderBy}");
    }

    public async Task<IEnumerable<FeaturedPromoItem>> QueryAsync(FeaturedPromoItemQuery query)
    {
        var where = new List<string>();
        var parameters = new DynamicParameters();

        if (query.TrainingCenterPkid.HasValue)
        {
            where.Add("f.TrainingCenter_pkid = @TrainingCenterPkid");
            parameters.Add("TrainingCenterPkid", query.TrainingCenterPkid.Value);
        }

        if (query.ScheduleOnFrom.HasValue)
        {
            where.Add("f.ScheduleOn >= @ScheduleOnFrom");
            parameters.Add("ScheduleOnFrom", query.ScheduleOnFrom.Value);
        }

        if (query.ScheduleOnTo.HasValue)
        {
            where.Add("f.ScheduleOn <= @ScheduleOnTo");
            parameters.Add("ScheduleOnTo", query.ScheduleOnTo.Value);
        }

        var sql = SelectList
            + (where.Count > 0 ? $" WHERE {string.Join(" AND ", where)}" : string.Empty)
            + OrderBy;

        using var conn = _connectionFactory.CreateConnection();
        return await conn.QueryAsync<FeaturedPromoItem>(sql, parameters);
    }

    public async Task<FeaturedPromoItem?> GetByIdAsync(int pkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        var items = await conn.QueryAsync<FeaturedPromoItem>(
            $"{SelectList} WHERE f.pkid = @Pkid", new { Pkid = pkid });
        return items.SingleOrDefault();
    }

    public async Task<FeaturedPromoItem> CreateAsync(FeaturedPromoItemRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();

        // pkid is IDENTITY — inserted without the column, read back via SCOPE_IDENTITY().
        var newPkid = await conn.ExecuteScalarAsync<int>("""
            INSERT INTO dbo.FeaturedPromoItem
                (ScheduleOn, TrainingCenter_pkid, Slot, Promotion_pkid, Topic, Description)
            VALUES
                (@ScheduleOn, @TrainingCenterPkid, @Slot, @PromotionPkid, @Topic, @Description);
            SELECT CAST(SCOPE_IDENTITY() AS int);
            """,
            RequestParameters(request));

        return (await GetByIdAsync(newPkid))!;
    }

    public async Task<FeaturedPromoItem?> UpdateAsync(FeaturedPromoItemRequest request)
    {
        using var conn = _connectionFactory.CreateConnection();

        // pkid is IDENTITY and immutable — the pkid comes from the body, only the payload updates.
        var affected = await conn.ExecuteAsync("""
            UPDATE dbo.FeaturedPromoItem
            SET    ScheduleOn          = @ScheduleOn,
                   TrainingCenter_pkid = @TrainingCenterPkid,
                   Slot                = @Slot,
                   Promotion_pkid      = @PromotionPkid,
                   Topic               = @Topic,
                   Description         = @Description
            WHERE  pkid = @Pkid
            """,
            RequestParameters(request));

        return affected == 0 ? null : await GetByIdAsync(request.Pkid);
    }

    public async Task<bool> DeleteAsync(int pkid)
    {
        // Nothing references FeaturedPromoItem, so there are no dependents to orphan.
        using var conn = _connectionFactory.CreateConnection();
        var affected = await conn.ExecuteAsync(
            "DELETE FROM dbo.FeaturedPromoItem WHERE pkid = @Pkid", new { Pkid = pkid });
        return affected > 0;
    }

    public async Task<bool> SlotTakenAsync(DateOnly scheduleOn, short trainingCenterPkid, byte slot, int excludePkid)
    {
        using var conn = _connectionFactory.CreateConnection();
        var count = await conn.ExecuteScalarAsync<int>("""
            SELECT COUNT(1)
            FROM   dbo.FeaturedPromoItem
            WHERE  ScheduleOn = @ScheduleOn
              AND  TrainingCenter_pkid = @TrainingCenterPkid
              AND  Slot = @Slot
              AND  pkid <> @ExcludePkid
            """,
            new
            {
                ScheduleOn = scheduleOn,
                TrainingCenterPkid = trainingCenterPkid,
                Slot = slot,
                ExcludePkid = excludePkid
            });
        return count > 0;
    }

    public async Task<bool> MoveSlotAsync(int pkid, int direction)
    {
        using var conn = _connectionFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        var item = await conn.QuerySingleOrDefaultAsync<(DateOnly ScheduleOn, short TrainingCenterPkid, byte Slot)?>(
            "SELECT ScheduleOn, TrainingCenter_pkid AS TrainingCenterPkid, Slot FROM dbo.FeaturedPromoItem WHERE pkid = @Pkid",
            new { Pkid = pkid }, tx);

        if (item is null)
        {
            tx.Rollback();
            return false;
        }

        var current = item.Value;
        var newSlot = current.Slot + Math.Sign(direction);
        if (newSlot < 1 || newSlot > 3)
        {
            // Already at a boundary — nothing to do, but the row does exist.
            tx.Commit();
            return true;
        }

        var sibling = await conn.QuerySingleOrDefaultAsync<int?>("""
            SELECT pkid
            FROM   dbo.FeaturedPromoItem
            WHERE  ScheduleOn = @ScheduleOn
              AND  TrainingCenter_pkid = @TrainingCenterPkid
              AND  Slot = @NewSlot
            """,
            new { current.ScheduleOn, current.TrainingCenterPkid, NewSlot = (byte)newSlot }, tx);

        if (sibling is null)
        {
            await conn.ExecuteAsync(
                "UPDATE dbo.FeaturedPromoItem SET Slot = @NewSlot WHERE pkid = @Pkid",
                new { NewSlot = (byte)newSlot, Pkid = pkid }, tx);
        }
        else
        {
            // Swap via a temporary slot (0) so the unique (date, center, slot) key never collides.
            await conn.ExecuteAsync(
                "UPDATE dbo.FeaturedPromoItem SET Slot = 0 WHERE pkid = @Pkid",
                new { Pkid = pkid }, tx);
            await conn.ExecuteAsync(
                "UPDATE dbo.FeaturedPromoItem SET Slot = @OldSlot WHERE pkid = @SiblingPkid",
                new { OldSlot = current.Slot, SiblingPkid = sibling.Value }, tx);
            await conn.ExecuteAsync(
                "UPDATE dbo.FeaturedPromoItem SET Slot = @NewSlot WHERE pkid = @Pkid",
                new { NewSlot = (byte)newSlot, Pkid = pkid }, tx);
        }

        tx.Commit();
        return true;
    }

    private static object RequestParameters(FeaturedPromoItemRequest request) => new
    {
        request.Pkid,
        request.ScheduleOn,
        request.TrainingCenterPkid,
        request.Slot,
        request.PromotionPkid,
        request.Topic,
        request.Description
    };
}
