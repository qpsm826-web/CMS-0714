using System.Net;
using System.Net.Http.Json;
using CMS.API.Models;
using Moq;

namespace CMS.API.Tests.Endpoints;

/// <summary>End-to-end tests of the FeaturedPromoItem HTTP surface: routes, verbs, payloads,
/// status codes — including the week + training-center filter, the slot-move endpoint, the
/// slot-occupied 409, and the PromoCode lookup on LookupsController.</summary>
public class FeaturedPromoItemsEndpointTests : IClassFixture<AppRoleApiFactory>
{
    private readonly AppRoleApiFactory _factory;
    private readonly HttpClient _client;

    public FeaturedPromoItemsEndpointTests(AppRoleApiFactory factory)
    {
        _factory = factory;
        _factory.FeaturedPromoItems.Reset();
        _client = factory.CreateClient();
    }

    private static FeaturedPromoItem Slot1() => new()
    {
        Pkid = 1,
        ScheduleOn = new DateOnly(2026, 3, 16),
        TrainingCenterPkid = 1,
        Slot = 1,
        PromotionPkid = 100,
        Topic = "成為能 AI 協作的程式設計師",
        Description = "轉職就業養成班",
        PromoCode = "20251204_SkillTrainAI"
    };

    private static FeaturedPromoItemRequest Slot1Request() => new()
    {
        Pkid = 0,
        ScheduleOn = new DateOnly(2026, 3, 16),
        TrainingCenterPkid = 1,
        Slot = 1,
        PromotionPkid = 100,
        Topic = "成為能 AI 協作的程式設計師",
        Description = "轉職就業養成班"
    };

    [Fact]
    public async Task GetFeaturedPromoItems_Returns200WithList()
    {
        _factory.FeaturedPromoItems.Setup(r => r.GetAllAsync()).ReturnsAsync([Slot1()]);

        var response = await _client.GetAsync("/api/featuredpromoitems");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<List<FeaturedPromoItem>>();
        Assert.Equal("20251204_SkillTrainAI", Assert.Single(items!).PromoCode);
    }

