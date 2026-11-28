namespace Delivery.Application.Features;

/// <summary>Une fonctionnalité qu'un administrateur peut cacher.</summary>
/// <param name="Key">Clé stable, lue par le web et le mobile.</param>
/// <param name="Group">Rubrique de l'onglet « Fonctionnalités ».</param>
/// <param name="WritePrefixes">
/// Routes (sans `/api/`) dont les écritures (POST, PUT, PATCH, DELETE) répondent 404 quand la fonctionnalité est
/// cachée. Les lectures restent ouvertes : les calculs et les tableaux de bord en ont besoin. `*` remplace un segment.
/// Une fonctionnalité sans route ne touche que l'affichage et la saisie (champ, colonne, badge).
/// </param>
public sealed record FeatureDefinition(string Key, string Group, IReadOnlyList<string> WritePrefixes);

/// <summary>
/// Le catalogue des fonctionnalités paramétrables. Règle d'argent : cacher une fonctionnalité ne change que
/// l'affichage et la saisie ; aucun moteur de calcul (frais, remises, commission, net livreur, RF-, factures,
/// règlements, OV, tableaux de bord) ne lit ce réglage, et aucune donnée n'est modifiée ni supprimée.
/// </summary>
public static class FeatureCatalog
{
    public const string SettingKey = "features.disabled";
    public const string ProfileSettingKey = "features.profile";

    public const string ProClients = "proClients";
    public const string CodPayouts = "codPayouts";
    public const string Bl = "bl";
    public const string Cartons = "cartons";
    public const string Vat = "vat";
    public const string CourierSalary = "courierSalary";
    public const string PettyCash = "pettyCash";
    public const string Cheques = "cheques";
    public const string TransferOrders = "transferOrders";
    public const string Warehouse = "warehouse";
    public const string CourierStock = "courierStock";
    public const string Exchanges = "exchanges";
    public const string Claims = "claims";
    public const string Announcements = "announcements";
    public const string ExcelImports = "excelImports";
    public const string Providers = "providers";
    public const string ReturnHandovers = "returnHandovers";
    public const string ReturnSlips = "returnSlips";

    public static readonly IReadOnlyList<FeatureDefinition> All =
    [
        new(ProClients, "clients", ["invoices-pro"]),
        new(CodPayouts, "finance", ["cod-payouts"]),
        new(Vat, "finance", []),
        new(Bl, "operations", ["bl"]),
        new(Cartons, "operations", []),
        new(Exchanges, "operations", ["exchanges"]),
        new(ExcelImports, "operations", ["parcels/import", "orders/import", "products/import", "pricing-rules/by-origin/*/import"]),
        new(ReturnHandovers, "returns", ["return-handovers"]),
        new(ReturnSlips, "returns", ["return-slips"]),
        new(CourierSalary, "couriers", []),
        new(CourierStock, "couriers", ["courier-stock"]),
        new(PettyCash, "finance", ["petty-cash", "courier/me/petty-cash"]),
        new(Cheques, "finance", ["cheques"]),
        new(TransferOrders, "finance", ["transfer-orders"]),
        new(Warehouse, "warehouse", ["products", "stock", "storage-requests", "orders"]),
        new(Claims, "engagement", ["claims"]),
        new(Announcements, "engagement", ["announcements"]),
        new(Providers, "integrations", ["settings/providers"]),
    ];

    public const string ProfileComplete = "complet";
    public const string ProfileWimo = "essentiel-wimo";

    /// <summary>
    /// Les profils : « Complet » (tout activé, défaut d'une nouvelle installation) et « Essentiel Wimo » (le menu de
    /// l'ancien Wimo Laravel : tableau de bord, colis et échanges, bons de dépôt et de ramassage, circuits, retours,
    /// facturation clients et livreurs, warehouse, comptes, réclamations, référentiel et actualités).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Profiles = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
    {
        [ProfileComplete] = [],
        [ProfileWimo] = [ProClients, CodPayouts, Vat, Bl, Cartons, ExcelImports, CourierSalary, CourierStock, PettyCash, Cheques, TransferOrders, Providers],
    };

    public static bool IsKnown(string key) => All.Any(f => f.Key == key);

    /// <summary>La fonctionnalité cachée qui ferme cette écriture, sinon null. `path` sans `/api/`, sans `/` de tête.</summary>
    public static string? BlockingFeature(IReadOnlySet<string> disabled, string path)
    {
        if (disabled.Count == 0) return null;
        var segments = path.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        // L'API des partenaires (`partner/*`, alias compris) ne dépend d'AUCUN interrupteur : un profil ne la coupe jamais.
        // « Prestataires » ne cache que son écran de jetons.
        if (segments.Length > 0 && string.Equals(segments[0], "partner", StringComparison.OrdinalIgnoreCase)) return null;
        foreach (var feature in All)
        {
            if (!disabled.Contains(feature.Key)) continue;
            foreach (var prefix in feature.WritePrefixes)
            {
                var parts = prefix.Split('/');
                if (parts.Length > segments.Length) continue;
                var match = true;
                for (var i = 0; i < parts.Length && match; i++)
                {
                    match = parts[i] == "*" || string.Equals(parts[i], segments[i], StringComparison.OrdinalIgnoreCase);
                }
                if (match) return feature.Key;
            }
        }
        return null;
    }
}
