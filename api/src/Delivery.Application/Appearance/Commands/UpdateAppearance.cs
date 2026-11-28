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

/// <summary>`PUT /settings/appearance` : position du compte, jeu d'icônes, style, lien de l'application mobile (super-admin).</summary>
public sealed record UpdateAppearanceCommand : IRequest<AppearanceSettingsDto>
{
    public string? AccountPosition { get; init; }
    public string? IconSet { get; init; }
    public string? Style { get; init; }
    /// <summary>Le lien de téléchargement de l'application ; absent = inchangé, vide = retiré (boutons masqués).</summary>
    public string? MobileAppUrl { get; init; }
}

public sealed class UpdateAppearanceValidator : ZodValidator<UpdateAppearanceCommand>
{
    public UpdateAppearanceValidator()
    {
        RuleFor(x => x.AccountPosition).Must(v => v is null || AppearanceCatalog.AccountPositions.Contains(v)).WithMessage(Zod.InvalidOption(AppearanceCatalog.AccountPositions));
        RuleFor(x => x.IconSet).Must(v => v is null || AppearanceCatalog.IconSets.Contains(v)).WithMessage(Zod.InvalidOption(AppearanceCatalog.IconSets));
        RuleFor(x => x.Style).Must(v => v is null || AppearanceCatalog.Styles.Contains(v)).WithMessage(Zod.InvalidOption(AppearanceCatalog.Styles));
        RuleFor(x => x.MobileAppUrl).Must(v => AppearanceCatalog.IsAppUrl(v?.Trim())).WithMessage("Invalid URL");
    }
}

internal sealed class UpdateAppearanceHandler(IAppDbContext db, ICurrentUser caller) : IRequestHandler<UpdateAppearanceCommand, AppearanceSettingsDto>
{
    public async Task<AppearanceSettingsDto> Handle(UpdateAppearanceCommand input, CancellationToken cancellationToken)
    {
        AppearanceWrites.AssertAdmin(caller);
        var current = await AppearanceCatalog.AppearanceAsync(db, cancellationToken);
        await AppearanceWrites.WriteAsync(db, new AppearanceDto(input.AccountPosition ?? current.AccountPosition, input.IconSet ?? current.IconSet, input.Style ?? current.Style), null, cancellationToken);
        if (input.MobileAppUrl is not null)
        {
            var url = input.MobileAppUrl.Trim();
            await db.SetSettingAsync((await db.CompanyAsync(cancellationToken)).Id, AppearanceCatalog.MobileAppUrlKey, url.Length == 0 ? null : JsonValue.Create(url), cancellationToken);
        }
        return await AppearanceWrites.BuildAsync(db, cancellationToken);
    }
}
