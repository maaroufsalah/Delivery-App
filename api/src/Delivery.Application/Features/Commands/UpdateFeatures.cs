using System.Text.Json.Nodes;
using Delivery.Application.Common.Interfaces;
using Delivery.Application.Common.Security;
using Delivery.Application.Common.Settings;
using Delivery.Application.Common.Validation;
using Delivery.Application.Features.Dtos;
using Delivery.Application.Features.Queries;
using Delivery.Domain.Common;
using FluentValidation;
using MediatR;

namespace Delivery.Application.Features.Commands;

/// <summary>
/// `PUT /settings/features` : un profil (`complet`, `essentiel-wimo`) ou la liste des fonctionnalités cachées.
/// Administrateur seulement. N'écrit que le réglage : aucune donnée métier n'est modifiée ni supprimée.
/// </summary>
public sealed record UpdateFeaturesCommand : IRequest<FeatureSettingsDto>
{
    public string? Profile { get; init; }

    public IReadOnlyList<string>? Disabled { get; init; }
}

public sealed class UpdateFeaturesValidator : ZodValidator<UpdateFeaturesCommand>
{
    public UpdateFeaturesValidator()
    {
        RuleFor(x => x.Profile).Must(p => p is null || FeatureCatalog.Profiles.ContainsKey(p)).WithMessage(Zod.InvalidOption([.. FeatureCatalog.Profiles.Keys]));
        RuleForEach(x => x.Disabled).Must(FeatureCatalog.IsKnown).WithMessage(Zod.InvalidOption([.. FeatureCatalog.All.Select(f => f.Key)]));
    }

    protected override void Refine(UpdateFeaturesCommand value, Action<string, string> issue)
    {
        if ((value.Profile is null) == (value.Disabled is null)) issue("profile", "profile-or-disabled");
    }
}

internal sealed class UpdateFeaturesHandler(IAppDbContext db, ICurrentUser caller) : IRequestHandler<UpdateFeaturesCommand, FeatureSettingsDto>
{
    public async Task<FeatureSettingsDto> Handle(UpdateFeaturesCommand input, CancellationToken cancellationToken)
    {
        if (!caller.IsSuperAdmin()) throw BusinessException.Forbidden("Seul un administrateur règle les fonctionnalités.", new { reason = "features-admin-only" });
        var disabled = input.Profile is { } profile ? FeatureCatalog.Profiles[profile] : input.Disabled!.Distinct().ToList();
        var ordered = FeatureCatalog.All.Where(f => disabled.Contains(f.Key)).Select(f => (JsonNode?)f.Key).ToArray();
        var company = await db.CompanyAsync(cancellationToken);
        await db.SetSettingAsync(company.Id, FeatureCatalog.SettingKey, new JsonArray(ordered), cancellationToken);
        return await GetFeatureSettingsHandler.BuildAsync(db, cancellationToken);
    }
}
