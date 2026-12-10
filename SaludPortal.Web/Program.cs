using AndesServices.Entities;
using AndesServices.Interfaces;
using Blazored.Modal;
using BlazorSpinner;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using SaludPortal.Web;
using SaludPortal.Web.Components;
using SaludPortal.Web.Services;
using AndesServices.Services;
using AndesServices.DependencyInjection;
using SaludPortal.Application.UseCases.Paciente;
using SaludPortal.Application.UseCases.Turnos;
using SaludPortal.Application.UseCases.Farmacias;
using SaludPortal.Web.Models;
using SaludPortal.Application.UseCases.Auth;
using SaludPortal.Application.UseCases.Recetas;
using SaludPortal.Application.UseCases.Vacunaciones;
using SaludPortal.Application.UseCases.HistoriaSalud;
using SaludPortal.Application.UseCases.CentrosDeSalud;
using SaludPortal.Application.UseCases.Laboratorios;
using SaludPortal.Application.UseCases.GrupoFamiliar;
using SaludPortal.Application.UseCases.Account;
using SaludPortal.Application.UseCases.Consentimiento;
using SaludPortal.Application;
using RecetarServices.DependencyInjection;
using LachybsServices.DependencyInjection;
using XroadssAndesServices.DependencyInjection;
using AdminLogsServices.DependencyInjection;
using AdminLogsServices.Logging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();

builder.Services.Configure<CookiePolicyOptions>(options =>
{
    options.MinimumSameSitePolicy = SameSiteMode.Lax;
    options.CheckConsentNeeded = context => false;
    options.Secure = CookieSecurePolicy.Always;
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = SaludConstantes.CookieName;
        o.LoginPath = "/login";
        o.AccessDeniedPath = "/login";
        o.SlidingExpiration = true;
        o.ExpireTimeSpan = TimeSpan.FromHours(1);
    });

builder.Services.AddBlazoredModal();
builder.Services.AddScoped<SpinnerService>();
builder.Services.AddScoped<AppToastService>();
builder.Services.AddScoped<UserContext>();
builder.Services.AddScoped<ClientContextService>();
builder.Services.AddSingleton<BrowserContextCache>();
builder.Services.AddSingleton<IAdminLogsClientContextAccessor>(sp => sp.GetRequiredService<BrowserContextCache>());
builder.Services.AddScoped<TelemetryService>();
builder.Services.AddScoped<VMFarmaciasTurno>();
builder.Services.AddSingleton<MessageService>();
builder.Services.AddSingleton<ConsentimientoContenidoRenderer>();
builder.Services.AddAuthorization();
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();
builder.Services.AddScoped<CustomAuthenticationStateProvider>();

builder.Services.AddAndesServices(builder.Configuration);
builder.Services.AddRecetarServices(builder.Configuration);
builder.Services.AddLachybsServices(builder.Configuration);
builder.Services.AddXroadssAndesServices(builder.Configuration);
builder.Services.AddAdminLogsServices(builder.Configuration);

// Casos de uso
builder.Services.AddScoped<ObtenerTurnosUseCase>();
builder.Services.AddScoped<ObtenerHistorialTurnosUseCase>();
builder.Services.AddScoped<RegistrarTurnoUseCase>();
builder.Services.AddScoped<SolicitarTeleconsultaUseCase>();
builder.Services.AddScoped<CancelarTurnoUseCase>();
builder.Services.AddScoped<ObtenerTurnosDisponiblesUseCase>();
builder.Services.AddScoped<ObtenerPacienteUseCase>();
builder.Services.AddScoped<ObtenerFarmaciasTurnoUseCase>();
builder.Services.AddScoped<ObtenerLocalidadesDeFarmaciasUseCase>();
builder.Services.AddScoped<LoginUseCase>();
builder.Services.AddScoped<ValidarConexionXroadssUseCase>();
builder.Services.AddScoped<ObtenerRecetasUseCase>();
builder.Services.AddScoped<ObtenerVacunacionesUseCase>();
builder.Services.AddScoped<ObtenerCategoriasHistoriaSaludUseCase>();
builder.Services.AddScoped<ObtenerPrestacionesHistoriaSaludUseCase>();
builder.Services.AddScoped<ObtenerDetallePrestacionUseCase>();
builder.Services.AddScoped<ObtenerUrlImagenPrestacionUseCase>();
builder.Services.AddScoped<DescargarPdfPrestacionUseCase>();
builder.Services.AddScoped<ObtenerDireccionPacienteUseCase>();
builder.Services.AddScoped<ObtenerCentrosSaludUseCase>();
builder.Services.AddScoped<ObtenerTodosLosLaboratoriosUseCase>();
builder.Services.AddScoped<DescargarInformeLaboratorioUseCase>();
builder.Services.AddScoped<ObtenerGrupoFamiliarUseCase>();
builder.Services.AddScoped<ObtenerFamiliaresElegiblesUseCase>();
builder.Services.AddScoped<PerfilActivoService>();
builder.Services.AddScoped<RegistrarCuentaUseCase>();
builder.Services.AddScoped<ValidarCodigoActivacionUseCase>();
builder.Services.AddScoped<SolicitarRecuperacionContraseniaUseCase>();
builder.Services.AddScoped<ReestablecerContraseniaUseCase>();
builder.Services.AddScoped<EvaluarConsentimientoProgramaUseCase>();
builder.Services.AddScoped<GuardarRespuestaConsentimientoUseCase>();
builder.Services.AddScoped<ObtenerConsentimientosUseCase>();
builder.Services.AddScoped<ObtenerVersionProgramaUseCase>();

builder.Services.AddControllers();
builder.Services.AddRazorPages();
builder.Configuration.AddJsonFile("saludConfig.json", optional: false, reloadOnChange: true);

builder.Services
    .AddOptions<SaludConfiguracion>()
    .BindConfiguration("SaludConfiguracion")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton
    (sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<SaludConfiguracion>>().Value);

builder.Services
    .AddOptions<TurnosConfiguracion>()
    .BindConfiguration(TurnosConfiguracion.SectionName);

builder.Services.AddSingleton
    (sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<TurnosConfiguracion>>().Value);

var app = builder.Build();
app.UseAdminLogsApplicationLogging();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles("/Files");
app.UseBrowserSession();
app.UseCookiePolicy();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorPages();

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.MapPost("/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
});

app.Run();