    [Fact]
    public async Task PostQuery_SendsTrainingCenterAndOneWeekRange_Returns200()
    {
        FeaturedPromoItemQuery? received = null;
        _factory.FeaturedPromoItems
            .Setup(r => r.QueryAsync(It.IsAny<FeaturedPromoItemQuery>()))
            .Callback<FeaturedPromoItemQuery>(q => received = q)
            .ReturnsAsync([Slot1()]);

        var response = await _client.PostAsJsonAsync("/api/featuredpromoitems/query", new FeaturedPromoItemQuery
        {
            TrainingCenterPkid = 1,
            ScheduleOnFrom = new DateOnly(2026, 3, 16),
            ScheduleOnTo = new DateOnly(2026, 3, 22)
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(received);
        Assert.Equal((short)1, received!.TrainingCenterPkid);
        Assert.Equal(new DateOnly(2026, 3, 16), received.ScheduleOnFrom);
        Assert.Equal(new DateOnly(2026, 3, 22), received.ScheduleOnTo);
    }

    [Fact]
    public async Task GetById_Missing_Returns404()
    {
        _factory.FeaturedPromoItems.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((FeaturedPromoItem?)null);

        var response = await _client.GetAsync("/api/featuredpromoitems/99");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Post_EmptySlot_Returns201WithLocationHeader()
    {
        _factory.FeaturedPromoItems
            .Setup(r => r.SlotTakenAsync(It.IsAny<DateOnly>(), It.IsAny<short>(), It.IsAny<byte>(), 0))
            .ReturnsAsync(false);
        _factory.FeaturedPromoItems
            .Setup(r => r.CreateAsync(It.IsAny<FeaturedPromoItemRequest>()))
            .ReturnsAsync(Slot1());

        var response = await _client.PostAsJsonAsync("/api/featuredpromoitems", Slot1Request());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains("/api/featuredpromoitems/1", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Post_OccupiedSlot_Returns409()
    {
        _factory.FeaturedPromoItems
            .Setup(r => r.SlotTakenAsync(It.IsAny<DateOnly>(), It.IsAny<short>(), It.IsAny<byte>(), 0))
            .ReturnsAsync(true);

        var response = await _client.PostAsJsonAsync("/api/featuredpromoitems", Slot1Request());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Post_MissingRequiredFields_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/api/featuredpromoitems", new { topic = "", description = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Put_TakesPkidFromBody_Returns200()
    {
        FeaturedPromoItemRequest? received = null;
        _factory.FeaturedPromoItems
            .Setup(r => r.SlotTakenAsync(It.IsAny<DateOnly>(), It.IsAny<short>(), It.IsAny<byte>(), It.IsAny<int>()))
            .ReturnsAsync(false);
        _factory.FeaturedPromoItems
            .Setup(r => r.UpdateAsync(It.IsAny<FeaturedPromoItemRequest>()))
            .Callback<FeaturedPromoItemRequest>(req => received = req)
            .ReturnsAsync(Slot1());

        var request = Slot1Request();
        request.Pkid = 1;

        var response = await _client.PutAsJsonAsync("/api/featuredpromoitems", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, received!.Pkid);
    }

    [Fact]
    public async Task PostMove_Existing_Returns204()
    {
        _factory.FeaturedPromoItems.Setup(r => r.MoveSlotAsync(1, 1)).ReturnsAsync(true);

        var response = await _client.PostAsJsonAsync("/api/featuredpromoitems/1/move", new FeaturedPromoItemMoveRequest { Direction = 1 });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        _factory.FeaturedPromoItems.Verify(r => r.MoveSlotAsync(1, 1), Times.Once);
    }

    [Fact]
    public async Task Delete_Existing_Returns204()
    {
        _factory.FeaturedPromoItems.Setup(r => r.DeleteAsync(1)).ReturnsAsync(true);

        var response = await _client.DeleteAsync("/api/featuredpromoitems/1");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    // ---------- Lookups used by the board ----------

    [Fact]
    public async Task GetLookupTrainingCenters_Returns200WithTabs()
    {
        _factory.Lookups.Reset();
        _factory.Lookups.Setup(r => r.GetTrainingCentersAsync()).ReturnsAsync([
            new TrainingCenterLookup { Pkid = 1, Name = "台北" },
            new TrainingCenterLookup { Pkid = 2, Name = "新竹" }
        ]);

        var response = await _client.GetAsync("/api/lookups/training-centers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var centers = await response.Content.ReadFromJsonAsync<List<TrainingCenterLookup>>();
        Assert.Equal(2, centers!.Count);
        Assert.Equal("台北", centers[0].Name);
    }

    [Fact]
    public async Task GetLookupPromotionByCode_Existing_Returns200WithPkid()
    {
        _factory.Lookups.Reset();
        _factory.Lookups.Setup(r => r.GetPromotionByCodeAsync("20251204_SkillTrainAI")).ReturnsAsync(
            new PromotionLookup
            {
                Pkid = 100,
                PromoCode = "20251204_SkillTrainAI",
                Topic = "成為能 AI 協作的程式設計師",
                Description = "轉職就業養成班"
            });

        var response = await _client.GetAsync("/api/lookups/promotions/20251204_SkillTrainAI");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var promotion = await response.Content.ReadFromJsonAsync<PromotionLookup>();
        Assert.Equal(100, promotion!.Pkid);
    }

    [Fact]
    public async Task GetLookupPromotionByCode_Unknown_Returns404()
    {
        _factory.Lookups.Reset();
        _factory.Lookups.Setup(r => r.GetPromotionByCodeAsync("nope")).ReturnsAsync((PromotionLookup?)null);

        var response = await _client.GetAsync("/api/lookups/promotions/nope");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
