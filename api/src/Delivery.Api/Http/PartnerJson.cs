using System.Text.Encodings.Web;
using System.Text.Json;
using Delivery.Application.Partners;
using Microsoft.AspNetCore.Mvc;

namespace Delivery.Api.Http;

/// <summary>
/// Entrée et sortie de l'API partenaires au format Laravel : `$request->all()` (requête puis corps, formulaire ou
/// JSON) et `response()->json()` (clés telles quelles, `\uXXXX` hors ASCII et `\/` comme `json_encode`).
/// </summary>
public static class PartnerJson
{
    private static readonly JsonSerializerOptions Output = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static PartnerRequest RequestOf(HttpContext http, string? slug) =>
        new(http.Request.Headers.Authorization.ToString(), slug, $"{http.Request.Method} {http.Request.Path}", http.Connection.RemoteIpAddress?.ToString());

    public static async Task<IReadOnlyDictionary<string, JsonElement>> FieldsAsync(HttpRequest request)
    {
        var fields = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var (key, value) in request.Query) fields[key] = JsonSerializer.SerializeToElement(value.ToString());
        if (request.HasFormContentType)
        {
            var form = await request.ReadFormAsync(request.HttpContext.RequestAborted);
            foreach (var (key, value) in form) fields[key] = JsonSerializer.SerializeToElement(value.ToString());
            return fields;
        }
        if (request.ContentLength is 0) return fields;
        try
        {
            using var document = await JsonDocument.ParseAsync(request.Body, cancellationToken: request.HttpContext.RequestAborted);
            if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in document.RootElement.EnumerateObject()) fields[property.Name] = property.Value.Clone();
            }
        }
        catch (JsonException)
        {
            // Corps illisible : Laravel n'y lit rien, la validation répond.
        }
        return fields;
    }

    public static IActionResult Write(PartnerReply reply)
    {
        return new ContentResult { StatusCode = reply.Status, Content = Php(JsonSerializer.Serialize(reply.Body, Output)), ContentType = "application/json" };
    }

    /// <summary>`json_encode` sans option : `\/`, et tout caractère hors ASCII en `\uxxxx` (hexadécimal minuscule).</summary>
    internal static string Php(string json)
    {
        var builder = new System.Text.StringBuilder(json.Length + 16);
        foreach (var c in json)
        {
            if (c == '/') builder.Append("\\/");
            else if (c > 0x7F) builder.Append("\\u").Append(((int)c).ToString("x4", System.Globalization.CultureInfo.InvariantCulture));
            else builder.Append(c);
        }
        return builder.ToString();
    }
}
