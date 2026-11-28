using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Delivery.Application.Common.Interfaces;
using Delivery.Application.Common.Settings;

namespace Delivery.Application.Partners;

/// <summary>Un état posable par un partenaire : identifiant Wimo Laravel, libellé, forme normalisée.</summary>
public sealed record PartnerState(int Id, string Label, string State);

/// <summary>
/// `PartnerStateCatalogue` de Wimo Laravel : les 35 états livreur de `colis_statuts` (hors 1, 2 et 19), leurs
/// libellés de production, la normalisation des libellés reçus et les alias courts (`annule` → 27, `retour` → 5).
/// Les identifiants sont ceux de Laravel (réponses identiques) ; <see cref="ToStatusId"/> donne le statut .NET.
/// </summary>
public static partial class PartnerStates
{
    public const string AliasesSettingKey = "partners.stateAliases";

    private static readonly (int Id, string Label)[] Labels =
    [
        (3, "Colis Ramassée"), (4, "Livré"), (5, "Retourné"), (6, "Refusé"), (7, "Expedié"), (8, "Hors zone"), (9, "Injoignable"),
        (10, "Numéro erroné"), (11, "1er appel Pas de réponse"), (12, "En cours d'expédition"), (13, "En cours de livraison"), (14, "Reporté"),
        (15, "En agence destination"), (16, "En attente de livraison"), (17, "En cours de ramassage"), (18, "Ramassé par le livreur"),
        (20, "En attente de retour"), (21, "En cours de récupération"), (22, "Récupéré par livreur"), (23, "Retour récupéré"), (24, "En cours de retour"),
        (25, "Boite vocale"), (26, "Client en voyage"), (27, "Annulé par le client"), (28, "Client déjà livré"), (29, "Pas intéressé"),
        (30, "Au guichet Amana"), (31, "En stock"), (32, "2eme appel Pas de réponse"), (33, "3eme appel Pas de réponse"),
        (34, "1er appel Pas de réponse + SMS"), (35, "2eme appel Pas de réponse + SMS"), (36, "3eme appel Pas de réponse + SMS"),
        (37, "Envoi erroné (Faute destination)"), (38, "Programmé"),
    ];

    /// <summary>`ALIAS_COURTS` de Laravel, dans son ordre (valeur par défaut de la table d'alias des Paramètres).</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, int>> DefaultAliases =
    [
        new("livre", 4), new("refuse", 6), new("reporte", 14), new("en cours de livraison", 13), new("hors zone", 8),
        new("injoignable", 9), new("ramasse", 3), new("retourne", 5), new("annule", 27), new("retour", 5),
    ];

    public static readonly IReadOnlyList<PartnerState> All = Labels.Select(l => new PartnerState(l.Id, l.Label, Normalize(l.Label))).ToList();

    public static bool IsPostable(int id) => Labels.Any(l => l.Id == id);

    public static string? LabelOf(int id) => Labels.FirstOrDefault(l => l.Id == id).Label;

    /// <summary>
    /// Statut .NET d'un état Laravel : mêmes identifiants, sauf les trois tranchés à la reprise
    /// (`docs/migration/laravel-mapping.md`) : 15 → 16, 30 → 7, 36 → 33.
    /// </summary>
    public static int ToStatusId(int legacyId) => legacyId switch { 15 => 16, 30 => 7, 36 => 33, _ => legacyId };

    /// <summary>`normalizeState` : minuscules, accents retirés, `-` et `_` en espaces, le reste hors [a-z0-9 ] supprimé.</summary>
    public static string Normalize(string? value)
    {
        var state = (value ?? string.Empty).Trim().ToLowerInvariant();
        var builder = new StringBuilder(state.Length);
        foreach (var c in state)
        {
            builder.Append(c switch
            {
                'à' or 'á' or 'â' or 'ä' or 'ã' or 'å' => 'a',
                'è' or 'é' or 'ê' or 'ë' => 'e',
                'ì' or 'í' or 'î' or 'ï' => 'i',
                'ò' or 'ó' or 'ô' or 'ö' or 'õ' => 'o',
                'ù' or 'ú' or 'û' or 'ü' => 'u',
                'ç' => 'c',
                'ñ' => 'n',
                '-' or '_' => ' ',
                _ => c,
            });
        }
        state = NotAllowed().Replace(builder.ToString(), string.Empty);
        return Spaces().Replace(state, " ").Trim();
    }

    /// <summary>La table d'alias en vigueur : celle des Paramètres, sinon celle de Laravel.</summary>
    public static async Task<IReadOnlyList<KeyValuePair<string, int>>> AliasesAsync(IAppDbContext db, CancellationToken cancellationToken)
    {
        var stored = await db.SettingAsync(AliasesSettingKey, cancellationToken);
        if (stored is not { ValueKind: JsonValueKind.Array } array) return DefaultAliases;
        var aliases = new List<KeyValuePair<string, int>>();
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("state", out var s) && s.ValueKind == JsonValueKind.String
                && item.TryGetProperty("id", out var i) && i.TryGetInt32(out var id))
            {
                aliases.Add(new(Normalize(s.GetString()), id));
            }
        }
        return aliases;
    }

    /// <summary>
    /// `stateMap()` : libellés normalisés puis alias. Une table incohérente (alias vers un état non posable, alias en
    /// conflit avec un libellé) lève <see cref="InvalidOperationException"/> → `server_misconfigured`.
    /// </summary>
    public static Dictionary<string, int> Map(IReadOnlyList<KeyValuePair<string, int>> aliases)
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var state in All)
        {
            if (state.State.Length == 0 || !map.TryAdd(state.State, state.Id)) throw new InvalidOperationException($"Libellé ambigu : {state.Label}");
        }
        foreach (var (alias, id) in aliases)
        {
            if (alias.Length == 0) throw new InvalidOperationException("Alias vide.");
            if (!IsPostable(id)) throw new InvalidOperationException($"Alias « {alias} » vers un état non posable ({id}).");
            if (map.TryGetValue(alias, out var existing) && existing != id) throw new InvalidOperationException($"Alias « {alias} » en conflit avec l'état {existing}.");
            map[alias] = id;
        }
        return map;
    }

    /// <summary>`strip_tags` + décodage HTML + `trim`, 255 caractères au plus : le commentaire est gardé en texte.</summary>
    public static string? CleanComment(string? value)
    {
        if (value is null) return null;
        var text = Tags().Replace(value, string.Empty);
        text = System.Net.WebUtility.HtmlDecode(text).Trim();
        if (text.Length == 0) return null;
        return text.Length > 255 ? text[..255] : text;
    }

    /// <summary>La règle `date` de Laravel (`strtotime`), au plus proche : une date ou date-heure lisible.</summary>
    public static bool TryParseDate(string value, out DateTime date) =>
        DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out date);

    [GeneratedRegex("[^a-z0-9 ]")]
    private static partial Regex NotAllowed();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Tags();
}
