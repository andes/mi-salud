using Microsoft.Extensions.Logging;
using AndesServices.DTOs.Login;
using AndesServices.Entities;
using AndesServices.Interfaces;
using AndesServices.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SaludPortal.Application.UseCases.Auth;
using SaludPortal.Application.UseCases.Paciente;
using SaludPortal.Web.Controllers;
using SaludPortal.Web.Models.AccountViewModels;
using SaludPortal.Web.Services;
using SaludPortal.Web.Tests.Testing;

namespace SaludPortal.Web.Tests;

public class AuthControllerLoggingTests
{
  private const string PasswordSecreto = "clave-secreta-123";
  private const string CodigoActivacion = "codigo-activacion-999";

    [Fact]
    public async Task Login_datos_invalidos_emite_warning_sin_contraseña()
    {
        var logger = new InMemoryLogger<AuthController>();
        var controller = CreateController(logger, new FakeLoginService(), new FakePacienteService());
        controller.ModelState.AddModelError("Email", "requerido");

        var result = await controller.Login(new LoginViewModel
        {
            Email = "usuario@prueba.test",
            Password = PasswordSecreto
        });

        Assert.IsType<BadRequestObjectResult>(result);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("Login rechazado.", entry.Message);
        Assert.Contains("Email=usuario@prueba.test", entry.Message);
        Assert.Contains($"Motivo={AuthAttemptLog.MotivoDatosInvalidos}", entry.Message);
        Assert.DoesNotContain(PasswordSecreto, entry.Message);
    }

    [Fact]
    public async Task Login_rechazo_andes_emite_warning_con_detalle_sanitizado()
    {
        var mensajeAndes = "Credenciales inválidas\r\n";
        var fakeLogin = new FakeLoginService
        {
            LoginWithMessage = (_, _, mensaje) =>
            {
                mensaje.Value = mensajeAndes;
                return Task.FromResult<User?>(null);
            }
        };

        var logger = new InMemoryLogger<AuthController>();
        var controller = CreateController(logger, fakeLogin, new FakePacienteService());

        var result = await controller.Login(new LoginViewModel
        {
            Email = "fallo@prueba.test",
            Password = PasswordSecreto
        });

        Assert.IsType<UnauthorizedObjectResult>(result);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("Motivo=rechazo_andes", entry.Message);
        Assert.Contains("Detalle=Credenciales inválidas", entry.Message);
        Assert.DoesNotContain(PasswordSecreto, entry.Message);
    }

    [Fact]
    public async Task Login_exitoso_emite_information_con_paciente_id()
    {
        const string pacienteId = "paciente-abc";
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

        var logger = new InMemoryLogger<AuthController>();
        var authService = new TestAuthenticationService();
        var controller = CreateController(logger, fakeLogin, fakePaciente, authService);

        var result = await controller.Login(new LoginViewModel
        {
            Email = "ok@prueba.test",
            Password = PasswordSecreto
        });

        Assert.IsType<OkObjectResult>(result);
        Assert.Equal(1, authService.SignInCount);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Contains("Login exitoso.", entry.Message);
        Assert.Contains($"PacienteId={pacienteId}", entry.Message);
        Assert.DoesNotContain("ok@prueba.test", entry.Message);
        Assert.DoesNotContain(PasswordSecreto, entry.Message);
    }

    [Fact]
    public async Task Login_excepcion_emite_error_sin_contraseña()
    {
        var fakeLogin = new FakeLoginService
        {
            LoginWithMessage = (_, _, _) => throw new InvalidOperationException("fallo andes")
        };

        var logger = new InMemoryLogger<AuthController>();
        var controller = CreateController(logger, fakeLogin, new FakePacienteService());

        var result = await controller.Login(new LoginViewModel
        {
            Email = "error@prueba.test",
            Password = PasswordSecreto
        });

        var status = Assert.IsType<ObjectResult>(result);
        Assert.Equal(500, status.StatusCode);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains("Error en login.", entry.Message);
        Assert.Contains("Email=error@prueba.test", entry.Message);
        Assert.DoesNotContain(PasswordSecreto, entry.Message);
    }

    [Fact]
    public async Task CrearContrasenia_datos_invalidos_emite_warning_sin_codigo_ni_contraseña()
    {
        var logger = new InMemoryLogger<AuthController>();
        var controller = CreateController(logger, new FakeLoginService(), new FakePacienteService());
        controller.ModelState.AddModelError("Email", "requerido");

        var result = await controller.CrearContrasenia(new CrearContraseniaRequestDto
        {
            Email = "nuevo@prueba.test",
            CodigoActivacion = CodigoActivacion,
            NuevaContrasenia = PasswordSecreto
        });

        Assert.IsType<BadRequestObjectResult>(result);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("Crear contraseña rechazado.", entry.Message);
        Assert.Contains($"Motivo={AuthAttemptLog.MotivoDatosInvalidos}", entry.Message);
        Assert.DoesNotContain(CodigoActivacion, entry.Message);
        Assert.DoesNotContain(PasswordSecreto, entry.Message);
    }

