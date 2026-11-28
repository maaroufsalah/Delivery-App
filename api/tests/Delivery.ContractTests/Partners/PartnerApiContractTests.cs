using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Delivery.Application.Providers;
using Delivery.ContractTests.Infrastructure;
using Delivery.ContractTests.Routes;
using Delivery.Domain.Entities;
using Delivery.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Delivery.ContractTests.Partners;

/// <summary>
/// API partenaires identique à Wimo Laravel (`PartnerColisStateController`) : routes, jeton seul, corps et codes HTTP,
/// états et alias, journal. Rejoue les requêtes réelles relevées dans `laravel.log` (`laravel-partner-log.json` :
/// partenaire, état reçu, statut avant / après, issue ; ni code colis ni adresse).
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class PartnerApiContractTests(ApiFactory factory)
{
    private sealed record LogLine(string? Partner, string Outcome, string State, int? From, int? To, int Count);

    private static readonly JsonSerializerOptions Read = new() { PropertyNameCaseInsensitive = true };

    private async Task<(Partner Partner, string Token)> PartnerAsync(string slug, string name, params string[] legacy)
    {
        var token = Convert.ToHexStringLower(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        var partner = await factory.QueryDbAsync(async db =>
        {
            var user = db.Users.Add(new User { Email = $"system+{slug}-{Guid.NewGuid():N}@wimo.ma", FirstName = "Système", LastName = name, PasswordHash = "!", IsActive = false }).Entity;
            var row = db.Partners.Add(new Partner
            {
                Slug = $"{slug}-{Guid.NewGuid():N}"[..30], Name = name, LegacySlugs = [.. legacy], TokenHash = ProviderTokens.Hash(token), TokenPrefix = token[..8], UserId = user.Id,
            }).Entity;
            await db.SaveChangesAsync();
            return row;
        });
        return (partner, token);
    }

    private static HttpRequestMessage Post(string path, string? token, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(HttpRequestMessage request)
    {
        var response = await factory.CreateClient().SendAsync(request);
        return (response.StatusCode, await response.JsonAsync());
    }

    /// <summary>Un livreur, son circuit parti, et `count` colis dessus (statut 13).</summary>
    private async Task<(Courier Courier, List<(string Id, string Code)> Parcels)> RouteAsync(int count)
    {
        var world = await DeliveryNotesContractTests.WorldAsync(factory);
        var (courier, _) = await RoutesContractTests.CourierAsync(factory, world.City.Id);
        await factory.ExecuteDbAsync(async db =>
        {
            db.Couriers.Attach(courier);
            courier.AgencyId = world.Agency.Id;
            db.CourierCities.Add(new CourierCity { CourierId = courier.Id, CityId = world.City.Id, DeliveryFee = 15m });
            await db.SaveChangesAsync();
        });
        var parcels = new List<(string Id, string Code)>();
        for (var i = 0; i < count; i++)
        {
            var parcel = await DeliveryNotesContractTests.ParcelAsync(world, 120);
            await RoutesContractTests.ReadyAsync(factory, parcel.Id);
            parcels.Add(parcel);
        }
        var route = (await (await world.Admin.PostAsJsonAsync("/api/routes", new { cityId = world.City.Id, courierId = courier.Id })).JsonAsync()).GetProperty("code").GetString()!;
        await world.Admin.PostAsJsonAsync($"/api/routes/{route}/parcels", new { parcelIds = parcels.Select(p => p.Id).ToArray() });
        (await world.Admin.PostAsync($"/api/routes/{route}/dispatch", null)).StatusCode.ShouldBe(HttpStatusCode.Created);
        return (courier, parcels);
    }

    [Fact]
    public async Task Partner_contract_matches_wimo_laravel()
    {
        var (sonarpin, token) = await PartnerAsync("sonarpin", "Sonarpin", "boraq", "sonarpin");
        var (_, other) = await PartnerAsync("amadex", "Amadex");
        var (_, parcels) = await RouteAsync(2);
        var (first, second) = (parcels[0], parcels[1]);

        // Jeton : absent, invalide, ou étranger à l'ancienne route → toujours le même 401.
        foreach (var request in new[]
                 {
                     Post("/api/partner/colis/state", null, new { code = first.Code, state = "livre" }),
                     Post("/api/partner/colis/state", new string('0', 64), new { code = first.Code, state = "livre" }),
                     Post("/api/partner/amadex/colis/state", token, new { code = first.Code, state = "livre" }),
                 })
        {
            var (status, body) = await SendAsync(request);
            status.ShouldBe(HttpStatusCode.Unauthorized);
            body.GetRawText().ShouldBe("""{"success":false,"error":"unauthorized"}""");
        }

        // Liste des états : 35 états livreur, 3 alias en plus des libellés, 38 acceptés.
        var get = new HttpRequestMessage(HttpMethod.Get, "/api/partner/colis/states");
        get.Headers.Authorization = new AuthenticationHeaderValue("Bearer", other);
        var (statesStatus, states) = await SendAsync(get);
        statesStatus.ShouldBe(HttpStatusCode.OK);
        states.GetProperty("success").GetBoolean().ShouldBeTrue();
        states.GetProperty("count").GetInt32().ShouldBe(35);
        states.GetProperty("total_accepted").GetInt32().ShouldBe(38);
        states.GetProperty("states")[0].GetRawText().ShouldBe("{\"state\":\"colis ramassee\",\"label\":\"Colis Ramass\\u00e9e\",\"id\":3}");
        states.GetProperty("aliases").EnumerateArray().Select(a => a.GetProperty("state").GetString()).ShouldBe(["ramasse", "annule", "retour"]);

        // Validation, état inconnu (avant le colis), colis inconnu.
        (await SendAsync(Post("/api/partner/colis/state", token, new { state = "livre" }))).Body.GetRawText().ShouldBe("""{"success":false,"error":"validation"}""");
        (await SendAsync(Post("/api/partner/colis/state", token, new { code = 12, state = "livre" }))).Status.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var (invalidStatus, invalid) = await SendAsync(Post("/api/partner/colis/state", token, new { code = "INCONNU", state = "{{parcel_status}}" }));
        invalidStatus.ShouldBe(HttpStatusCode.UnprocessableEntity);
        invalid.GetProperty("error").GetString().ShouldBe("invalid_state");
        invalid.GetProperty("accepted_states").GetArrayLength().ShouldBe(38);
        (await SendAsync(Post("/api/partner/colis/state", token, new { code = "INCONNU", state = "livre" }))).Body.GetRawText()
            .ShouldBe("""{"success":false,"error":"colis_not_found"}""");

        // Ancienne route `boraq` (Sonarpin) ; même statut → already_applied ; commentaire nettoyé.
        var (sameStatus, same) = await SendAsync(Post("/api/partner/boraq/colis/state", token, new { code = first.Code.ToLowerInvariant(), state = "En cours de livraison" }));
        sameStatus.ShouldBe(HttpStatusCode.OK);
        same.GetRawText().ShouldBe($$"""{"success":true,"code":"{{first.Code}}","statut":13,"note":"already_applied"}""");
        var (postponedStatus, postponed) = await SendAsync(Post("/api/partner/sonarpin/colis/state", token,
            new { code = first.Code, state = "Reporté", date = DateTime.UtcNow.AddDays(2).ToString("yyyy-MM-dd"), comment = "<b>Client</b> &amp; absent " }));
        postponedStatus.ShouldBe(HttpStatusCode.OK);
        postponed.GetRawText().ShouldBe($$"""{"success":true,"code":"{{first.Code}}","statut":14}""");

        // « livre » : la livraison passe par le circuit du livreur, encaissement compris (montant à encaisser exact).
        var (deliveredStatus, delivered) = await SendAsync(Post("/api/partner/colis/state", token, new { code = second.Code, state = "livre" }));
        deliveredStatus.ShouldBe(HttpStatusCode.OK, delivered.GetRawText());
        delivered.GetProperty("statut").GetInt32().ShouldBe(4);

        await factory.ExecuteDbAsync(async db =>
        {
            (await db.Parcels.AsNoTracking().SingleAsync(p => p.Id == first.Id)).StatusId.ShouldBe(14);
            var link = await db.RouteParcels.AsNoTracking().SingleAsync(l => l.ParcelId == second.Id);
            link.FinalStatusId.ShouldBe(4);
            link.CodCollected.ShouldBe(120m);
            var events = await db.ParcelEvents.AsNoTracking().Where(e => e.ParcelId == first.Id && e.StatusId == 14).ToListAsync();
            events.ShouldContain(e => e.AuthorId == sonarpin.UserId);
            var calls = await db.PartnerCalls.AsNoTracking().Where(c => c.PartnerId == sonarpin.Id).OrderBy(c => c.At).ToListAsync();
            calls.Select(c => c.Outcome).ShouldContain("already_applied");
            calls.Single(c => c.Outcome == "applied" && c.ParcelId == first.Id).Comment.ShouldBe("Client & absent");
            calls.Single(c => c.Outcome == "invalid_state").Reason.ShouldNotBeNull().ShouldContain("parcel status");
            (await db.PartnerCalls.AsNoTracking().CountAsync(c => c.PartnerId == null && c.Reason == "token_absent")).ShouldBeGreaterThan(0);
            (await db.PartnerCalls.AsNoTracking().AnyAsync(c => c.Reason!.StartsWith("token valide mais etranger"))).ShouldBeTrue();
        });
    }

    [Fact]
    public async Task Partner_and_feature_settings_stay_with_the_administration()
    {
        var world = await DeliveryNotesContractTests.WorldAsync(factory);
        var (_, phone) = await RoutesContractTests.CourierAsync(factory, world.City.Id);
        var agent = await TestData.ClientForAsync(factory, await TestData.UserAsync(factory, RoleName.STAFF, world.Agency.Id));
        foreach (var client in new[] { world.Seller, phone })
        {
            foreach (var path in new[] { "/api/settings/partners", "/api/settings/partners/calls", "/api/settings/partners/aliases", "/api/settings/features" })
            {
                (await client.GetAsync(path)).StatusCode.ShouldBe(HttpStatusCode.Forbidden, path);
            }
        }
        foreach (var client in new[] { world.Seller, phone, agent })
        {
            (await client.PutAsJsonAsync("/api/settings/partners/aliases", new { aliases = Array.Empty<object>() })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await client.PutAsJsonAsync("/api/settings/features", new { profile = "complet" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
        var aliases = await (await world.Admin.GetAsync("/api/settings/partners/aliases")).JsonAsync();
        aliases.GetProperty("states").GetArrayLength().ShouldBe(35);
        aliases.GetProperty("aliases").GetArrayLength().ShouldBe(10);
        (await world.Admin.PutAsJsonAsync("/api/settings/partners/aliases", new { aliases = new[] { new { state = "livre", id = 6 } } })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await world.Admin.PutAsJsonAsync("/api/settings/partners/aliases", new { aliases = new[] { new { state = "x", id = 19 } } })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    /// <summary>
    /// « Retourné » sur un colis d'un circuit parti (les 4 cas JmproMarrakech) : appliqué comme dans Laravel, par la
    /// correction de statut (le colis quitte le circuit, aucun argent ni RF- touché pour un colis non livré) ; un colis
    /// facturé répond 409 avec le motif.
    /// </summary>
    [Fact]
    public async Task Returned_on_a_dispatched_route_is_applied_and_an_invoiced_parcel_is_refused()
    {
        var (_, token) = await PartnerAsync("jmpro", "JM Pro Marrakech");
        var (courier, parcels) = await RouteAsync(5);
        Task<decimal> CourierCashAsync() => factory.QueryDbAsync(db => db.CashRemittanceParcels.Where(l => l.Remittance.CourierId == courier.Id).SumAsync(l => (decimal?)l.Amount ?? 0m));
        var cashBefore = await CourierCashAsync();
        var fees = await factory.QueryDbAsync(db => db.Parcels.AsNoTracking().Where(p => parcels.Select(x => x.Id).Contains(p.Id))
            .Select(p => new { p.Id, p.CodAmount, p.DeliveryFee }).ToListAsync());
        var cases = new[] { (From: 6, State: "retour"), (From: 8, State: "retour"), (From: 33, State: "retour"), (From: 27, State: "retour") };
        for (var i = 0; i < cases.Length; i++)
        {
            var parcel = parcels[i];
            await factory.ExecuteDbAsync(db => db.Parcels.Where(p => p.Id == parcel.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.StatusId, cases[i].From)));
            var (status, body) = await SendAsync(Post("/api/partner/colis/state", token, new { code = parcel.Code, state = cases[i].State }));
            status.ShouldBe(HttpStatusCode.OK, body.GetRawText());
            body.GetRawText().ShouldBe($$"""{"success":true,"code":"{{parcel.Code}}","statut":5}""");
        }
        await factory.ExecuteDbAsync(async db =>
        {
            foreach (var parcel in parcels.Take(4))
            {
                var row = await db.Parcels.AsNoTracking().SingleAsync(p => p.Id == parcel.Id);
                row.StatusId.ShouldBe(5);
                row.CodAmount.ShouldBe(fees.Single(f => f.Id == parcel.Id).CodAmount);
                row.DeliveryFee.ShouldBe(fees.Single(f => f.Id == parcel.Id).DeliveryFee);
                (await db.RouteParcels.AsNoTracking().AnyAsync(l => l.ParcelId == parcel.Id && l.Route.Status != RouteStatus.CLOSED)).ShouldBeFalse("le colis a quitté le circuit");
            }
        });
        (await CourierCashAsync()).ShouldBe(cashBefore);

        var invoiced = parcels[4];
        await factory.ExecuteDbAsync(db => db.Parcels.Where(p => p.Id == invoiced.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.BillingState, BillingState.INVOICED)));
        var (refusedStatus, refused) = await SendAsync(Post("/api/partner/colis/state", token, new { code = invoiced.Code, state = "retour" }));
        refusedStatus.ShouldBe(HttpStatusCode.Conflict);
        refused.GetRawText().ShouldBe("""{"success":false,"error":"state_refused","reason":"parcel-invoiced"}""");
        (await factory.QueryDbAsync(db => db.Parcels.Where(p => p.Id == invoiced.Id).Select(p => p.StatusId).SingleAsync())).ShouldBe(13);
        (await factory.QueryDbAsync(db => db.PartnerCalls.CountAsync(c => c.ParcelId == invoiced.Id && c.Outcome == "state_refused" && c.Reason!.StartsWith("parcel-invoiced")))).ShouldBe(1);
    }

    /// <summary>Rejoué avec le profil Complet ET avec le profil Essentiel Wimo : l'API partenaires ne dépend d'aucun interrupteur.</summary>
    [Theory]
    [InlineData("complet")]
    [InlineData("essentiel-wimo")]
    public async Task Real_laravel_requests_get_the_same_answers(string profile)
    {
        var admin = await TestData.ClientForAsync(factory, await TestData.UserAsync(factory, RoleName.SUPER_ADMIN));
        (await admin.PutAsJsonAsync("/api/settings/features", new { profile })).StatusCode.ShouldBe(HttpStatusCode.OK);
        try
        {
            await ReplayAsync();
        }
        finally
        {
            await admin.PutAsJsonAsync("/api/settings/features", new { profile = "complet" });
        }
    }

    private async Task ReplayAsync()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Partners", "laravel-partner-log.json");
        var log = JsonSerializer.Deserialize<List<LogLine>>(await File.ReadAllTextAsync(path), Read)!;
        log.Count.ShouldBeGreaterThan(100);
        var (_, token) = await PartnerAsync("replay", "Rejeu");
        var transitions = log.Where(l => l.Outcome is "applied" or "already_applied" && l.From is not null && l.To is not null).ToList();
        var (_, parcels) = await RouteAsync(transitions.Count);
        var differences = new List<string>();

        foreach (var line in log.Where(l => l.Outcome == "invalid_state"))
        {
            var (status, body) = await SendAsync(Post("/api/partner/colis/state", token, new { code = parcels[0].Code, state = line.State }));
            if (status != HttpStatusCode.UnprocessableEntity || body.GetProperty("error").GetString() != "invalid_state") differences.Add($"{line.State} : {(int)status} {body.GetRawText()}");
        }
        foreach (var line in log.Where(l => l.Outcome == "colis_not_found"))
        {
            var (status, body) = await SendAsync(Post("/api/partner/colis/state", token, new { code = "CAS0000000000XXX", state = line.State }));
            if (status != HttpStatusCode.NotFound || body.GetRawText() != """{"success":false,"error":"colis_not_found"}""") differences.Add($"{line.State} : {(int)status}");
        }
        for (var i = 0; i < transitions.Count; i++)
        {
            var line = transitions[i];
            var parcel = parcels[i];
            var from = line.From!.Value switch { 15 => 16, 30 => 7, 36 => 33, var s => s };
            await factory.ExecuteDbAsync(db => db.Parcels.Where(p => p.Id == parcel.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.StatusId, from)));
            var (status, body) = await SendAsync(Post("/api/partner/colis/state", token, new { code = parcel.Code, state = line.State }));
            var expected = line.Outcome == "already_applied" || from == line.To
                ? $$"""{"success":true,"code":"{{parcel.Code}}","statut":{{line.To}},"note":"already_applied"}"""
                : $$"""{"success":true,"code":"{{parcel.Code}}","statut":{{line.To}}}""";
            if (status != HttpStatusCode.OK || body.GetRawText() != expected) differences.Add($"{line.Partner} « {line.State} » {line.From}→{line.To} : {(int)status} {body.GetRawText()}");
        }
        differences.ShouldBeEmpty(string.Join(Environment.NewLine, differences));
    }
}
