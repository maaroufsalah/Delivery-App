using System.Text.Json.Nodes;
using Delivery.Application.Common.Interfaces;
using Delivery.Application.Common.Security;
using Delivery.Application.Common.Settings;
using Delivery.Application.Common.Validation;
using Delivery.Domain.Common;
using FluentValidation;
using MediatR;
using Delivery.Application.Appearance.Dtos;

namespace Delivery.Application.Appearance.Commands;

/// <summary>`POST /settings/identity-preset` : « classique » (rendu d'origine, aucun libellé) ou « wimo ».</summary>
public sealed record ApplyIdentityPresetCommand(string? Preset) : IRequest<AppearanceSettingsDto>;

public sealed class ApplyIdentityPresetValidator : ZodValidator<ApplyIdentityPresetCommand>
{
    public ApplyIdentityPresetValidator()
    {
        RuleFor(x => x.Preset).Must(p => p is not null && AppearanceCatalog.Presets.Contains(p)).WithMessage(Zod.InvalidOption(AppearanceCatalog.Presets));
    }
}

internal sealed class ApplyIdentityPresetHandler(IAppDbContext db, ICurrentUser caller) : IRequestHandler<ApplyIdentityPresetCommand, AppearanceSettingsDto>
{
    public async Task<AppearanceSettingsDto> Handle(ApplyIdentityPresetCommand input, CancellationToken cancellationToken)
    {
        AppearanceWrites.AssertAdmin(caller);
        var labels = input.Preset == "wimo" ? AppearanceCatalog.WimoLabels : new Dictionary<string, LabelOverride>();
        await AppearanceWrites.WriteAsync(db, AppearanceCatalog.PresetAppearance[input.Preset!], labels, cancellationToken);
        return await AppearanceWrites.BuildAsync(db, cancellationToken);
    }
}
