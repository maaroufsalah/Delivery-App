using System.Text.Json;
using Delivery.Api.Auth;
using Delivery.Api.Http;
using Delivery.Application.Partners;
using Delivery.Application.Partners.Commands;
using Delivery.Application.Partners.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Delivery.Api.Controllers;

/// <summary>
/// API partenaires de Wimo Laravel (`routes/api.php`, `partner.auth`) : mêmes routes, mêmes champs, mêmes réponses.
/// Les anciennes routes par partenaire restent des alias ; `sonarpin` s'ajoute à `boraq` (même partenaire, même jeton).
/// </summary>
[Route("partner")]
[Public]
public sealed class PartnerController(ISender sender) : ApiControllerBase(sender)
{
    [HttpPost("colis/state")]
    public async Task<IActionResult> UpdateState() =>
        PartnerJson.Write(await Sender.Send(new UpdatePartnerParcelStateCommand(PartnerJson.RequestOf(HttpContext, null), await PartnerJson.FieldsAsync(Request)), HttpContext.RequestAborted));

    [HttpGet("colis/states")]
    public async Task<IActionResult> States() =>
        PartnerJson.Write(await Sender.Send(new GetPartnerStatesQuery(PartnerJson.RequestOf(HttpContext, null)), HttpContext.RequestAborted));

    [HttpPost("{slug:regex(^(riyalto|amadex|boraq|trend|sonarpin)$)}/colis/state")]
    public async Task<IActionResult> UpdateStateLegacy(string slug) =>
        PartnerJson.Write(await Sender.Send(new UpdatePartnerParcelStateCommand(PartnerJson.RequestOf(HttpContext, slug), await PartnerJson.FieldsAsync(Request)), HttpContext.RequestAborted));
}

/// <summary>Écrans d'administration de l'API partenaires : partenaires, journal, alias d'états.</summary>
[Route("settings/partners")]
public sealed class PartnersAdminController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet]
    [RequirePermission("settings.read")]
    public Task<IActionResult> List() => Ok(new GetPartnersQuery());

    [HttpGet("calls")]
    [RequirePermission("settings.read")]
    public Task<IActionResult> Calls([FromQuery] string? partnerId, [FromQuery] string? code, [FromQuery] bool? accepted, [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50) =>
        Ok(new GetPartnerCallsQuery(partnerId, code, accepted, from?.ToUniversalTime(), to?.ToUniversalTime(), page, pageSize));

    [HttpGet("aliases")]
    [RequirePermission("settings.read")]
    public Task<IActionResult> Aliases() => Ok(new GetPartnerAliasesQuery());

    [HttpPut("aliases")]
    [RequirePermission("settings.write")]
    public Task<IActionResult> UpdateAliases([FromBody] UpdatePartnerAliasesCommand? body) => Ok(body ?? new UpdatePartnerAliasesCommand());
}
