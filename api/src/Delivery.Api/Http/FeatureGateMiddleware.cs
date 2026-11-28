using Delivery.Application.Common.Interfaces;
using Delivery.Application.Features;
using Delivery.Domain.Common;

namespace Delivery.Api.Http;

/// <summary>
/// Une fonctionnalité cachée ferme ses écritures : `Cannot POST /api/x` en 404, comme une route inconnue.
/// Les lectures (GET, HEAD) restent ouvertes : calculs, exports et tableaux de bord en dépendent.
/// </summary>
public sealed class FeatureGateMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IAppDbContext db)
    {
        var method = context.Request.Method;
        var path = context.Request.Path.Value ?? string.Empty;
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || !path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }
        var disabled = await FeatureState.DisabledAsync(db, context.RequestAborted);
        if (FeatureCatalog.BlockingFeature(disabled, path["/api/".Length..]) is null)
        {
            await next(context);
            return;
        }
        throw BusinessException.NotFound($"Cannot {method} {context.Request.Path}{context.Request.QueryString}");
    }
}
