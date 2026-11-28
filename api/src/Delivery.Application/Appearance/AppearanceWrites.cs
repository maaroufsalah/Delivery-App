using System.Text.Json.Nodes;
using Delivery.Application.Common.Interfaces;
using Delivery.Application.Common.Security;
using Delivery.Application.Common.Settings;
using Delivery.Application.Common.Validation;
using Delivery.Domain.Common;
using FluentValidation;
using MediatR;
using Delivery.Application.Appearance.Dtos;

namespace Delivery.Application.Appearance;

internal static class AppearanceWrites
{
    public static void AssertAdmin(ICurrentUser caller)
    {
        if (!caller.IsSuperAdmin()) throw BusinessException.Forbidden("Seul un administrateur règle l'apparence de l'espace.", new { reason = "appearance-admin-only" });
    }

    public static async Task WriteAsync(IAppDbContext db, AppearanceDto? appearance, IReadOnlyDictionary<string, LabelOverride>? labels, CancellationToken cancellationToken)
    {
        var company = await db.CompanyAsync(cancellationToken);
        if (appearance is not null)
        {
            await db.SetSettingAsync(company.Id, AppearanceCatalog.AccountPositionKey, appearance.AccountPosition, cancellationToken);
            await db.SetSettingAsync(company.Id, AppearanceCatalog.IconSetKey, appearance.IconSet, cancellationToken);
            await db.SetSettingAsync(company.Id, AppearanceCatalog.StyleKey, appearance.Style, cancellationToken);
        }
        if (labels is not null)
        {
            var json = new JsonObject();
            foreach (var (key, label) in labels.OrderBy(l => l.Key, StringComparer.Ordinal))
            {
                var entry = new JsonObject();
                if (!string.IsNullOrWhiteSpace(label.Fr)) entry["fr"] = label.Fr.Trim();
                if (!string.IsNullOrWhiteSpace(label.Ar)) entry["ar"] = label.Ar.Trim();
                if (!string.IsNullOrWhiteSpace(label.En)) entry["en"] = label.En.Trim();
                if (entry.Count > 0) json[key] = entry;
            }
            await db.SetSettingAsync(company.Id, AppearanceCatalog.LabelsKey, json, cancellationToken);
        }
    }

    public static async Task<AppearanceSettingsDto> BuildAsync(IAppDbContext db, CancellationToken cancellationToken)
    {
        var appearance = await AppearanceCatalog.AppearanceAsync(db, cancellationToken);
        return new AppearanceSettingsDto(appearance.AccountPosition, appearance.IconSet, appearance.Style, await AppearanceCatalog.LabelsAsync(db, cancellationToken), AppearanceCatalog.Presets, await AppearanceCatalog.MobileAppUrlAsync(db, cancellationToken));
    }
}
