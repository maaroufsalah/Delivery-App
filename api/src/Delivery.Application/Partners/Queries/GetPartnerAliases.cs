using Delivery.Application.Common.Interfaces;
using Delivery.Application.Partners.Dtos;
using MediatR;

namespace Delivery.Application.Partners.Queries;

/// <summary>`GET /settings/partners/aliases` : la table d'alias en vigueur et les 35 états posables.</summary>
public sealed record GetPartnerAliasesQuery : IRequest<PartnerAliasesDto>;

internal sealed class GetPartnerAliasesHandler(IAppDbContext db) : IRequestHandler<GetPartnerAliasesQuery, PartnerAliasesDto>
{
    public Task<PartnerAliasesDto> Handle(GetPartnerAliasesQuery request, CancellationToken cancellationToken) => BuildAsync(db, cancellationToken);

    internal static async Task<PartnerAliasesDto> BuildAsync(IAppDbContext db, CancellationToken cancellationToken)
    {
        var aliases = await PartnerStates.AliasesAsync(db, cancellationToken);
        return new PartnerAliasesDto(aliases.Select(a => new PartnerAliasDto(a.Key, a.Value, PartnerStates.LabelOf(a.Value))).ToList(),
            PartnerStates.All.Select(s => new PartnerStateDto(s.Id, s.Label, s.State)).ToList());
    }
}
