using System.Text.Json.Nodes;
using Delivery.Api.Auth;
using Delivery.Application.Appearance.Commands;
using Delivery.Application.Appearance.Queries;
using Delivery.Application.Features.Commands;
using Delivery.Application.Features.Queries;
using Delivery.Application.Settings.Commands;
using Delivery.Application.Settings.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Delivery.Api.Controllers;

[Route("settings")]
public sealed class SettingsController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet("company")]
    [RequirePermission("settings.read")]
    public Task<IActionResult> GetCompany() => Ok(new GetCompanySettingsQuery());

    [HttpGet("business")]
    [RequirePermission("settings.read")]
    public Task<IActionResult> GetBusiness() => Ok(new GetBusinessSettingsQuery());

    [HttpPatch("business")]
    [RequirePermission("settings.write")]
    public Task<IActionResult> UpdateBusiness([FromBody] UpdateBusinessSettingsCommand? body) => Ok(body ?? new UpdateBusinessSettingsCommand());

    [HttpGet("finance")]
    [RequirePermission("settings.read")]
    public Task<IActionResult> GetFinance() => Ok(new GetFinanceSettingsQuery());

    [HttpPatch("finance")]
    [RequirePermission("settings.write")]
    public Task<IActionResult> UpdateFinance([FromBody] UpdateFinanceSettingsCommand? body) => Ok(body ?? new UpdateFinanceSettingsCommand());

    [HttpPost("logo")]
    [RequirePermission("settings.write")]
    public Task<IActionResult> UploadLogo([FromBody] UploadLogoCommand? body) => Created(body ?? new UploadLogoCommand());

    [HttpPatch("company")]
    [RequirePermission("settings.write")]
    public Task<IActionResult> UpdateCompany([FromBody] JsonNode? body) => Ok(new UpdateCompanySettingsCommand(body));

    [HttpGet("theme")]
    [RequirePermission("settings.read")]
    public Task<IActionResult> GetTheme() => Ok(new GetThemeWorkbenchQuery());

    [HttpPost("theme/restore/{which}")]
    [RequirePermission("settings.write")]
    public Task<IActionResult> RestoreTheme(string which) => Created(new RestoreThemeCommand(which));

    [HttpPatch("theme")]
    [RequirePermission("settings.write")]
    public Task<IActionResult> UpdateTheme([FromBody] JsonNode? body) => Ok(new UpdateThemeCommand(body));

    [HttpGet("appearance")]
    [RequirePermission("settings.read")]
    public Task<IActionResult> GetAppearance() => Ok(new GetAppearanceSettingsQuery());

    [HttpPut("appearance")]
    [RequirePermission("settings.write")]
    public Task<IActionResult> UpdateAppearance([FromBody] UpdateAppearanceCommand? body) => Ok(body ?? new UpdateAppearanceCommand());

    [HttpPut("labels")]
    [RequirePermission("settings.write")]
    public Task<IActionResult> UpdateLabels([FromBody] UpdateLabelsCommand? body) => Ok(body ?? new UpdateLabelsCommand());

    [HttpPost("identity-preset")]
    [RequirePermission("settings.write")]
    public Task<IActionResult> ApplyIdentityPreset([FromBody] ApplyIdentityPresetCommand? body) => Ok(body ?? new ApplyIdentityPresetCommand(null));

    [HttpGet("features")]
    [RequirePermission("settings.read")]
    public Task<IActionResult> GetFeatures() => Ok(new GetFeatureSettingsQuery());

    [HttpPut("features")]
    [RequirePermission("settings.write")]
    public Task<IActionResult> UpdateFeatures([FromBody] UpdateFeaturesCommand? body) => Ok(body ?? new UpdateFeaturesCommand());
}
