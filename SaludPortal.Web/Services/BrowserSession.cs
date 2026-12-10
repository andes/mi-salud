using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace SaludPortal.Web.Services;

public static partial class BrowserSession
{
    public const string ItemsKey = "SaludPortal.BrowserSessionId";

    [GeneratedRegex("^[0-9a-f]{32}$")]
    private static partial Regex ValidSessionIdRegex();

    public static bool IsValid(string? value) =>
        !string.IsNullOrEmpty(value) && ValidSessionIdRegex().IsMatch(value);

    public static string? TryGet(HttpContext context)
    {
        if (context.Items.TryGetValue(ItemsKey, out var fromItems)
            && fromItems is string itemsValue
            && IsValid(itemsValue))
        {
            return itemsValue;
        }

        if (context.Request.Cookies.TryGetValue(SaludConstantes.SessionCookieName, out var cookie)
            && IsValid(cookie))
        {
            return cookie;
        }

        return null;
    }

    public static string? GetOrNull(HttpContext? context) =>
        context is null ? null : TryGet(context);

    public static string Generate() => Guid.NewGuid().ToString("N");

    public static IApplicationBuilder UseBrowserSession(this IApplicationBuilder app) =>
        app.UseMiddleware<BrowserSessionMiddleware>();
}

public sealed class BrowserSessionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (ShouldSkipSetCookie(context.Request.Path))
        {
            await next(context);
            return;
        }

        var existing = BrowserSession.TryGet(context);
        if (existing is not null)
        {
            await next(context);
            return;
        }

        var sessionId = BrowserSession.Generate();
        context.Items[BrowserSession.ItemsKey] = sessionId;
        context.Response.Cookies.Append(
            SaludConstantes.SessionCookieName,
            sessionId,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = "/",
                IsEssential = true
            });

        await next(context);
    }

    private static bool ShouldSkipSetCookie(PathString path)
    {
        var value = path.Value;
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        if (value.StartsWith("/_framework", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("/_content", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var fileName = value.AsSpan(value.LastIndexOf('/') + 1);
        var dot = fileName.IndexOf('.');
        return dot > 0 && dot < fileName.Length - 1;
    }
}