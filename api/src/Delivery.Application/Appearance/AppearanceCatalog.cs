using System.Text.Json;
using System.Text.RegularExpressions;
using Delivery.Application.Common.Interfaces;
using Delivery.Application.Common.Settings;

namespace Delivery.Application.Appearance;

/// <summary>Un libellé personnalisé : une valeur par langue (absente = texte par défaut).</summary>
public sealed record LabelOverride(string? Fr, string? Ar, string? En);

/// <summary>L'apparence de l'espace, lue par le web et le mobile (`GET /public/company`, champ `appearance`).</summary>
public sealed record AppearanceDto(string AccountPosition, string IconSet, string Style);

/// <summary>
/// IDENTITÉ VISUELLE paramétrable — chantier « Identité Wimo ». Affichage seulement : aucune règle métier ni aucun
/// calcul ne lit ces réglages. Position du compte, jeu d'icônes, style, libellés personnalisés, et les deux
/// préréglages : « classique » (le rendu d'origine) et « wimo » (l'ancien Wimo Laravel).
/// </summary>
public static partial class AppearanceCatalog
{
    public const string AccountPositionKey = "appearance.accountPosition";
    public const string IconSetKey = "appearance.iconSet";
    public const string StyleKey = "appearance.style";
    public const string LabelsKey = "labels.overrides";
    /// <summary>Le lien de téléchargement de l'application mobile (bouton du web, QR code) ; changé au passage en prod sans code.</summary>
    public const string MobileAppUrlKey = "mobileApp.url";
    public const int MaxUrlLength = 500;

    public static bool IsAppUrl(string? url) =>
        string.IsNullOrEmpty(url) || (url.Length <= MaxUrlLength && Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp));

    public static async Task<string?> MobileAppUrlAsync(IAppDbContext db, CancellationToken cancellationToken)
    {
        var stored = await db.SettingAsync(MobileAppUrlKey, cancellationToken);
        return stored is { ValueKind: JsonValueKind.String } v && v.GetString()!.Length > 0 && IsAppUrl(v.GetString()) ? v.GetString() : null;
    }

    public static readonly string[] AccountPositions = ["top", "sidebar"];
    public static readonly string[] IconSets = ["classic", "wimo"];
    public static readonly string[] Styles = ["classic", "wimo"];
    public static readonly string[] Presets = ["classique", "wimo"];

    /// <summary>Défaut d'une nouvelle installation : compte en haut à droite, icônes et style classiques.</summary>
    public static readonly AppearanceDto Default = new("top", "classic", "classic");

    public static readonly IReadOnlyDictionary<string, AppearanceDto> PresetAppearance = new Dictionary<string, AppearanceDto>(StringComparer.Ordinal)
    {
        ["classique"] = new("sidebar", "classic", "classic"),
        ["wimo"] = new("top", "wimo", "wimo"),
    };

    public const int MaxLabels = 2000;
    public const int MaxLabelLength = 160;

    public static bool IsLabelKey(string key) => key.Length is > 0 and <= 120 && LabelKeyPattern().IsMatch(key);

    public static async Task<AppearanceDto> AppearanceAsync(IAppDbContext db, CancellationToken cancellationToken)
    {
        var all = await db.AllSettingsAsync(null, cancellationToken);
        string Pick(string key, string[] allowed, string fallback) =>
            all.TryGetValue(key, out var v) && v.ValueKind == JsonValueKind.String && allowed.Contains(v.GetString()) ? v.GetString()! : fallback;
        return new AppearanceDto(Pick(AccountPositionKey, AccountPositions, Default.AccountPosition), Pick(IconSetKey, IconSets, Default.IconSet), Pick(StyleKey, Styles, Default.Style));
    }

    public static async Task<IReadOnlyDictionary<string, LabelOverride>> LabelsAsync(IAppDbContext db, CancellationToken cancellationToken)
    {
        var stored = await db.SettingAsync(LabelsKey, cancellationToken);
        var labels = new SortedDictionary<string, LabelOverride>(StringComparer.Ordinal);
        if (stored is not { ValueKind: JsonValueKind.Object } map) return labels;
        foreach (var entry in map.EnumerateObject())
        {
            if (!IsLabelKey(entry.Name) || entry.Value.ValueKind != JsonValueKind.Object) continue;
            string? Text(string locale) => entry.Value.TryGetProperty(locale, out var t) && t.ValueKind == JsonValueKind.String && t.GetString()!.Trim().Length > 0 ? t.GetString()!.Trim() : null;
            var label = new LabelOverride(Text("fr"), Text("ar"), Text("en"));
            if (label.Fr is not null || label.Ar is not null || label.En is not null) labels[entry.Name] = label;
        }
        return labels;
    }

    /// <summary>
    /// Préréglage « wimo » : les noms de l'ancien Wimo Laravel (menu `AdminSideBar.vue`, statuts `colis_statuts`).
    /// Clés = chemins des messages du web (`nav.items.clients`) ; les statuts (`status.<clé>`) valent aussi sur le mobile.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, LabelOverride> WimoLabels = new SortedDictionary<string, LabelOverride>(StringComparer.Ordinal)
    {
        ["nav.sections.billing"] = new("Facturation et règlement", null, null),
        ["nav.sections.returns"] = new("Gestion des retours", "إدارة المرتجعات", "Returns management"),
        ["nav.items.routes"] = new("Boxes", "الصناديق", "Boxes"),
        ["routes.title"] = new("Boxes", "الصناديق", "Boxes"),
        ["nav.items.clients"] = new("Gestion clients", "إدارة العملاء", "Clients management"),
        ["nav.items.couriers"] = new("Gestion livreurs", "إدارة الموزعين", "Couriers management"),
        ["accounts.couriers.title"] = new("Gestion livreurs", "إدارة الموزعين", "Couriers management"),
        ["nav.items.storage"] = new("Entreposage", null, null),
        ["warehouse.storage.title"] = new("Entreposage", null, null),
        ["nav.items.remittances"] = new("Recettes livreurs", "مداخيل الموزعين", "Courier receipts"),
        ["nav.items.payments"] = new("Historique des règlements", null, null),
        ["finance.payments.title"] = new("Historique des règlements", null, null),
        ["nav.items.pricing"] = new("Tarifications", null, null),
        ["referential.pricing.title"] = new("Tarifications", null, null),
        ["nav.items.returnsPending"] = new("Chercher le retour", null, null),
        ["returns.pending.title"] = new("Chercher le retour", null, null),
        ["nav.items.returnHandovers"] = new("Retours livreurs", null, null),
        ["nav.items.returnSlips"] = new("Retours clients", null, null),
        ["public.track.title"] = new("Suivi", "التتبع", "Tracking"),
        ["status.picked-up"] = new("Colis Ramassée", null, null),
        ["status.shipped"] = new("Expedié", null, null),
        ["status.no-answer-1"] = new("1er appel Pas de réponse", null, null),
        ["status.no-answer-2"] = new("2eme appel Pas de réponse", null, null),
        ["status.no-answer-3"] = new("3eme appel Pas de réponse", null, null),
        ["status.no-answer-1-sms"] = new("1er appel Pas de réponse + SMS", null, null),
        ["status.no-answer-2-sms"] = new("2eme appel Pas de réponse + SMS", null, null),
        ["status.recovered-by-courier"] = new("Récupéré par livreur", null, null),
        ["status.voicemail"] = new("Boite vocale", null, null),
        ["status.wrong-destination"] = new("Envoi erroné (Faute destination)", null, null),
    };

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9._\-]*$")]
    private static partial Regex LabelKeyPattern();
}
