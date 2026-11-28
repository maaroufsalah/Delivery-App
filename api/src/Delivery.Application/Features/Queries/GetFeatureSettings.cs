using Delivery.Application.Common.Interfaces;
using Delivery.Application.Features.Dtos;
using MediatR;

namespace Delivery.Application.Features.Queries;

/// <summary>`GET /settings/features` : le catalogue, l'état de chaque fonctionnalité et les profils.</summary>
public sealed record GetFeatureSettingsQuery : IRequest<FeatureSettingsDto>;

internal sealed class GetFeatureSettingsHandler(IAppDbContext db) : IRequestHandler<GetFeatureSettingsQuery, FeatureSettingsDto>
{
    public Task<FeatureSettingsDto> Handle(GetFeatureSettingsQuery request, CancellationToken cancellationToken) => BuildAsync(db, cancellationToken);

    internal static async Task<FeatureSettingsDto> BuildAsync(IAppDbContext db, CancellationToken cancellationToken)
    {
        var disabled = await FeatureState.DisabledAsync(db, cancellationToken);
        return new FeatureSettingsDto(
            FeatureState.ProfileOf(disabled),
            FeatureCatalog.All.Select(f => new FeatureDto(f.Key, f.Group, !disabled.Contains(f.Key), f.WritePrefixes.Count > 0)).ToList(),
            FeatureCatalog.Profiles.Select(p => new FeatureProfileDto(p.Key, p.Value)).ToList());
    }
}
