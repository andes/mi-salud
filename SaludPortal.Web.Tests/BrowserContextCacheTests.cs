using System.Net;
using System.Security.Claims;
using AdminLogsServices.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using SaludPortal.Web.Services;

namespace SaludPortal.Web.Tests;

public class BrowserContextCacheTests
{
    private static readonly string SessionA = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private static readonly string SessionB = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

    [Fact]
    public void Update_dos_sessiones_no_se_mezclan()
    {
        var memory = new MemoryCache(new MemoryCacheOptions());
        var accessor = new HttpContextAccessor();
        var cache = new BrowserContextCache(memory, accessor);

        cache.Update(Payload(SessionA, clientIp: "10.0.0.1", browser: "ChromeA"));
        cache.Update(Payload(SessionB, clientIp: "10.0.0.2", browser: "FirefoxB"));

        accessor.HttpContext = ContextWithSession(SessionA);
        var currentA = cache.Current;
        Assert.NotNull(currentA);
        Assert.Equal("10.0.0.1", currentA.ClientIp);
        Assert.Equal("ChromeA", currentA.Browser);

        accessor.HttpContext = ContextWithSession(SessionB);
        var currentB = cache.Current;
        Assert.NotNull(currentB);
        Assert.Equal("10.0.0.2", currentB.ClientIp);
        Assert.Equal("FirefoxB", currentB.Browser);
    }

    [Fact]
    public void Current_sin_HttpContext_devuelve_null()
    {
        var cache = new BrowserContextCache(
            new MemoryCache(new MemoryCacheOptions()),
            new HttpContextAccessor());

        Assert.Null(cache.Current);
        Assert.Null(((IAdminLogsClientContextAccessor)cache).Current);
    }

    [Fact]
    public void Current_con_cache_de_PatientId_A_y_usuario_anonimo_devuelve_PatientId_null()
    {
        var accessor = new HttpContextAccessor();
        var cache = new BrowserContextCache(new MemoryCache(new MemoryCacheOptions()), accessor);

        cache.Update(Payload(SessionA, patientId: "paciente-A"));
        accessor.HttpContext = ContextWithSession(SessionA, user: new ClaimsPrincipal(new ClaimsIdentity()));

        Assert.Null(cache.Current?.PatientId);
        Assert.Null(((IAdminLogsClientContextAccessor)cache).Current?.PatientId);
    }

    [Fact]
    public void Current_con_cache_toma_PatientId_del_claim_vivo()
    {
        var accessor = new HttpContextAccessor();
        var cache = new BrowserContextCache(new MemoryCache(new MemoryCacheOptions()), accessor);

        cache.Update(Payload(SessionA, patientId: "paciente-A"));
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("PacienteId", "paciente-B")],
            authenticationType: "test"));
        accessor.HttpContext = ContextWithSession(SessionA, user: user);

        Assert.Equal("paciente-B", cache.Current?.PatientId);
    }

    [Fact]
    public void Current_sin_entrada_en_cache_devuelve_contexto_minimo()
    {
        var accessor = new HttpContextAccessor();
        var cache = new BrowserContextCache(new MemoryCache(new MemoryCacheOptions()), accessor);

        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("PacienteId", "paciente-min")],
            authenticationType: "test"));
        var context = ContextWithSession(SessionA, user: user);
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.50");
        context.Request.Headers.UserAgent = "TestBrowser/1.0";
        accessor.HttpContext = context;

        var current = cache.Current;
        Assert.NotNull(current);
        Assert.Equal(SessionA, current.SessionId);
        Assert.Equal("203.0.113.50", current.ClientIp);
        Assert.Equal("TestBrowser/1.0", current.UserAgent);
        Assert.Equal("paciente-min", current.PatientId);
        Assert.Null(current.Latitude);
        Assert.Null(current.Browser);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Update_con_SessionId_invalido_no_lanza_y_no_guarda(string? sessionId)
    {
        var memory = new MemoryCache(new MemoryCacheOptions());
        var accessor = new HttpContextAccessor { HttpContext = ContextWithSession(SessionA) };
        var cache = new BrowserContextCache(memory, accessor);

        var exception = Record.Exception(() =>
            cache.Update(Payload(sessionId ?? "", clientIp: "1.2.3.4")));

        Assert.Null(exception);
        Assert.Null(cache.Current?.ClientIp);
    }

    [Fact]
    public void Current_sin_SessionId_en_request_devuelve_null()
    {
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        var cache = new BrowserContextCache(new MemoryCache(new MemoryCacheOptions()), accessor);

        Assert.Null(cache.Current);
    }

    private static ClientContextPayload Payload(
        string sessionId,
        string? clientIp = null,
        string? browser = null,
        string? patientId = null) =>
        new(
            clientIp,
            1.0,
            2.0,
            "ua",
            browser,
            "os",
            "1",
            "desktop",
            patientId,
            sessionId);

    private static DefaultHttpContext ContextWithSession(string sessionId, ClaimsPrincipal? user = null)
    {
        var context = new DefaultHttpContext();
        context.Items[BrowserSession.ItemsKey] = sessionId;
        if (user is not null)
        {
            context.User = user;
        }

        return context;
    }
}