using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SaaS.Infrastructure.Authentication;
using SaaS.Modules.Audit;
using SaaS.Modules.Audit.Data;
using SaaS.Modules.Catalog;
using SaaS.Modules.Catalog.Data;
using SaaS.Modules.Orders;
using SaaS.Modules.Orders.ApplySaleDraft;
using SaaS.Modules.Orders.Data;
using SaaS.Shared.Constants;

namespace SaaS.Integration.Tests;

public sealed class OrdersPostgresTests
{
    private const string Register = "/api/pos/sale-drafts";
    private const string Commands = Register + "/commands";

    [Fact]
    public async Task Cashiers_stack_products_preserve_people_and_tip_and_atomically_swap_register_tickets()
    {
        var connection = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var app = new OrdersPostgresFixture(connection);
        var shop = await app.CreateShopAsync();
        var differentShop = await app.CreateShopAsync();
        var cashier = await app.AddCashierAsync(shop.TenantId);
        var secondCashier = await app.AddCashierAsync(shop.TenantId);
        using var owner = await app.SignInAsync(shop.TenantId, shop.Owner);
        using var first = await app.SignInAsync(shop.TenantId, cashier);
        using var second = await app.SignInAsync(shop.TenantId, secondCashier);
        using var foreign = await app.SignInAsync(differentShop.TenantId, differentShop.Owner);
        var rate = await app.AddRateAsync(shop, "Test tax", 10m);
        var product = await app.AddCatalogItemAsync(shop, "Shampoo", 10.05m, rate);
        var otherProduct = await app.AddCatalogItemAsync(shop, "Oil gift set", 2m, rate);
        var service = await app.AddCatalogItemAsync(shop, "Gift wrapping", 20m, rate, CatalogItemType.Service);
        var extra = await app.AddCatalogItemAsync(shop, "Ribbon", 0m, rate);
        var foreignItem = await app.AddCatalogItemAsync(differentShop, "Foreign catalog item", 2m,
            await app.AddRateAsync(differentShop, "Foreign rate", 0m));

        var customerId = Guid.NewGuid();
        using var customer = await first.PostAsJsonAsync("/api/clients", new
        {
            requestId = customerId, fullName = "Fictional Customer", email = "customer@example.test", phone = "+55 11 5555-0112"
        });
        Assert.Equal(HttpStatusCode.Created, customer.StatusCode);
        var oldProvider = await CreateStaffAsync(owner, "Aline Example");
        var otherProvider = await CreateStaffAsync(owner, "Beto Example");

        await CheckAsync(SendAsync(first, Cmd(0, "AddItem", catalog: foreignItem)), HttpStatusCode.NotFound);
        var firstAdd = Cmd(0, "AddItem", catalog: product);
        var state = await ApplyAsync(first, firstAdd);
        Assert.Equal(1, state.Version);
        Assert.Equal(1, (await ApplyAsync(first, firstAdd)).AppliedVersion);
        state = await ApplyAsync(first, Cmd(state.Version, "AddItem", catalog: otherProduct));
        state = await ApplyAsync(first, Cmd(state.Version, "AddItem", catalog: product));
        var basket = Assert.IsType<SaleDraftResponse>(state.Active);
        Assert.Equal([2, 1], basket.Lines.Select(line => line.Quantity).ToArray());
        Assert.Equal(24.32m, basket.Total);
        Assert.Equal(11.06m, basket.Lines[0].UnitPrice);
        state = await ApplyAsync(first, Cmd(state.Version, "AddItem", catalog: service));
        state = await ApplyAsync(first, Cmd(state.Version, "AddItem", catalog: service));
        var serviceLines = state.Active!.Lines.Where(line => line.Type == "Service").ToArray();
        Assert.Equal(2, serviceLines.Length);
        Assert.NotEqual(serviceLines[0].Id, serviceLines[1].Id);
        Assert.All(serviceLines, line => Assert.Equal(oldProvider, line.Provider!.Id));
        state = await ApplyAsync(first, Cmd(state.Version, "SetProvider", line: serviceLines[1].Id, staff: otherProvider));
        state = await ApplyAsync(first, Cmd(state.Version, "SetCustomer", customer: customerId));
        state = await ApplyAsync(first, Cmd(state.Version, "SetTip", tipMode: "percent", tipValue: 15m));
        Assert.Equal(oldProvider, state.Active!.Tip.Recipient!.Id);
        state = await ApplyAsync(first, Cmd(state.Version, "SetTipRecipient", staff: otherProvider));
        state = await ApplyAsync(first, Cmd(state.Version, "AddItem", catalog: extra));
        var saved = state.Active!;
        Assert.Equal(62.10m, saved.Subtotal);
        Assert.Equal(6.22m, saved.Tax);
        Assert.Equal(6m, saved.Tip.Amount);
        Assert.Equal(74.32m, saved.Total);
        Assert.Equal(customerId, saved.Customer!.Id);
        Assert.Null(saved.Customer.Email);

        var parkCommand = Cmd(state.Version, "Park");
        state = await ApplyAsync(first, parkCommand);
        Assert.Null(state.Active);
        var identified = Assert.Single(state.Parked);
        Assert.Equal(saved.Id, identified.Id);
        Assert.Equal("Fictional Customer", identified.CustomerName);
        Assert.Equal(["Shampoo", "Oil gift set", "Gift wrapping"], identified.ItemNames);
        Assert.Equal(6, identified.UnitCount);
        var parkedVersion = state.Version;

        await CheckAsync(SendAsync(foreign, Cmd(0, "Resume", parked: identified.Id)), HttpStatusCode.NotFound);
        await CheckAsync(SendAsync(foreign, Cmd(0, "Discard", parked: identified.Id)), HttpStatusCode.NotFound);
        await CheckAsync(SendAsync(second, parkCommand), HttpStatusCode.Conflict);
        var walkIn = await ApplyAsync(second, Cmd(state.Version, "AddItem", catalog: otherProduct));
        Assert.Null(walkIn.Active!.Customer);

        var overtakenReplay = await ApplyAsync(first, parkCommand);
        Assert.Equal(parkedVersion, overtakenReplay.AppliedVersion);
        Assert.Equal(walkIn.Version, overtakenReplay.Version);
        Assert.Equal(walkIn.Active.Id, overtakenReplay.Active!.Id);
        await CheckAsync(SendAsync(first, parkCommand with { Kind = "Clear" }), HttpStatusCode.Conflict);
        await CheckAsync(SendAsync(first, Cmd(parkedVersion, "AddItem", catalog: product)), HttpStatusCode.Conflict);

        state = await ApplyAsync(second, Cmd(walkIn.Version, "Resume", parked: identified.Id));
        Assert.Equal(saved.Id, state.Active!.Id);
        Assert.Equal(otherProvider, state.Active.Tip.Recipient!.Id);
        Assert.Equal(oldProvider, state.Active.Lines[2].Provider!.Id);
        Assert.Equal(otherProvider, state.Active.Lines[3].Provider!.Id);
        Assert.Equal(walkIn.Active.Id, Assert.Single(state.Parked).Id);
        Assert.Equal(74.32m, (await ReadAsync(first)).Active!.Total);

        state = await ApplyAsync(second, Cmd(state.Version, "Park"));
        await CheckAsync(owner.DeleteAsync($"/api/clients/{customerId}?expectedVersion=1"), HttpStatusCode.NoContent);
        await CheckAsync(owner.DeleteAsync($"/api/staff/{oldProvider}?expectedVersion=1"), HttpStatusCode.NoContent);
        app.InterruptNextCustomerLookup();
        await CheckAsync(first.GetAsync(Register), HttpStatusCode.InternalServerError);

        await using var proofScope = app.Services.CreateAsyncScope();
        var db = proofScope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        Assert.True(db.Database.IsNpgsql());
        Assert.False(db.Database.HasPendingModelChanges());
        var stored = await db.SaleRegisters.AsNoTracking().SingleAsync(entry => entry.TenantId == shop.TenantId);
        Assert.Equal(state.Version, stored.Version);
        Assert.Contains("Fictional Customer", stored.Snapshot, StringComparison.Ordinal);
        Assert.DoesNotContain("customer@example.test", stored.Snapshot, StringComparison.Ordinal);
        Assert.DoesNotContain("staff@example.test", stored.Snapshot, StringComparison.Ordinal);

        var refreshed = await ReadAsync(first);
        Assert.True(refreshed.PeopleDetached);
        Assert.Equal(state.Version, refreshed.Version);
        Assert.Null(Assert.Single(refreshed.Parked, ticket => ticket.Id == identified.Id).CustomerName);
        state = await ApplyAsync(first, Cmd(refreshed.Version, "Resume", parked: identified.Id));
        Assert.True(state.PeopleDetached);
        Assert.Null(state.Active!.Customer);
        Assert.Null(state.Active.Lines[2].Provider);
        Assert.Equal(otherProvider, state.Active.Lines[3].Provider!.Id);
        Assert.Equal(otherProvider, state.Active.Tip.Recipient!.Id);
        Assert.Equal(74.32m, state.Active.Total);

        state = await ApplyAsync(first, Cmd(state.Version, "Discard", parked: walkIn.Active.Id));
        Assert.Empty(state.Parked);
        state = await ApplyAsync(first, Cmd(state.Version, "Clear"));
        Assert.Null(state.Active);
        Assert.Empty(state.Parked);

        state = await ApplyAsync(first, Cmd(state.Version, "AddItem", catalog: extra));
        state = await ApplyAsync(first, Cmd(state.Version, "SetTip", tipMode: "percent", tipValue: 15m));
        Assert.Equal(0m, state.Active!.Tip.Amount);
        Assert.Null(state.Active.Tip.Recipient);
        state = await ApplyAsync(first, Cmd(state.Version, "AddItem", catalog: otherProduct));
        Assert.Equal(0.30m, state.Active!.Tip.Amount);
        Assert.Equal(otherProvider, state.Active.Tip.Recipient!.Id);
    }