    [Fact]
    public async Task CrearContrasenia_rechazo_andes_emite_warning_con_detalle()
    {
        var fakeLogin = new FakeLoginService
        {
            CrearContraseniaHandler = _ => Task.FromResult<(CrearContraseniaResponseDto?, string?)>((null, "Error Andes\u0001"))
        };

        var logger = new InMemoryLogger<AuthController>();
        var controller = CreateController(logger, fakeLogin, new FakePacienteService());

        var result = await controller.CrearContrasenia(new CrearContraseniaRequestDto
        {
            Email = "nuevo@prueba.test",
            CodigoActivacion = CodigoActivacion,
            NuevaContrasenia = PasswordSecreto
        });

        Assert.IsType<BadRequestObjectResult>(result);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("Motivo=rechazo_andes", entry.Message);
        Assert.Contains("Detalle=Error Andes", entry.Message);
        Assert.DoesNotContain(CodigoActivacion, entry.Message);
        Assert.DoesNotContain(PasswordSecreto, entry.Message);
    }

    [Fact]
    public async Task CrearContrasenia_codigo_invalido_emite_warning_sin_codigo()
    {
        var fakeLogin = new FakeLoginService
        {
            CrearContraseniaHandler = _ => Task.FromResult<(CrearContraseniaResponseDto?, string?)>((new CrearContraseniaResponseDto
            {
                Token = "jwt",
                User = new User { activacionApp = false }
            }, null))
        };

        var logger = new InMemoryLogger<AuthController>();
        var controller = CreateController(logger, fakeLogin, new FakePacienteService());

        var result = await controller.CrearContrasenia(new CrearContraseniaRequestDto
        {
            Email = "nuevo@prueba.test",
            CodigoActivacion = CodigoActivacion,
            NuevaContrasenia = PasswordSecreto
        });

        Assert.IsType<BadRequestObjectResult>(result);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains($"Motivo={AuthAttemptLog.MotivoCodigoInvalido}", entry.Message);
        Assert.DoesNotContain(CodigoActivacion, entry.Message);
        Assert.DoesNotContain(PasswordSecreto, entry.Message);
    }

    [Fact]
    public async Task CrearContrasenia_exitoso_emite_information_con_paciente_id()
    {
        const string pacienteId = "paciente-nuevo";
        var fakeLogin = new FakeLoginService
        {
            CrearContraseniaHandler = _ => Task.FromResult<(CrearContraseniaResponseDto?, string?)>((new CrearContraseniaResponseDto
            {
                Token = "jwt",
                User = new User
                {
                    activacionApp = true,
                    email = "nuevo@prueba.test",
                    pacientes = [new Paciente { id = pacienteId }]
                }
            }, null))
        };

        var logger = new InMemoryLogger<AuthController>();
        var authService = new TestAuthenticationService();
        var controller = CreateController(logger, fakeLogin, new FakePacienteService(), authService);

        var result = await controller.CrearContrasenia(new CrearContraseniaRequestDto
        {
            Email = "nuevo@prueba.test",
            CodigoActivacion = CodigoActivacion,
            NuevaContrasenia = PasswordSecreto
        });

        Assert.IsType<OkObjectResult>(result);
        Assert.Equal(1, authService.SignInCount);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Contains("Login exitoso (crear contraseña).", entry.Message);
        Assert.Contains($"PacienteId={pacienteId}", entry.Message);
        Assert.DoesNotContain(CodigoActivacion, entry.Message);
        Assert.DoesNotContain(PasswordSecreto, entry.Message);
    }

    [Fact]
    public async Task CrearContrasenia_excepcion_emite_error_sin_datos_sensibles()
    {
        var fakeLogin = new FakeLoginService
        {
            CrearContraseniaHandler = _ => throw new InvalidOperationException("fallo")
        };

        var logger = new InMemoryLogger<AuthController>();
        var controller = CreateController(logger, fakeLogin, new FakePacienteService());

        var result = await controller.CrearContrasenia(new CrearContraseniaRequestDto
        {
            Email = "error-crear@prueba.test",
            CodigoActivacion = CodigoActivacion,
            NuevaContrasenia = PasswordSecreto
        });

        Assert.IsType<ObjectResult>(result);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains("Error al crear contraseña.", entry.Message);
        Assert.Contains("Email=error-crear@prueba.test", entry.Message);
        Assert.DoesNotContain(CodigoActivacion, entry.Message);
        Assert.DoesNotContain(PasswordSecreto, entry.Message);
    }

    private static AuthController CreateController(
        InMemoryLogger<AuthController> logger,
        FakeLoginService fakeLogin,
        FakePacienteService fakePaciente,
        TestAuthenticationService? authService = null)
    {
        authService ??= new TestAuthenticationService();
        var services = new ServiceCollection();
        services.AddSingleton<IAuthenticationService>(authService);
        var context = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };

        var authState = new CustomAuthenticationStateProvider(
            NullLogger<LoginService>.Instance,
            new HttpContextAccessor { HttpContext = context },
            configuration: null);

        var controller = new AuthController(
            authState,
            logger,
            new LoginUseCase(fakeLogin),
            fakeLogin,
            new ObtenerPacienteUseCase(fakePaciente))
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };

        return controller;
    }
}