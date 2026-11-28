using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Delivery.Application.Common.Interfaces;
using Delivery.ContractTests.Finance;
using Delivery.ContractTests.Infrastructure;
using Delivery.ContractTests.Routes;
using Microsoft.Extensions.DependencyInjection;

namespace Delivery.ContractTests.Referential;

/// <summary>
/// Fonctionnalités paramétrables : une fonctionnalité cachée ferme ses écritures (404) et garde ses lectures ;
/// RÈGLE D'ARGENT : une livraison, une clôture de caisse RF- et une facture client donnent les mêmes montants quel
/// que soit le profil, fonctionnalité monétaire par fonctionnalité monétaire.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class FeaturesContractTests(ApiFactory factory)
{
    private static readonly string[] MoneyFeatures = ["proClients", "codPayouts", "vat", "cheques", "pettyCash", "transferOrders", "courierSalary", "courierStock", "bl", "cartons"];

    private string Today => factory.Services.GetRequiredService<IClock>().Today();

    private static Task<HttpResponseMessage> SetAsync(HttpClient admin, object body) => admin.PutAsJsonAsync("/api/settings/features", body);

    /// <summary>Une livraison, sa caisse RF- confirmée, puis sa facture émise : tous les montants qui en sortent.</summary>
    private async Task<IReadOnlyList<long>> ScenarioAsync()
    {
        var (world, _, phone, parcel) = await RemittancesContractTests.DeliveredAsync(factory);
        var remittance = (await (await phone.GetAsync("/api/courier/me/remittance")).JsonAsync()).GetProperty("remittance");
        var code = remittance.GetProperty("code").GetString()!;
        var item = remittance.GetProperty("items")[0];
        var amounts = new List<long> { remittance.GetProperty("expectedNet").GetInt64() };
        foreach (var property in item.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.Number).OrderBy(p => p.Name, StringComparer.Ordinal))
        {
            amounts.Add(property.Value.GetInt64());
        }
        (await phone.PostAsync("/api/courier/me/remittance/close", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var confirmed = await (await world.Admin.PostAsync($"/api/remittances/{code}/confirm", null)).JsonAsync();
        amounts.Add(confirmed.GetProperty("amount").GetInt64());

        var invoice = (await (await world.Admin.PostAsJsonAsync("/api/invoices", new { clientId = world.Merchant.Id, agencyId = world.Agency.Id })).JsonAsync()).GetProperty("code").GetString()!;
        var filled = await (await world.Admin.PostAsJsonAsync($"/api/invoices/{invoice}/parcels", new { parcelIds = new[] { parcel.Id } })).JsonAsync();
        var line = filled.GetProperty("lines")[0];
        foreach (var name in new[] { "codAmount", "deliveryFee", "vatAmount", "netDue" }) amounts.Add(line.GetProperty(name).GetInt64());
        var issued = await (await world.Admin.PostAsJsonAsync($"/api/invoices/{invoice}/issue", new { dueAt = Today })).JsonAsync();
        foreach (var name in new[] { "totalCod", "totalDeliveryFee", "totalVat", "totalDue" })
        {
            if (issued.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number) amounts.Add(value.GetInt64());
        }
        return amounts;
    }

    [Fact]
    public async Task Hiding_a_money_feature_never_changes_a_delivery_a_cash_closing_or_an_invoice()
    {
        var admin = (await DeliveryNotesContractTests.WorldAsync(factory)).Admin;
        try
        {
            (await SetAsync(admin, new { profile = "complet" })).StatusCode.ShouldBe(HttpStatusCode.OK);
            var reference = await ScenarioAsync();
            reference.Count.ShouldBeGreaterThan(8);
            foreach (var feature in MoneyFeatures)
            {
                (await SetAsync(admin, new { disabled = new[] { feature } })).StatusCode.ShouldBe(HttpStatusCode.OK);
                (await ScenarioAsync()).ShouldBe(reference, $"fonctionnalité cachée : {feature}");
            }
            (await SetAsync(admin, new { profile = "essentiel-wimo" })).StatusCode.ShouldBe(HttpStatusCode.OK);
            (await ScenarioAsync()).ShouldBe(reference, "profil Essentiel Wimo");
        }
        finally
        {
            await SetAsync(admin, new { profile = "complet" });
        }
    }

    [Fact]
    public async Task A_hidden_feature_closes_its_writes_keeps_its_reads_and_reaches_every_client()
    {
        var world = await DeliveryNotesContractTests.WorldAsync(factory);
        var admin = world.Admin;
        try
        {
            var initial = await (await admin.GetAsync("/api/settings/features")).JsonAsync();
            initial.GetProperty("profile").GetString().ShouldBe("complet");
            initial.GetProperty("features").EnumerateArray().ShouldAllBe(f => f.GetProperty("enabled").GetBoolean());
            (await world.Seller.PutAsJsonAsync("/api/settings/features", new { profile = "essentiel-wimo" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await SetAsync(admin, new { profile = "inconnu" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            (await SetAsync(admin, new { disabled = new[] { "nope" } })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

            var applied = await (await SetAsync(admin, new { profile = "essentiel-wimo" })).JsonAsync();
            applied.GetProperty("profile").GetString().ShouldBe("essentiel-wimo");
            var features = (await (await factory.CreateClient().GetAsync("/api/public/company")).JsonAsync()).GetProperty("features");
            features.GetProperty("cheques").GetBoolean().ShouldBeFalse();
            features.GetProperty("warehouse").GetBoolean().ShouldBeTrue();
            features.GetProperty("claims").GetBoolean().ShouldBeTrue();

            var blocked = await admin.PostAsJsonAsync("/api/transfer-orders", new { });
            blocked.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            var body = await blocked.JsonAsync();
            body.GetProperty("code").GetString().ShouldBe("NOT_FOUND");
            body.GetProperty("message").GetString().ShouldBe("Cannot POST /api/transfer-orders");
            (await admin.PostAsJsonAsync("/api/petty-cash/movements", new { })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await admin.GetAsync("/api/transfer-orders")).StatusCode.ShouldBe(HttpStatusCode.OK);
            (await admin.GetAsync("/api/cheques")).StatusCode.ShouldBe(HttpStatusCode.OK);
            (await admin.PostAsJsonAsync("/api/claims", new { })).StatusCode.ShouldNotBe(HttpStatusCode.NotFound);

            (await SetAsync(admin, new { profile = "complet" })).StatusCode.ShouldBe(HttpStatusCode.OK);
            (await admin.PostAsJsonAsync("/api/transfer-orders", new { })).StatusCode.ShouldNotBe(HttpStatusCode.NotFound);
        }
        finally
        {
            await SetAsync(admin, new { profile = "complet" });
        }
    }
}
