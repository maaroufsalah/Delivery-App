using System.Text.Json.Nodes;
using Delivery.Application.Common.Interfaces;
using Delivery.Application.Common.Security;
using Delivery.Application.Common.Settings;
using Delivery.Application.Common.Validation;
using Delivery.Domain.Common;
using FluentValidation;
using MediatR;
using Delivery.Application.Appearance.Dtos;

namespace Delivery.Application.Appearance.Commands;

/// <summary>`PUT /settings/labels` : remplace les libellés personnalisés (`{ "nav.items.clients": { fr, ar, en } }`).</summary>
public sealed record UpdateLabelsCommand : IRequest<AppearanceSettingsDto>
{
    public IReadOnlyDictionary<string, LabelOverride>? Labels { get; init; }
}

public sealed class UpdateLabelsValidator : ZodValidator<UpdateLabelsCommand>
{
    public UpdateLabelsValidator()
    {
        RuleFor(x => x.Labels).Required("object").Must(l => l is null || l.Count <= AppearanceCatalog.MaxLabels).WithMessage("too-large");
    }

    protected override void Refine(UpdateLabelsCommand value, Action<string, string> issue)
    {
        foreach (var (key, label) in value.Labels ?? new Dictionary<string, LabelOverride>())
        {
            if (!AppearanceCatalog.IsLabelKey(key)) issue("labels", $"invalid-key:{key}");
            foreach (var text in new[] { label?.Fr, label?.Ar, label?.En })
            {
                if (text is not null && text.Length > AppearanceCatalog.MaxLabelLength) issue("labels", $"too-long:{key}");
            }
        }
    }
}

internal sealed class UpdateLabelsHandler(IAppDbContext db, ICurrentUser caller) : IRequestHandler<UpdateLabelsCommand, AppearanceSettingsDto>
{
    public async Task<AppearanceSettingsDto> Handle(UpdateLabelsCommand input, CancellationToken cancellationToken)
    {
        AppearanceWrites.AssertAdmin(caller);
        await AppearanceWrites.WriteAsync(db, null, input.Labels!, cancellationToken);
        return await AppearanceWrites.BuildAsync(db, cancellationToken);
    }
}
