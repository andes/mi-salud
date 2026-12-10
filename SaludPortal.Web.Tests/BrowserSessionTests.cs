using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using SaludPortal.Web;
using SaludPortal.Web.Services;

namespace SaludPortal.Web.Tests;

public class BrowserSessionTests
{
    private static readonly string ValidId = "a1b2c3d4e5f6789012345678abcdef01";

    [Fact]
    public void TryGet_prefiere_Items_sobre_cookie()
    {
        var context = new DefaultHttpContext();
        var fromItems = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        context.Items[BrowserSession.ItemsKey] = fromItems;
        context.Request.Headers.Cookie = $"{SaludConstantes.SessionCookieName}={ValidId}";

        Assert.Equal(fromItems, BrowserSession.TryGet(context));
    }

    [Theory]
    [InlineData("a1b2c3d4e5f6789012345678abcdef01")]
    [InlineData("00000000000000000000000000000000")]
    public void TryGet_acepta_32_hex_minusculas(string value)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = $"{SaludConstantes.SessionCookieName}={value}";

        Assert.Equal(value, BrowserSession.TryGet(context));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("a1b2c3d4e5f6789012345678abcdef0")]
    [InlineData("a1b2c3d4e5f6789012345678abcdef012")]
    [InlineData("gggggggggggggggggggggggggggggggg")]
    [InlineData("abc<x>0123456789012345678901234")]
    [InlineData("A1B2C3D4E5F6789012345678ABCDEF01")]
    public void TryGet_rechaza_formato_invalido(string? value)
    {
        var context = new DefaultHttpContext();
        if (value is not null)
        {
            context.Request.Headers.Cookie = $"{SaludConstantes.SessionCookieName}={value}";
        }

        Assert.Null(BrowserSession.TryGet(context));
    }

    [Fact]
    public void GetOrNull_devuelve_null_sin_HttpContext()
    {
        Assert.Null(BrowserSession.GetOrNull(null));
    }

    [Fact]
    public async Task Middleware_emite_SetCookie_con_opciones_correctas()
    {
        var context = CreateContext("/login");
        await InvokeMiddlewareAsync(context);

        var setCookie = GetSetCookieHeader(context);
        Assert.NotNull(setCookie);
        Assert.Contains(SaludConstantes.SessionCookieName, setCookie, StringComparison.Ordinal);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("expires=", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("max-age=", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Middleware_no_emite_si_cookie_valida_ya_existe()
    {
        var context = CreateContext("/login");
        context.Request.Headers.Cookie = $"{SaludConstantes.SessionCookieName}={ValidId}";

        await InvokeMiddlewareAsync(context);

        Assert.Null(GetSetCookieHeader(context));
        Assert.Equal(ValidId, BrowserSession.TryGet(context));
    }

    [Theory]
    [InlineData("/_framework/blazor.web.js")]
    [InlineData("/_content/MudBlazor/MudBlazor.min.css")]
    [InlineData("/favicon.png")]
    public async Task Middleware_no_emite_en_rutas_excluidas(string path)
    {
        var context = CreateContext(path);
        await InvokeMiddlewareAsync(context);

        Assert.Null(GetSetCookieHeader(context));
    }

    [Fact]
    public async Task Middleware_regenera_si_valor_invalido()
    {
        var context = CreateContext("/login");
        context.Request.Headers.Cookie = $"{SaludConstantes.SessionCookieName}=abc<x>0123456789012345678901234";

        await InvokeMiddlewareAsync(context);

        var setCookie = GetSetCookieHeader(context);
        Assert.NotNull(setCookie);
        var newId = BrowserSession.TryGet(context);
        Assert.NotNull(newId);
        Assert.NotEqual("abc<x>0123456789012345678901234", newId);
        Assert.Matches("^[0-9a-f]{32}$", newId);
    }

    private static DefaultHttpContext CreateContext(string path)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().BuildServiceProvider()
        };
        context.Request.Path = path;
        return context;
    }

    private static async Task InvokeMiddlewareAsync(HttpContext context)
    {
        var middleware = new BrowserSessionMiddleware(_ => Task.CompletedTask);
        await middleware.InvokeAsync(context);
    }

    private static string? GetSetCookieHeader(HttpContext context)
    {
        if (!context.Response.Headers.TryGetValue("Set-Cookie", out var values))
        {
            return null;
        }

        return values.ToString();
    }
}