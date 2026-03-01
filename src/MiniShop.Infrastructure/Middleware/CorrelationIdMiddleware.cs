using Microsoft.AspNetCore.Http;
using System.Text.RegularExpressions;

namespace MiniShop.Infrastructure.Middleware;

/// <summary>
/// Reads or generates a correlation ID for each request and echoes it on the response.
/// Client-supplied IDs are validated against a safe pattern to prevent header injection.
/// The ID is available to downstream middleware via context.Items["CorrelationId"].
/// </summary>
public class CorrelationIdMiddleware(RequestDelegate next)
{
    private const string Header = "X-Correlation-Id";

    // Allows GUIDs, hex strings, and hyphen-separated IDs — rejects newlines/control chars
    private static readonly Regex SafeIdRegex =
        new(@"^[a-zA-Z0-9\-]{1,64}$", RegexOptions.Compiled);

    public async Task InvokeAsync(HttpContext context)
    {
        var incoming = context.Request.Headers[Header].FirstOrDefault();
        var correlationId = (incoming != null && SafeIdRegex.IsMatch(incoming))
            ? incoming
            : Guid.NewGuid().ToString("N");

        context.Items["CorrelationId"] = correlationId;
        context.Response.Headers[Header] = correlationId;

        await next(context);
    }
}
