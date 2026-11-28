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
    public async Task Identity_presets_and_labels_reach_every_client_and_stay_with_the_administration()
    {
        var world = await DeliveryNotesContractTests.WorldAsync(factory);
        try
        {
            (await world.Seller.PostAsJsonAsync("/api/settings/identity-preset", new { preset = "wimo" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await world.Admin.PostAsJsonAsync("/api/settings/identity-preset", new { preset = "rose" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            (await world.Admin.PutAsJsonAsync("/api/settings/appearance", new { style = "neon" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

            var wimo = await (await world.Admin.PostAsJsonAsync("/api/settings/identity-preset", new { preset = "wimo" })).JsonAsync();
            wimo.GetProperty("iconSet").GetString().ShouldBe("wimo");
            var company = await (await factory.CreateClient().GetAsync("/api/public/company")).JsonAsync();
            company.GetProperty("appearance").GetProperty("accountPosition").GetString().ShouldBe("top");
            company.GetProperty("appearance").GetProperty("style").GetString().ShouldBe("wimo");
            company.GetProperty("labels").GetProperty("nav.items.clients").GetProperty("fr").GetString().ShouldBe("Gestion clients");
            company.GetProperty("labels").GetProperty("status.picked-up").GetProperty("fr").GetString().ShouldBe("Colis Ramassée");

            var edited = await (await world.Admin.PutAsJsonAsync("/api/settings/labels",
                new { labels = new Dictionary<string, object> { ["nav.items.parcels"] = new { fr = "Mes envois", ar = "", en = (string?)null } } })).JsonAsync();
            edited.GetProperty("labels").GetProperty("nav.items.parcels").GetProperty("fr").GetString().ShouldBe("Mes envois");
            edited.GetProperty("labels").EnumerateObject().Count().ShouldBe(1);
            (await world.Admin.PutAsJsonAsync("/api/settings/labels", new { labels = new Dictionary<string, object> { ["../x"] = new { fr = "x" } } })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

            var classic = await (await world.Admin.PostAsJsonAsync("/api/settings/identity-preset", new { preset = "classique" })).JsonAsync();
            classic.GetProperty("accountPosition").GetString().ShouldBe("sidebar");
            classic.GetProperty("labels").EnumerateObject().Count().ShouldBe(0);

            // Le lien de l'application mobile : un paramètre, jamais touché par un préréglage ; vide = retiré.
            (await world.Admin.PutAsJsonAsync("/api/settings/appearance", new { mobileAppUrl = "javascript:alert(1)" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            (await world.Seller.PutAsJsonAsync("/api/settings/appearance", new { mobileAppUrl = "https://x.test/a.apk" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            var linked = await (await world.Admin.PutAsJsonAsync("/api/settings/appearance", new { mobileAppUrl = " https://new.wimodelivery.ma/app/wimo-delivery.apk " })).JsonAsync();
            linked.GetProperty("mobileAppUrl").GetString().ShouldBe("https://new.wimodelivery.ma/app/wimo-delivery.apk");
            await world.Admin.PostAsJsonAsync("/api/settings/identity-preset", new { preset = "wimo" });
            (await (await factory.CreateClient().GetAsync("/api/public/company")).JsonAsync()).GetProperty("mobileAppUrl").GetString().ShouldBe("https://new.wimodelivery.ma/app/wimo-delivery.apk");
            var qr = await factory.CreateClient().GetAsync("/api/public/mobile-app/qr");
            qr.StatusCode.ShouldBe(HttpStatusCode.OK);
            qr.Content.Headers.ContentType!.MediaType.ShouldBe("image/png");
            var cleared = await (await world.Admin.PutAsJsonAsync("/api/settings/appearance", new { mobileAppUrl = "" })).JsonAsync();
            cleared.GetProperty("mobileAppUrl").ValueKind.ShouldBe(JsonValueKind.Null);
            (await factory.CreateClient().GetAsync("/api/public/mobile-app/qr")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }
        finally
        {
            await world.Admin.PutAsJsonAsync("/api/settings/appearance", new { mobileAppUrl = "" });
            await world.Admin.PostAsJsonAsync("/api/settings/identity-preset", new { preset = "classique" });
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
