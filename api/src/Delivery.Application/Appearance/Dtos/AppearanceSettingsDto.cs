namespace Delivery.Application.Appearance.Dtos;

/// <summary>L'apparence de l'espace et ses libellés personnalisés.</summary>
public sealed record AppearanceSettingsDto(string AccountPosition, string IconSet, string Style, IReadOnlyDictionary<string, LabelOverride> Labels, IReadOnlyList<string> Presets, string? MobileAppUrl);
