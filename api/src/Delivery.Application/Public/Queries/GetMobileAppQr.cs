using Delivery.Application.Appearance;
using Delivery.Application.Common.Interfaces;
using Delivery.Application.Common.Models;
using Delivery.Domain.Common;
using MediatR;

namespace Delivery.Application.Public.Queries;

/// <summary>`GET /public/mobile-app/qr` : le QR code du lien de téléchargement de l'application (Paramètres > Apparence).</summary>
public sealed record GetMobileAppQrQuery : IRequest<FileContent>;

internal sealed class GetMobileAppQrHandler(IAppDbContext db, IPdfService pdf) : IRequestHandler<GetMobileAppQrQuery, FileContent>
{
    public async Task<FileContent> Handle(GetMobileAppQrQuery request, CancellationToken cancellationToken)
    {
        var url = await AppearanceCatalog.MobileAppUrlAsync(db, cancellationToken)
            ?? throw BusinessException.NotFound("Aucun lien d'application mobile.");
        return new FileContent(pdf.QrPng(url), "image/png", "application-mobile.png", Inline: true, CacheControl: "no-store");
    }
}
