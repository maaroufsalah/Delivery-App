using Delivery.Application.Common.Interfaces;
using Delivery.Application.Common.Models;
using Delivery.Application.Appearance;
using Delivery.Application.Features;
using Delivery.Application.Settings;
using Delivery.Application.Settings.Dtos;
using Delivery.Domain.Common;
using Delivery.Domain.Enums;
using Delivery.Domain.Pricing;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Delivery.Application.Public.Queries;

/// <summary>`GET /public/company` : la marque de l'espace, lue sans session (pas de raison sociale Pro).</summary>
public sealed record GetPublicCompanyQuery : IRequest<CompanySettingsDto>;

internal sealed class GetPublicCompanyHandler(IAppDbContext db, IConfiguration configuration) : IRequestHandler<GetPublicCompanyQuery, CompanySettingsDto>
{
    public async Task<CompanySettingsDto> Handle(GetPublicCompanyQuery request, CancellationToken cancellationToken)
    {
        var company = await PublicCompany.CurrentAsync(db, cancellationToken);
        var label = (configuration["APP_ENV"] ?? "production") switch
        {
            "development" => "DEV",
            "recette" => "RECETTE",
            "uat" => "UAT",
            _ => null,
        };
        return CompanySettingsDto.From(company) with
        {
            ProLegalName = null,
            ProTaxId = null,
            // `features` : les interrupteurs lus au démarrage par le web et le mobile (sans nouvel APK).
            Extra = new Dictionary<string, object?>
            {
                ["environmentLabel"] = label,
                ["features"] = await FeatureState.MapAsync(db, cancellationToken),
                // Identité visuelle : position du compte, icônes, style, libellés personnalisés (affichage seulement).
                ["appearance"] = await AppearanceCatalog.AppearanceAsync(db, cancellationToken),
                ["labels"] = await AppearanceCatalog.LabelsAsync(db, cancellationToken),
                // Le lien de téléchargement de l'application mobile (boutons du web), `null` = pas de bouton.
                ["mobileAppUrl"] = await AppearanceCatalog.MobileAppUrlAsync(db, cancellationToken),
            },
        };
    }
}
