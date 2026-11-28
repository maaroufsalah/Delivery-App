namespace Delivery.Application.Features.Dtos;

public sealed record FeatureDto(string Key, string Group, bool Enabled, bool BlocksWrites);

public sealed record FeatureProfileDto(string Key, IReadOnlyList<string> Disabled);

public sealed record FeatureSettingsDto(string Profile, IReadOnlyList<FeatureDto> Features, IReadOnlyList<FeatureProfileDto> Profiles);
