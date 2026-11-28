using System.Text.Json.Nodes;
using Delivery.Application.Common.Interfaces;
using Delivery.Application.Common.Security;
using Delivery.Application.Common.Settings;
using Delivery.Application.Common.Validation;
using Delivery.Application.Partners.Dtos;
using Delivery.Application.Partners.Queries;
using Delivery.Domain.Common;
using FluentValidation;
using MediatR;

namespace Delivery.Application.Partners.Commands;

public sealed record PartnerAliasInput(string? State, int? Id);

/// <summary>
/// `PUT /settings/partners/aliases` : remplace la table d'alias (ex. « Reçu par livreur » → 22, sans code). Refusée si
/// elle rendrait la table des états incohérente (alias vers un état non posable, conflit avec un libellé).
/// </summary>
public sealed record UpdatePartnerAliasesCommand : IRequest<PartnerAliasesDto>
{
    public IReadOnlyList<PartnerAliasInput>? Aliases { get; init; }
}

public sealed class UpdatePartnerAliasesValidator : ZodValidator<UpdatePartnerAliasesCommand>
{
    public UpdatePartnerAliasesValidator()
    {
        RuleFor(x => x.Aliases).Required("array").Must(a => a is null || a.Count <= 200).WithMessage("too-large");
        RuleForEach(x => x.Aliases).Must(a => a is not null && !string.IsNullOrWhiteSpace(a.State) && a.State.Length <= 120).WithMessage("invalid-state")
            .Must(a => a?.Id is { } id && PartnerStates.IsPostable(id)).WithMessage("invalid-status");
    }
}

internal sealed class UpdatePartnerAliasesHandler(IAppDbContext db, ICurrentUser caller) : IRequestHandler<UpdatePartnerAliasesCommand, PartnerAliasesDto>
{
    public async Task<PartnerAliasesDto> Handle(UpdatePartnerAliasesCommand input, CancellationToken cancellationToken)
    {
        if (!caller.IsSuperAdmin()) throw BusinessException.Forbidden("Seul un administrateur règle les alias des partenaires.", new { reason = "partners-admin-only" });
        var aliases = input.Aliases!.Select(a => new KeyValuePair<string, int>(PartnerStates.Normalize(a.State), a.Id!.Value)).DistinctBy(a => a.Key).ToList();
        try
        {
            PartnerStates.Map(aliases);
        }
        catch (InvalidOperationException error)
        {
            throw BusinessException.Validation(error.Message, new { reason = "aliases-inconsistent" });
        }
        var company = await db.CompanyAsync(cancellationToken);
        var json = new JsonArray(aliases.Select(a => (JsonNode?)new JsonObject { ["state"] = a.Key, ["id"] = a.Value }).ToArray());
        await db.SetSettingAsync(company.Id, PartnerStates.AliasesSettingKey, json, cancellationToken);
        return await GetPartnerAliasesHandler.BuildAsync(db, cancellationToken);
    }
}
