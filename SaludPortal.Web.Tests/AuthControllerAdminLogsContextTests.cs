using System.Security.Claims;
using AdminLogsServices.Logging;
using AndesServices.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SaludPortal.Application.UseCases.Auth;
using SaludPortal.Application.UseCases.Paciente;
using SaludPortal.Web.Controllers;
using SaludPortal.Web.Models.AccountViewModels;
using SaludPortal.Web.Services;
using SaludPortal.Web.Tests.Testing;

namespace SaludPortal.Web.Tests;

/// <summary>
/// Tras login, BrowserContextCache debe ver PacienteId en el claim vivo (ingesta AdminLogs).
/// </summary>
public class AuthControllerAdminLogsContextTests
{
    private const string PasswordSecreto = "clave-secreta-123";

    [Fact]
    public async Task Login_exitoso_deja_PacienteId_en_contexto_de_ingesta()
    {
        const string pacienteId = "586e6e8627d3107fde115b6e";
        const string sessionId = "52eb88f811b94f30973ae9e322746221";

        var fakeLogin = new FakeLoginService
        {
            LoginWithMessage = (_, _, _) => Task.FromResult<User?>(new User
            {
                token = "jwt-token",
                email = "ok@prueba.test",
                pacientes = [new Paciente { id = pacienteId }]
            })
        };
        var fakePaciente = new FakePacienteService
        {
            ObtenerPorId = (id, _) => Task.FromResult(new Paciente { id = id })
        };

        var authService = new TestAuthenticationService();
        var services = new ServiceCollection();
        services.AddSingleton<IAuthenticationService>(authService);
        var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        httpContext.Items[BrowserSession.ItemsKey] = sessionId;

        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var browserCache = new BrowserContextCache(new MemoryCache(new MemoryCacheOptions()), accessor);

        var authState = new CustomAuthenticationStateProvider(
            NullLogger<AndesServices.Services.LoginService>.Instance,
            accessor,
            configuration: null);

        var controller = new AuthController(
            authState,
            NullLogger<AuthController>.Instance,
            new LoginUseCase(fakeLogin),
            fakeLogin,
            new ObtenerPacienteUseCase(fakePaciente))
        {
            ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext { HttpContext = httpContext }
        };

        var result = await controller.Login(new LoginViewModel
        {
            Email = "ok@prueba.test",
            Password = PasswordSecreto
        });

        Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);

        IAdminLogsClientContextAccessor ingestionAccessor = browserCache;
        var ctx = ingestionAccessor.Current;
        Assert.NotNull(ctx);
        Assert.Equal(pacienteId, ctx.PatientId);
        Assert.Equal(sessionId, ctx.SessionId);
    }
}