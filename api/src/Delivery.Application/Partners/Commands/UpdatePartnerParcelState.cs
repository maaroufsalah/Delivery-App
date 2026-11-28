using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Delivery.Application.Common.Interfaces;
using Delivery.Application.Common.Security;
using Delivery.Application.CourierApp;
using Delivery.Application.Providers;
using Delivery.Application.Routes;
using Delivery.Domain.Common;
using Delivery.Domain.Entities;
using Delivery.Domain.Parcels;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Delivery.Application.Partners;

/// <summary>Ce que la requête HTTP dit de l'appel : en-tête `Authorization`, route, adresse.</summary>
/// <param name="RouteSlug">Ancienne route par partenaire (`riyalto`, `amadex`, `boraq`, `trend`…), sinon null.</param>
public sealed record PartnerRequest(string? Authorization, string? RouteSlug, string Route, string? Ip);

/// <summary>
/// `POST /partner/colis/state` (et les anciennes routes par partenaire) : `PartnerColisStateController@update` de Wimo
/// Laravel. Champs lus comme `$request->all()` (requête, formulaire ou JSON) : `code`, `state`, `comment`, `date`.
/// Chaque requête est évaluée seule : un état refusé ne bloque jamais les suivants.
/// </summary>
public sealed record UpdatePartnerParcelStateCommand(PartnerRequest Request, IReadOnlyDictionary<string, JsonElement> Fields) : IRequest<PartnerReply>;

internal sealed class UpdatePartnerParcelStateHandler(IAppDbContext db, ICurrentUser caller, IClock clock, ILogger<UpdatePartnerParcelStateHandler> logger)
    : IRequestHandler<UpdatePartnerParcelStateCommand, PartnerReply>
{
    public async Task<PartnerReply> Handle(UpdatePartnerParcelStateCommand input, CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        var request = input.Request;
        var (partner, refusal) = await PartnerGate.ResolveAsync(db, logger, request, watch, cancellationToken);
        if (refusal is not null) return refusal;

        var code = Text(input.Fields, "code");
        var state = Text(input.Fields, "state");
        var call = new PartnerCall { ParcelCode = code.Value, State = state.Value };
        async Task<PartnerReply> Done(PartnerReply reply, string outcome, string? reason)
        {
            call.Outcome = outcome;
            call.Reason = reason;
            await PartnerGate.RecordAsync(db, logger, request, partner, call, reply, watch);
            return reply;
        }

        // 1. 'code' => required|string, 'state' => required|string, 'comment' => nullable|string, 'date' => nullable|date
        var comment = Text(input.Fields, "comment");
        var date = Text(input.Fields, "date");
        var issues = new List<string>();
        if (!code.IsString || string.IsNullOrEmpty(code.Value)) issues.Add("code");
        if (!state.IsString || string.IsNullOrEmpty(state.Value)) issues.Add("state");
        if (comment.Present && !comment.IsString) issues.Add("comment");
        DateTime? when = null;
        if (date.Present && !string.IsNullOrEmpty(date.Value))
        {
            if (!date.IsString || !PartnerStates.TryParseDate(date.Value, out var parsed)) issues.Add("date");
            else when = parsed;
        }
        else if (date.Present && !date.IsString && !date.IsNull)
        {
            issues.Add("date");
        }
        call.Comment = PartnerStates.CleanComment(comment.Value);
        if (issues.Count > 0) return await Done(PartnerGate.Error("validation", 422), "validation", $"champ(s) invalide(s) : {string.Join(", ", issues)}");

        // 2-3. La table des états, puis l'état reçu (avant même de chercher le colis, comme Laravel).
        Dictionary<string, int> map;
        try
        {
            map = PartnerStates.Map(await PartnerStates.AliasesAsync(db, cancellationToken));
        }
        catch (InvalidOperationException error)
        {
            return await Done(PartnerGate.Error("server_misconfigured", 500), "server_misconfigured", error.Message);
        }
        var normalized = PartnerStates.Normalize(state.Value);
        call.Normalized = normalized;
        if (!map.TryGetValue(normalized, out var legacyId))
        {
            return await Done(PartnerGate.Error("invalid_state", 422, ("accepted_states", map.Keys.ToList())), "invalid_state", $"état « {state.Value} » non mappé (normalisé : « {normalized} »)");
        }
        call.LegacyStatusId = legacyId;
        var target = PartnerStates.ToStatusId(legacyId);
        call.ToStatusId = target;

        // 4. Le colis, par son code seul (pas de portée : un jeton valide vaut pour tout colis, comme Laravel).
        var upper = code.Value!.Trim().ToUpperInvariant();
        var parcel = await db.Parcels.AsNoTracking().Where(p => p.DeletedAt == null && p.Code.ToUpper() == upper)
            .Select(p => new { p.Id, p.Code, p.StatusId, p.CourierId }).FirstOrDefaultAsync(cancellationToken);
        if (parcel is null) return await Done(PartnerGate.Error("colis_not_found", 404), "colis_not_found", $"aucun colis {code.Value}");
        call.ParcelId = parcel.Id;
        call.ParcelCode = parcel.Code;
        call.FromStatusId = parcel.StatusId;

        // 5. Même statut : rien n'est écrit.
        var ok = new Dictionary<string, object?> { ["success"] = true, ["code"] = parcel.Code, ["statut"] = legacyId };
        if (parcel.StatusId == target)
        {
            return await Done(new PartnerReply(200, new Dictionary<string, object?>(ok) { ["note"] = "already_applied" }), "already_applied", null);
        }

        // 6-7. L'état s'applique par les chemins .NET (circuit du livreur, sinon correction de statut) : bons, circuits,
        // encaissement, commission, RF- et frais d'échec suivent les règles habituelles, dans la même transaction.
        try
        {
            await PartnerStatusApply.ApplyAsync(db, caller, clock, logger, partner!, parcel.Code, parcel.CourierId, parcel.StatusId, target, legacyId, call.Comment, when, cancellationToken);
        }
        catch (BusinessException error)
        {
            db.ChangeTracker.Clear();
            var reason = ProviderStatusReport.ReasonOf(error);
            return await Done(PartnerGate.Error("state_refused", 409, ("reason", reason)), "state_refused", $"{reason} : {error.Message}");
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            db.ChangeTracker.Clear();
            logger.LogError(error, "[partner] echec synchro etat {Partner} {Code}", partner!.Slug, parcel.Code);
            return await Done(PartnerGate.Error("server_error", 500), "server_error", error.GetType().Name);
        }
        return await Done(new PartnerReply(200, ok), "applied", null);
    }

    internal readonly record struct Field(bool Present, bool IsString, bool IsNull, string? Value);

    /// <summary>Un champ de `$request->all()` après `TrimStrings` et `ConvertEmptyStringsToNull` de Laravel.</summary>
    internal static Field Text(IReadOnlyDictionary<string, JsonElement> fields, string name)
    {
        if (!fields.TryGetValue(name, out var value)) return new Field(false, false, true, null);
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString()!.Trim() is { Length: > 0 } t ? new Field(true, true, false, t) : new Field(true, true, true, null),
            JsonValueKind.Null => new Field(true, true, true, null),
            _ => new Field(true, false, false, value.GetRawText()),
        };
    }
}

