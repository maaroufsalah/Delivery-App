using Delivery.Application.Common.Interfaces;
using Delivery.Domain.Enums;

namespace Delivery.Application.Partners;

/// <summary>
/// L'auteur d'un état reçu d'un partenaire : son compte technique, agissant pour le livreur qui tient le colis
/// (l'issue passe alors par le circuit de ce livreur, encaissement et commission compris, comme un livreur).
/// </summary>
internal sealed class PartnerCaller(ICurrentUser request, string userId, string? courierId) : ICurrentUser
{
    public bool IsAuthenticated => true;
    public string UserId => userId;
    public string? CompanyId => request.CompanyId;
    public string Email => string.Empty;
    public IReadOnlyList<RoleName> Roles { get; } = courierId is null ? [] : [RoleName.COURIER];
    public string? AgencyId => null;
    public string? ClientId => null;
    public string? CourierId => courierId;
    public bool MustChangePassword => false;
    public bool Impersonated => false;
    public long? IssuedAt => null;
    public string? IpAddress => request.IpAddress;
    public string? UserAgent => request.UserAgent;
    public bool IsMobileClient => false;
    public string RequestId => request.RequestId;
    public string? PreferredLocale => null;
}
