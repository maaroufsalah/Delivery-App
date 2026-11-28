using System.Diagnostics;
using Delivery.Application.Common.Interfaces;
using Delivery.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Delivery.Application.Partners;

/// <summary>
/// `GET /partner/colis/states` : `{ success, count, states[{state,label,id}], aliases[{state,id,label}], total_accepted }`,
/// les alias n'étant listés que s'ils ne sont pas déjà un libellé normalisé.
/// </summary>
public sealed record GetPartnerStatesQuery(PartnerRequest Request) : IRequest<PartnerReply>;

internal sealed class GetPartnerStatesHandler(IAppDbContext db, ILogger<GetPartnerStatesHandler> logger) : IRequestHandler<GetPartnerStatesQuery, PartnerReply>
{
    public async Task<PartnerReply> Handle(GetPartnerStatesQuery input, CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        var (partner, refusal) = await PartnerGate.ResolveAsync(db, logger, input.Request, watch, cancellationToken);
        if (refusal is not null) return refusal;
        var aliases = await PartnerStates.AliasesAsync(db, cancellationToken);
        Dictionary<string, int> map;
        try
        {
            map = PartnerStates.Map(aliases);
        }
        catch (InvalidOperationException error)
        {
            var failed = PartnerGate.Error("server_misconfigured", 500);
            await PartnerGate.RecordAsync(db, logger, input.Request, partner, new PartnerCall { Outcome = "server_misconfigured", Reason = error.Message }, failed, watch);
            return failed;
        }
        var labels = PartnerStates.All.Select(s => s.State).ToHashSet(StringComparer.Ordinal);
        var states = PartnerStates.All.Select(s => new Dictionary<string, object?> { ["state"] = s.State, ["label"] = s.Label, ["id"] = s.Id }).ToList();
        var extra = aliases.Where(a => !labels.Contains(a.Key)).DistinctBy(a => a.Key)
            .Select(a => new Dictionary<string, object?> { ["state"] = a.Key, ["id"] = a.Value, ["label"] = PartnerStates.LabelOf(a.Value) }).ToList();
        var reply = new PartnerReply(200, new Dictionary<string, object?>
        {
            ["success"] = true, ["count"] = states.Count, ["states"] = states, ["aliases"] = extra, ["total_accepted"] = map.Count,
        });
        await PartnerGate.RecordAsync(db, logger, input.Request, partner, new PartnerCall { Outcome = "states" }, reply, watch);
        return reply;
    }
}
