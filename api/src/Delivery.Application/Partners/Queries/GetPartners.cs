using Delivery.Application.Common.Interfaces;
using Delivery.Application.Partners.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Delivery.Application.Partners.Queries;

/// <summary>`GET /settings/partners` : les partenaires de l'API, sans jamais leur jeton (préfixe seul).</summary>
public sealed record GetPartnersQuery : IRequest<IReadOnlyList<PartnerListItemDto>>;

internal sealed class GetPartnersHandler(IAppDbContext db) : IRequestHandler<GetPartnersQuery, IReadOnlyList<PartnerListItemDto>>
{
    public async Task<IReadOnlyList<PartnerListItemDto>> Handle(GetPartnersQuery request, CancellationToken cancellationToken)
    {
        var since = DateTime.UtcNow.AddDays(-7);
        return await db.Partners.AsNoTracking().OrderBy(p => p.Name)
            .Select(p => new PartnerListItemDto(p.Id, p.Slug, p.Name, p.LegacySlugs, p.IsActive, p.TokenPrefix, p.PreviousTokenHash != null, p.LastCallAt,
                db.PartnerCalls.Count(c => c.PartnerId == p.Id && c.At > since), db.PartnerCalls.Count(c => c.PartnerId == p.Id && c.At > since && !c.Accepted)))
            .ToListAsync(cancellationToken);
    }
}
