using AdminLogsServices.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AdminLogsServices.DependencyInjection;

public static class AdminLogsApplicationBuilderExtensions
{
    /// <summary>
    /// Conecta <see cref="ApiLoggerProvider"/> al <see cref="ILoggerFactory"/> después del build del host.
    /// Evita deadlock en <c>WebApplication.Build()</c> (.NET 10) si el provider se registra como <see cref="ILoggerProvider"/> en DI.
    /// </summary>
    public static WebApplication UseAdminLogsApplicationLogging(this WebApplication app)
    {
        var provider = app.Services.GetService<ApiLoggerProvider>();
        if (provider is null)
            return app;

        if (app.Services.GetRequiredService<ILoggerFactory>() is LoggerFactory factory)
            factory.AddProvider(provider);

        return app;
    }
}