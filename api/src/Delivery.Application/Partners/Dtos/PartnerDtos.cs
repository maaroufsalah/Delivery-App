namespace Delivery.Application.Partners.Dtos;

public sealed record PartnerListItemDto(string Id, string Slug, string Name, IReadOnlyList<string> LegacySlugs, bool IsActive, string? TokenPrefix, bool HasPreviousToken,
    DateTime? LastCallAt, int CallsLast7Days, int RefusedLast7Days);

public sealed record PartnerCallDto(string Id, DateTime At, string? PartnerId, string? PartnerName, string Route, string? Ip, string? ParcelCode, string? State, string? Normalized,
    int? LegacyStatusId, int? FromStatusId, int? ToStatusId, bool Accepted, string Outcome, string? Reason, int HttpStatus, string? Comment, int DurationMs);

public sealed record PartnerCallPageDto(IReadOnlyList<PartnerCallDto> Items, int Total, int Page, int PageSize);

public sealed record PartnerAliasDto(string State, int Id, string? Label);

public sealed record PartnerStateDto(int Id, string Label, string State);

public sealed record PartnerAliasesDto(IReadOnlyList<PartnerAliasDto> Aliases, IReadOnlyList<PartnerStateDto> States);
