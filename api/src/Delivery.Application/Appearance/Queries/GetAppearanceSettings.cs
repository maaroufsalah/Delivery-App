using System.Text.Json.Nodes;
using Delivery.Application.Common.Interfaces;
using Delivery.Application.Common.Security;
using Delivery.Application.Common.Settings;
using Delivery.Application.Common.Validation;
using Delivery.Domain.Common;
using FluentValidation;
using MediatR;
using Delivery.Application.Appearance.Dtos;

namespace Delivery.Application.Appearance.Queries;

/// <summary>`GET /settings/appearance` : l'apparence de l'espace et ses libellés personnalisés.</summary>
public sealed record GetAppearanceSettingsQuery : IRequest<AppearanceSettingsDto>;

internal sealed class GetAppearanceSettingsHandler(IAppDbContext db) : IRequestHandler<GetAppearanceSettingsQuery, AppearanceSettingsDto>
{
    public Task<AppearanceSettingsDto> Handle(GetAppearanceSettingsQuery request, CancellationToken cancellationToken) => AppearanceWrites.BuildAsync(db, cancellationToken);
}
