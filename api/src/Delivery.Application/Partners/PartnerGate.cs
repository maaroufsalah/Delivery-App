using System.Diagnostics;
using System.Text.RegularExpressions;
using Delivery.Application.Common.Interfaces;
using Delivery.Application.Providers;
using Delivery.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Delivery.Application.Partners;

/// <summary>Une réponse de l'API partenaires : code HTTP et corps JSON tels que Wimo Laravel les rend.</summary>
public sealed record PartnerReply(int Status, IReadOnlyDictionary<string, object?> Body);

/// <summary>
/// `PartnerAuth` + `throttle:60,1` de Wimo Laravel : jeton `Bearer` seul (actif ou précédent), 60 requêtes par minute
/// et par adresse, et sur une ancienne route par partenaire (`/partner/boraq/...`) le jeton doit être celui de ce
/// partenaire. Chaque requête laisse une ligne `partner_calls`, quel qu'en soit le sort.
/// </summary>
public static partial class PartnerGate
{
    public const int PerMinute = 60;

    public static PartnerReply Error(string error, int status, params (string Key, object? Value)[] extra)
    {
        var body = new Dictionary<string, object?> { ["success"] = false, ["error"] = error };
        foreach (var (key, value) in extra) body[key] = value;
        return new PartnerReply(status, body);
    }

    public static PartnerReply Unauthorized => Error("unauthorized", 401);

    public sealed record Resolved(Partner? Partner, PartnerReply? Refusal);

    /// <summary>Le partenaire du jeton, ou le refus (429, 401) déjà journalisé.</summary>
    public static async Task<Resolved> ResolveAsync(IAppDbContext db, ILogger logger, PartnerRequest request, Stopwatch watch, CancellationToken cancellationToken)
    {
        var since = DateTime.UtcNow.AddMinutes(-1);
        if (request.Ip is { } ip && await db.PartnerCalls.AsNoTracking().CountAsync(c => c.Ip == ip && c.At > since, cancellationToken) >= PerMinute)
        {
            var reply = new PartnerReply(429, new Dictionary<string, object?> { ["message"] = "Too Many Attempts." });
            await RecordAsync(db, logger, request, null, new PartnerCall { Outcome = "rate_limited", Reason = "throttle:60,1" }, reply, watch);
            return new Resolved(null, reply);
        }
        var match = Bearer().Match(request.Authorization ?? string.Empty);
        var provided = match.Success ? match.Groups[1].Value.Trim() : string.Empty;
        if (provided.Length == 0)
        {
            await RecordAsync(db, logger, request, null, new PartnerCall { Outcome = "unauthorized", Reason = "token_absent" }, Unauthorized, watch);
            return new Resolved(null, Unauthorized);
        }
        var hash = ProviderTokens.Hash(provided);
        var partner = await db.Partners.AsNoTracking().Where(p => p.IsActive && (p.TokenHash == hash || p.PreviousTokenHash == hash)).OrderBy(p => p.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (partner is null)
        {
            await RecordAsync(db, logger, request, null, new PartnerCall { Outcome = "unauthorized", Reason = "token_invalide" }, Unauthorized, watch);
            return new Resolved(null, Unauthorized);
        }
        if (request.RouteSlug is { } slug && !string.Equals(partner.Slug, slug, StringComparison.Ordinal) && !partner.LegacySlugs.Contains(slug))
        {
            await RecordAsync(db, logger, request, partner, new PartnerCall { Outcome = "unauthorized", Reason = $"token valide mais etranger a la route legacy ({slug})" }, Unauthorized, watch);
            return new Resolved(null, Unauthorized);
        }
        if (partner.PreviousTokenHash == hash && partner.TokenHash != hash)
        {
            logger.LogInformation("[partner] token deprecie (api_token_previous) encore utilise {Partner} {Route}", partner.Slug, request.Route);
        }
        return new Resolved(partner, null);
    }

    /// <summary>Écrit la ligne du journal (hors transaction métier) et la date du dernier appel du partenaire.</summary>
    public static async Task RecordAsync(IAppDbContext db, ILogger logger, PartnerRequest request, Partner? partner, PartnerCall call, PartnerReply reply, Stopwatch watch)
    {
        try
        {
            db.ChangeTracker.Clear();
            call.PartnerId = partner?.Id;
            call.Route = Cut(request.Route, 120)!;
            call.Ip = Cut(request.Ip, 64);
            call.ParcelCode = Cut(call.ParcelCode, 80);
            call.State = Cut(call.State, 120);
            call.Normalized = Cut(call.Normalized, 120);
            call.Reason = Cut(call.Reason, 255);
            call.HttpStatus = reply.Status;
            call.Accepted = reply.Status == 200;
            call.DurationMs = (int)Math.Min(int.MaxValue, watch.ElapsedMilliseconds);
            call.At = DateTime.UtcNow;
            db.PartnerCalls.Add(call);
            await db.SaveChangesAsync(CancellationToken.None);
            if (partner is not null)
            {
                await db.Partners.Where(p => p.Id == partner.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.LastCallAt, call.At), CancellationToken.None);
            }
        }
        catch (DbUpdateException error)
        {
            db.ChangeTracker.Clear();
            logger.LogWarning("Appel partenaire non journalisé ({Code}, {Outcome}) : {Message}", call.ParcelCode, call.Outcome, error.Message);
        }
        var level = reply.Status == 200 ? LogLevel.Information : reply.Status >= 500 ? LogLevel.Error : LogLevel.Warning;
        logger.Log(level, "[partner] {Outcome} {Partner} {Code} {State} {Reason} {Ip}", call.Outcome, partner?.Slug, call.ParcelCode, call.State, call.Reason, request.Ip);
    }

    private static string? Cut(string? value, int max) => value is null ? null : value.Length > max ? value[..max] : value;

    [GeneratedRegex(@"^\s*Bearer\s+(.+)$", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Bearer();
}
