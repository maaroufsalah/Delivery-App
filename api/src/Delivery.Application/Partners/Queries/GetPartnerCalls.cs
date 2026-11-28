using Delivery.Application.Common.Interfaces;
using Delivery.Application.Partners.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Delivery.Application.Partners.Queries;

/// <summary>`GET /settings/partners/calls` : le journal des requêtes partenaires, du plus récent au plus ancien.</summary>
public sealed record GetPartnerCallsQuery(string? PartnerId, string? Code, bool? Accepted, DateTime? From, DateTime? To, int Page = 1, int PageSize = 50) : IRequest<PartnerCallPageDto>;

internal sealed class GetPartnerCallsHandler(IAppDbContext db) : IRequestHandler<GetPartnerCallsQuery, PartnerCallPageDto>
{
    public async Task<PartnerCallPageDto> Handle(GetPartnerCallsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var size = Math.Clamp(request.PageSize, 1, 200);
        var calls = db.PartnerCalls.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.PartnerId)) calls = calls.Where(c => c.PartnerId == request.PartnerId);
        if (!string.IsNullOrWhiteSpace(request.Code))
        {
            var code = request.Code.Trim().ToUpper();
            calls = calls.Where(c => c.ParcelCode != null && c.ParcelCode.ToUpper().Contains(code));
        }
        if (request.Accepted is { } accepted) calls = calls.Where(c => c.Accepted == accepted);
        if (request.From is { } from) calls = calls.Where(c => c.At >= from);
        if (request.To is { } to) calls = calls.Where(c => c.At < to);
        var total = await calls.CountAsync(cancellationToken);
        var items = await calls.OrderByDescending(c => c.At).Skip((page - 1) * size).Take(size)
            .Select(c => new PartnerCallDto(c.Id, c.At, c.PartnerId, c.Partner == null ? null : c.Partner.Name, c.Route, c.Ip, c.ParcelCode, c.State, c.Normalized, c.LegacyStatusId,
                c.FromStatusId, c.ToStatusId, c.Accepted, c.Outcome, c.Reason, c.HttpStatus, c.Comment, c.DurationMs))
            .ToListAsync(cancellationToken);
        return new PartnerCallPageDto(items, total, page, size);
    }
}
