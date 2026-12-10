using AdminLogsServices.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;

namespace SaludPortal.Web.Services;

public class BrowserContextCache : IAdminLogsClientContextAccessor
{
    private static readonly TimeSpan CacheSlidingExpiration = TimeSpan.FromHours(2);
    private const string CacheKeyPrefix = "SaludPortal.BrowserContext:";

    private readonly IMemoryCache _memoryCache;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public BrowserContextCache(IMemoryCache memoryCache, IHttpContextAccessor httpContextAccessor)
    {
        _memoryCache = memoryCache;
        _httpContextAccessor = httpContextAccessor;
    }

    public void Update(ClientContextPayload payload)
    {
        if (string.IsNullOrWhiteSpace(payload.SessionId))
        {
            return;
        }

        var key = CacheKey(payload.SessionId);
        _memoryCache.Set(key, payload, new MemoryCacheEntryOptions
        {
            SlidingExpiration = CacheSlidingExpiration
        });
    }

    public ClientContextPayload? Current
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;
            if (context is null)
            {
                return null;
            }

            var sessionId = BrowserSession.GetOrNull(context);
            if (sessionId is null)
            {
                return null;
            }

            var livePatientId = GetLivePatientId(context);
            if (_memoryCache.TryGetValue(CacheKey(sessionId), out ClientContextPayload? cached) && cached is not null)
            {
                return cached with { PatientId = livePatientId };
            }

            return BuildMinimalContext(context, sessionId, livePatientId);
        }
    }

    AdminLogsClientContext? IAdminLogsClientContextAccessor.Current => MapToAdminLogs(Current);

    private static ClientContextPayload BuildMinimalContext(
        HttpContext context,
        string sessionId,
        string? patientId) =>
        new(
            GetClientIp(context),
            null,
            null,
            context.Request.Headers.UserAgent.ToString(),
            null,
            null,
            null,
            null,
            patientId,
            sessionId);

    private static string? GetLivePatientId(HttpContext context)
    {
        var patientId = context.User.GetPacienteId();
        return string.IsNullOrEmpty(patientId) ? null : patientId;
    }

    private static string? GetClientIp(HttpContext context)
    {
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].ToString();
        if (!string.IsNullOrWhiteSpace(forwardedFor))
        {
            var first = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(first))
            {
                return first;
            }
        }

        return context.Connection.RemoteIpAddress?.ToString();
    }

    private static string CacheKey(string sessionId) => CacheKeyPrefix + sessionId;

    private static AdminLogsClientContext? MapToAdminLogs(ClientContextPayload? payload) =>
        payload is null
            ? null
            : new AdminLogsClientContext(
                payload.ClientIp,
                payload.Latitude,
                payload.Longitude,
                payload.UserAgent,
                payload.Browser,
                payload.OsName,
                payload.OsVersion,
                payload.DeviceType,
                payload.PatientId,
                payload.SessionId);
}