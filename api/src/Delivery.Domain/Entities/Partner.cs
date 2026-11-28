using Delivery.Domain.Common;

namespace Delivery.Domain.Entities;

/// <summary>
/// Un partenaire de l'API `partner/*` de Wimo Laravel (Riyalto, Amadex, Sonarpin…) : identifié par son seul jeton
/// (empreinte SHA-256, jamais le jeton en clair), son ancien jeton reste accepté. `LegacySlugs` : anciens noms encore
/// acceptés comme route (`/partner/boraq/colis/state` pour Sonarpin).
/// </summary>
public partial class Partner
{
    public string Id { get; set; } = Cuid.New();
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<string> LegacySlugs { get; set; } = [];
    public string? TokenHash { get; set; }
    public string? TokenPrefix { get; set; }
    public string? PreviousTokenHash { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Le compte technique (inactif, sans rôle) qui signe l'historique des colis.</summary>
    public string UserId { get; set; } = string.Empty;

    public DateTime? LastCallAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public User User { get; set; } = null!;
}

/// <summary>Une requête reçue sur `partner/*`, acceptée ou refusée, avec le motif exact.</summary>
public partial class PartnerCall
{
    public string Id { get; set; } = Cuid.New();
    public string? PartnerId { get; set; }
    public string Route { get; set; } = string.Empty;
    public string? Ip { get; set; }
    public string? ParcelCode { get; set; }
    public string? ParcelId { get; set; }
    public string? State { get; set; }
    public string? Normalized { get; set; }
    public int? LegacyStatusId { get; set; }
    public int? FromStatusId { get; set; }
    public int? ToStatusId { get; set; }
    public bool Accepted { get; set; }
    public string Outcome { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public int HttpStatus { get; set; }
    public string? Comment { get; set; }
    public int DurationMs { get; set; }
    public DateTime At { get; set; }
    public Partner? Partner { get; set; }
}