/// <summary>
/// Application d'un état reçu d'un partenaire. Un état valide est TOUJOURS appliqué, comme dans Wimo Laravel :
/// d'abord par le flux habituel (circuit en cours du livreur, sinon correction « miroir » qui garde bons et circuits) ;
/// si ce flux le refuse, par la correction de statut de l'administrateur (le colis quitte ses circuits ouverts ; argent,
/// caisse RF- et frais d'échec suivent les règles habituelles). Seule exception : un colis dont l'argent est figé
/// (remboursé, facturé, versé, remis en caisse confirmée) → 409 avec le motif.
/// </summary>
internal static class PartnerStatusApply
{
    private const int Postponed = 14;

    /// <summary>Les refus de la correction qui protègent de l'argent déjà réglé : jamais contournés.</summary>
    private static readonly string[] MoneyLocked = ["parcel-reimbursed", "parcel-invoiced", "parcel-paid-out", "parcel-remitted"];

    public static async Task ApplyAsync(IAppDbContext db, ICurrentUser request, IClock clock, ILogger logger, Partner partner, string code, string? courierId, int from, int target, int legacyId,
        string? comment, DateTime? when, CancellationToken cancellationToken)
    {
        var label = PartnerStates.LabelOf(legacyId) ?? legacyId.ToString(CultureInfo.InvariantCulture);
        var text = string.IsNullOrEmpty(comment) ? $"{partner.Name} : {label}" : $"{partner.Name} : {label} — {comment}";
        if (text.Length > 500) text = text[..500];
        var scheduled = target == Postponed && when is { } day ? day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
        var asCourier = new PartnerCaller(request, partner.UserId, courierId);
        var elevated = new ElevatedCaller(new PartnerCaller(request, partner.UserId, null));
        var correction = new CorrectionInput(target, text, courierId, null, scheduled, null);

        try
        {
            // Sur le circuit en cours de son livreur, l'issue passe par lui (comme un livreur sur le terrain).
            if (courierId is not null && from != StatusCatalog.Delivered && StatusCatalog.CourierDeliveryOutcomeIds.Contains(target))
            {
                IReadOnlyList<int> outcomes = [];
                try
                {
                    outcomes = await CourierParcels.OutcomesAsync(db, asCourier, code, cancellationToken);
                }
                catch (BusinessException)
                {
                    // Pas sur un circuit ouvert de son livreur : la correction de statut s'en charge.
                }
                if (outcomes.Contains(target))
                {
                    await CourierParcels.ReportAsync(db, asCourier, logger, code, new RouteOutcome(true, target, scheduled ?? string.Empty, text), cancellationToken);
                    return;
                }
            }
            if (CorrectionFamilies.IsTarget(target))
            {
                await StatusCorrection.ApplyAsync(db, elevated, clock, logger, code, correction, cancellationToken, keep: true);
                return;
            }
        }
        catch (BusinessException error) when (!MoneyLocked.Contains(Providers.ProviderStatusReport.ReasonOf(error)))
        {
            db.ChangeTracker.Clear();
            logger.LogInformation("[partner] flux habituel refusé ({Reason}), correction de statut : {Partner} {Code} {Target}",
                Providers.ProviderStatusReport.ReasonOf(error), partner.Slug, code, target);
        }
        // La correction de statut de l'administrateur : tout statut posable, le colis quitte ses circuits ouverts.
        await StatusCorrection.ApplyAsync(db, elevated, clock, logger, code, correction, cancellationToken, keep: false, anyTarget: true);
    }
}
