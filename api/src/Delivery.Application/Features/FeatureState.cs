using System.Text.Json;
using Delivery.Application.Common.Interfaces;
using Delivery.Application.Common.Settings;

namespace Delivery.Application.Features;

/// <summary>Lecture du réglage `features.disabled` (absent = profil « Complet », tout activé).</summary>
public static class FeatureState
{
    public static async Task<IReadOnlySet<string>> DisabledAsync(IAppDbContext db, CancellationToken cancellationToken)
    {
        var value = await db.SettingAsync(FeatureCatalog.SettingKey, cancellationToken);
        if (value is not { ValueKind: JsonValueKind.Array } array) return new HashSet<string>(StringComparer.Ordinal);
        return array.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).Where(FeatureCatalog.IsKnown).ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>`{ clé: activée }` pour toutes les fonctionnalités du catalogue, dans son ordre.</summary>
    public static async Task<Dictionary<string, bool>> MapAsync(IAppDbContext db, CancellationToken cancellationToken)
    {
        var disabled = await DisabledAsync(db, cancellationToken);
        return FeatureCatalog.All.ToDictionary(f => f.Key, f => !disabled.Contains(f.Key), StringComparer.Ordinal);
    }

    /// <summary>Le profil dont la liste correspond exactement aux fonctionnalités cachées, sinon « personnalisé ».</summary>
    public static string ProfileOf(IReadOnlySet<string> disabled) =>
        FeatureCatalog.Profiles.FirstOrDefault(p => p.Value.Count == disabled.Count && p.Value.All(disabled.Contains)).Key ?? "custom";
}