    [Theory]
    [InlineData(false, "100.00", "10.00", "20.00")]
    [InlineData(true, "90.91", "9.09", "18.18")]
    public async Task Location_price_mode_and_review_return_current_prices_and_preserve_unavailable_lines(
        bool includesTax, string expectedNet, string expectedTax, string expectedTip)
    {
        var connection = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var app = new OrdersPostgresFixture(connection);
        var shop = await app.CreateShopAsync(includesTax);
        using var owner = await app.SignInAsync(shop.TenantId, shop.Owner);
        var rate = await app.AddRateAsync(shop, "Original rate", 10m);
        var sameRate = await app.AddRateAsync(shop, "Replacement rate", 10m);
        var item = await app.AddCatalogItemAsync(shop, "Sample product", 100m, rate);
        var noRate = await app.AddCatalogItemAsync(shop, "Missing tax", 100m, null);
        var giftInstrument = await app.AddCatalogItemAsync(shop, "A gift card instrument", 100m, null, CatalogItemType.GiftCard);

        await CheckAsync(SendAsync(owner, Cmd(0, "ReviewTotals")), HttpStatusCode.BadRequest);
        await CheckAsync(SendAsync(owner, Cmd(0, "Park")), HttpStatusCode.BadRequest);
        await CheckAsync(SendAsync(owner, Cmd(0, "AddItem", catalog: noRate)), HttpStatusCode.BadRequest);
        await CheckAsync(SendAsync(owner, Cmd(0, "AddItem", catalog: giftInstrument)), HttpStatusCode.BadRequest);

        var state = await ApplyAsync(owner, Cmd(0, "AddItem", catalog: item));
        Assert.Equal(decimal.Parse(expectedNet, System.Globalization.CultureInfo.InvariantCulture), state.Active!.Subtotal);
        Assert.Equal(decimal.Parse(expectedTax, System.Globalization.CultureInfo.InvariantCulture), state.Active.Tax);
        Assert.Equal(includesTax, state.Active.PricesIncludeTax);
        var line = Assert.Single(state.Active.Lines);
        state = await ApplyAsync(owner, Cmd(state.Version, "ChangeQuantity", line: line.Id, delta: 1));
        state = await ApplyAsync(owner, Cmd(state.Version, "SetTip", tipMode: "percent", tipValue: 20m));
        var expectedAtTwentyPercent = decimal.Parse(expectedTip, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(expectedAtTwentyPercent * 2, state.Active!.Tip.Amount);
        state = await ApplyAsync(owner, Cmd(state.Version, "SetTip", tipMode: "percent", tipValue: 20m));
        Assert.Equal("none", state.Active!.Tip.Mode);
        state = await ApplyAsync(owner, Cmd(state.Version, "SetTip", tipMode: "amount", tipValue: 2.30m));
        Assert.Equal(2.30m, state.Active!.Tip.Amount);
        var oldTotal = state.Active.Total;

        await using var scope = app.Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var row = catalog.CatalogItems.Where(row => row.Id == item && row.TenantId == shop.TenantId);
        Assert.Equal(1, await row.ExecuteUpdateAsync(update => update.SetProperty(row => row.TaxRateId, sameRate)));
        state = await ApplyAsync(owner, Cmd(state.Version, "ReviewTotals"));
        Assert.True(state.Active!.PricingChanged);
        Assert.Equal(oldTotal, state.Active.Total);

        Assert.Equal(1, await row.ExecuteUpdateAsync(update => update.SetProperty(row => row.DisplayAmount, 120m)));
        state = await ApplyAsync(owner, Cmd(state.Version, "ReviewTotals"));
        Assert.True(state.Active!.PricingChanged);
        Assert.Equal(includesTax ? 242.30m : 266.30m, state.Active.Total);
        var repriced = state.Active.Total;

        Assert.Equal(1, await row.ExecuteUpdateAsync(update => update.SetProperty(row => row.IsAvailable, false)));
        state = await ApplyAsync(owner, Cmd(state.Version, "ReviewTotals"));
        Assert.False(Assert.Single(state.Active!.Lines).Available);
        Assert.Equal(repriced, state.Active.Total);
        await CheckAsync(SendAsync(owner, Cmd(state.Version, "ChangeQuantity", line: line.Id, delta: 1)), HttpStatusCode.BadRequest);
        state = await ApplyAsync(owner, Cmd(state.Version, "ChangeQuantity", line: line.Id, delta: -1));
        Assert.Equal(1, Assert.Single(state.Active!.Lines).Quantity);
        state = await ApplyAsync(owner, Cmd(state.Version, "ChangeQuantity", line: line.Id, delta: -1));
        Assert.Empty(state.Active!.Lines);
        Assert.Equal(0, state.Active.Total);
        await CheckAsync(SendAsync(owner, Cmd(state.Version, "ReviewTotals")), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Simultaneous_writes_and_failed_audit_leave_one_committed_command_and_deny_lost_access()
    {
        var connection = await IntegrationPostgresFixture.PrepareDatabaseAsync("catalog");
        await using var app = new OrdersPostgresFixture(connection);
        var shop = await app.CreateShopAsync();
        var cashier = await app.AddCashierAsync(shop.TenantId);
        using var owner = await app.SignInAsync(shop.TenantId, shop.Owner);
        using var member = await app.SignInAsync(shop.TenantId, cashier);
        using var debug = app.Client(shop.TenantId);
        debug.DefaultRequestHeaders.Add(HeaderNames.DebugUserId, shop.Owner.Id);
        debug.DefaultRequestHeaders.Add(HeaderNames.DebugPlatformRole, PlatformRole.User.ToString());
        await CheckAsync(debug.GetAsync(Register), HttpStatusCode.Unauthorized);
        await CheckAsync(SendAsync(debug, Cmd(0, "Clear")), HttpStatusCode.Unauthorized);

        var unconfigured = await app.CreateShopAsync(hasRegister: false);
        using var unconfiguredUser = await app.SignInAsync(unconfigured.TenantId, unconfigured.Owner);
        using var missingRegister = await unconfiguredUser.GetAsync(Register);
        Assert.Equal(HttpStatusCode.BadRequest, missingRegister.StatusCode);
        var invalid = await missingRegister.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEmpty(invalid.GetProperty("errors").GetProperty("register").EnumerateArray());

        var assistedContext = new PlatformAccessContext("support-operator", shop.Owner.Id, PlatformRole.Support, PlatformRole.User,
            Guid.NewGuid(), shop.TenantId);
        await using var assistedHost = new OrdersPostgresFixture(connection, assistedContext);
        using var assisted = await assistedHost.SignInAsync(shop.TenantId, shop.Owner);
        await CheckAsync(assisted.GetAsync(Register), HttpStatusCode.Forbidden);
        await CheckAsync(SendAsync(assisted, Cmd(0, "Clear")), HttpStatusCode.Forbidden);

        var item = await app.AddCatalogItemAsync(shop, "Concurrency fixture", 10m, await app.AddRateAsync(shop, "Zero", 0m));
        var first = Cmd(0, "AddItem", catalog: item);
        app.InterruptNextAuditWrite();
        await CheckAsync(SendAsync(owner, first), HttpStatusCode.InternalServerError);
        Assert.Equal(0, (await ReadAsync(owner)).Version);

        var second = Cmd(0, "AddItem", catalog: item);
        var concurrent = await Task.WhenAll(SendAsync(owner, first), SendAsync(member, second));
        using var ownerResponse = concurrent[0];
        using var memberResponse = concurrent[1];
        Assert.Single(concurrent, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(concurrent, response => response.StatusCode == HttpStatusCode.Conflict);
        var replay = ownerResponse.IsSuccessStatusCode ? await ApplyAsync(owner, first) : await ApplyAsync(member, second);
        Assert.Equal(1, replay.AppliedVersion);
        Assert.Equal(1, Assert.Single(replay.Active!.Lines).Quantity);
        await app.DeactivateMembershipAsync(shop.TenantId, cashier.Id);
        await CheckAsync(member.GetAsync(Register), HttpStatusCode.Forbidden);
        await CheckAsync(SendAsync(member, Cmd(1, "Clear")), HttpStatusCode.Forbidden);

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var journal = await db.SaleDraftCommands.AsNoTracking().Where(command => command.TenantId == shop.TenantId).ToListAsync();
        Assert.Equal(ownerResponse.IsSuccessStatusCode ? first.CommandId : second.CommandId, Assert.Single(journal).CommandId);
        var audit = await scope.ServiceProvider.GetRequiredService<AuditDbContext>().AuditEvents.AsNoTracking()
            .Where(row => row.TenantId == shop.TenantId && row.Action.StartsWith("orders.")).ToListAsync();
        var success = Assert.Single(audit);
        Assert.Equal(AuditActions.SaleDraftUpdated, success.Action);
        Assert.Equal(1, (await ReadAsync(owner)).Version);
        Assert.Equal(AuditOutcome.Succeeded.ToString(), success.Outcome);
        Assert.NotEmpty(success.CorrelationId);
        Assert.Null(success.TargetUserId);
    }

    private static ApplySaleDraftRequest Cmd(long version, string kind, Guid? catalog = null, Guid? line = null,
        Guid? customer = null, Guid? staff = null, Guid? parked = null, int? delta = null, string? tipMode = null,
        decimal? tipValue = null) => new(Guid.NewGuid(), version, kind, catalog, line, customer, staff, parked, delta, tipMode, tipValue);

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, ApplySaleDraftRequest command) =>
        client.PostAsJsonAsync(Commands, command);

    private static async Task<SaleRegisterResponse> ApplyAsync(HttpClient client, ApplySaleDraftRequest command)
    {
        using var result = await SendAsync(client, command);
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        return Assert.IsType<SaleRegisterResponse>(await result.Content.ReadFromJsonAsync<SaleRegisterResponse>());
    }

    private static async Task<SaleRegisterResponse> ReadAsync(HttpClient client) =>
        Assert.IsType<SaleRegisterResponse>(await client.GetFromJsonAsync<SaleRegisterResponse>(Register));

    private static async Task CheckAsync(Task<HttpResponseMessage> operation, HttpStatusCode expected)
    {
        using var result = await operation;
        Assert.Equal(expected, result.StatusCode);
    }

    private static async Task<Guid> CreateStaffAsync(HttpClient client, string name)
    {
        var id = Guid.NewGuid();
        using var result = await client.PostAsJsonAsync("/api/staff", new { requestId = id, fullName = name, email = "staff@example.test" });
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        return id;
    }
}
