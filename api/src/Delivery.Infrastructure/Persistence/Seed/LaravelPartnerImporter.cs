using System.Security.Cryptography;
using System.Text;
using Delivery.Application.Common.Interfaces;
using Delivery.Application.Providers;
using Delivery.Domain.Entities;
using Delivery.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Delivery.Infrastructure.Persistence.Seed;

/// <summary>
/// Reprise des partenaires de l'API `partner/*` de Wimo Laravel : les comptes `users` qui portent un `partner_slug`.
/// Mêmes jetons (`api_token`, `api_token_previous`), gardés en empreinte SHA-256 seulement ; relançable (`legacy_mappings`
/// « partner ») : une relance met à jour jetons, nom et état. « Boraq » devient « Sonarpin » (slug `sonarpin`), l'ancien
/// slug `boraq` reste accepté comme route. Un compte technique .NET (inactif, sans rôle ni mot de passe) signe l'historique.
/// </summary>
public sealed class LaravelPartnerImporter(AppDbContext db)
{
    private const string Null = "\\N";

    /// <summary>slug Laravel → (slug .NET, nom affiché, anciens slugs acceptés comme route).</summary>
    private static readonly Dictionary<string, (string Slug, string Name, string[] Legacy)> Names = new(StringComparer.Ordinal)
    {
        ["riyalto"] = ("riyalto", "Riyalto Express", []),
        ["amadex"] = ("amadex", "Amadex", []),
        ["boraq"] = ("sonarpin", "Sonarpin", ["boraq"]),
        ["trend"] = ("trend", "Trendlivraison", []),
        ["livre24"] = ("livre24", "Livre24", []),
        ["metalivraison"] = ("metalivraison", "Metalivraison", []),
        ["JmproMarrakech"] = ("JmproMarrakech", "JM Pro Marrakech", []),
        ["IbexAgadir"] = ("IbexAgadir", "Ibex Agadir", []),
        ["SoanrpinTanger"] = ("SoanrpinTanger", "Sonarpin Tanger", []),
        ["Colivraison24"] = ("Colivraison24", "Colivraison24", []),
    };

    public sealed record Line(string LegacyId, string Slug, string Name, bool Active, bool HasToken, bool HasPrevious, string Outcome);

    public async Task<IReadOnlyList<Line>> ImportAsync(string folder, bool apply, CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(folder, "users.csv");
        var rows = ReferentialImporter.Csv.Read(path) ?? throw new FileNotFoundException("Table Laravel absente du dossier : users.csv");
        string? V(ReferentialImporter.Csv.Row row, string column) => row.Get(column) is { Length: > 0 } v && v != Null ? v : null;
        var lines = new List<Line>();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await AuditSilence.RunAsync(async () =>
        {
            foreach (var row in rows)
            {
                if (V(row, "partner_slug") is not { } legacySlug) continue;
                var legacyId = V(row, "id")!;
                var (slug, name, legacy) = Names.TryGetValue(legacySlug, out var known) ? known : (legacySlug, legacySlug, Array.Empty<string>());
                var token = V(row, "api_token");
                var previous = V(row, "api_token_previous");
                // `PartnerAuth` : partner_slug renseigné, enabled = 0, non supprimé.
                var active = token is not null && V(row, "enabled") == "0" && V(row, "deleted_at") is null;
                var fingerprint = Hash($"{slug}|{name}|{string.Join(',', legacy)}|{token}|{previous}|{active}");
                var mapping = await db.LegacyMappings.FirstOrDefaultAsync(m => m.Entity == "partner" && m.LegacyId == legacyId, cancellationToken);
                var partner = mapping is null ? null : await db.Partners.FirstOrDefaultAsync(p => p.Id == mapping.NewId, cancellationToken);
                partner ??= await db.Partners.FirstOrDefaultAsync(p => p.Slug == slug, cancellationToken);
                string outcome;
                if (partner is null)
                {
                    var email = V(row, "email") ?? $"system+{slug}@wimo.ma";
                    var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken)
                               ?? db.Users.Add(new User
                               {
                                   Email = email, FirstName = "Système", LastName = name, PasswordHash = "!", IsActive = false, Status = UserStatus.ACTIVE,
                                   JobTitle = "Partenaire API",
                               }).Entity;
                    partner = db.Partners.Add(new Partner { Slug = slug, UserId = user.Id }).Entity;
                    outcome = "créé";
                }
                else
                {
                    outcome = mapping?.Hash == fingerprint ? "identique" : "mis à jour";
                }
                partner.Name = name;
                partner.LegacySlugs = [.. legacy];
                partner.TokenHash = token is null ? null : ProviderTokens.Hash(token);
                partner.TokenPrefix = token is null ? null : token[..Math.Min(8, token.Length)];
                partner.PreviousTokenHash = previous is null ? null : ProviderTokens.Hash(previous);
                partner.IsActive = active;
                var now = DateTime.UtcNow;
                if (mapping is null)
                {
                    db.LegacyMappings.Add(new LegacyMapping { Entity = "partner", LegacyId = legacyId, NewId = partner.Id, Hash = fingerprint, ImportedAt = now, UpdatedAt = now });
                }
                else if (mapping.Hash != fingerprint || mapping.NewId != partner.Id)
                {
                    mapping.Hash = fingerprint;
                    mapping.NewId = partner.Id;
                    mapping.UpdatedAt = now;
                }
                await db.SaveChangesAsync(cancellationToken);
                lines.Add(new Line(legacyId, slug, name, active, token is not null, previous is not null, outcome));
            }
        });
        if (apply) await transaction.CommitAsync(cancellationToken);
        else await transaction.RollbackAsync(cancellationToken);
        return lines;
    }

    public static string Render(IReadOnlyList<Line> lines, bool apply)
    {
        var builder = new StringBuilder($"# Partenaires API ({(apply ? "appliqué" : "à blanc")})\n\n| Laravel | Slug | Nom | Actif | Jeton | Précédent | Résultat |\n| --- | --- | --- | --- | --- | --- | --- |\n");
        foreach (var l in lines) builder.Append($"| {l.LegacyId} | {l.Slug} | {l.Name} | {(l.Active ? "oui" : "non")} | {(l.HasToken ? "oui" : "non")} | {(l.HasPrevious ? "oui" : "non")} | {l.Outcome} |\n");
        return builder.ToString();
    }

    private static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
