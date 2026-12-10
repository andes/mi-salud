using AndesServices.DTOs.Login;
using SaludPortal.Application.UseCases.Account;
using SaludPortal.Web.Tests.Testing;
using XroadssAndesServices.DTOs.Renaper;

namespace SaludPortal.Web.Tests;

public class RegistrarCuentaUseCaseTests
{
    private const string DocumentoPrueba = "90000001";
    private const char SexoPrueba = 'M';
    private const string EmailPrueba = "registro@prueba.test";
    private const string TelefonoPrueba = "2994000000";
    private const string ApellidosPrueba = "Prueba";
    private const string NombresPrueba = "Usuario";
    private const string EjemplarPrueba = "A";
    private const string NroTramitePrueba = "12345678901";

    private static readonly DateTime FechaNacimientoPrueba = new(1990, 5, 15);

    private static VerificarUsuarioXroadssResponseDto RenaperOk() => new()
    {
        Resultado = "ok",
        Data = new XroadssDataDto
        {
            Apellido = ApellidosPrueba,
            Nombres = NombresPrueba,
            Ejemplar = EjemplarPrueba,
            IdTramitePrincipal = NroTramitePrueba,
            FechaNacimiento = "15/05/1990"
        }
    };

    [Fact]
    public async Task EjecutarAsync_renaper_lanza_excepcion_devuelve_renaper_no_disponible()
    {
        var renaper = new FakeRenaperService { VerificarUsuarioException = new InvalidOperationException("fallo red") };
        var useCase = new RegistrarCuentaUseCase(new FakeLoginService(), renaper);

        var result = await useCase.EjecutarAsync(
            DocumentoPrueba, SexoPrueba, EmailPrueba, TelefonoPrueba,
            ApellidosPrueba, NombresPrueba, EjemplarPrueba, NroTramitePrueba, FechaNacimientoPrueba);

        Assert.False(result.success);
        Assert.Equal(RegistroRechazoMotivo.RenaperNoDisponible, result.motivo);
    }

    [Fact]
    public async Task EjecutarAsync_renaper_resultado_error_devuelve_renaper_error()
    {
        var renaper = new FakeRenaperService
        {
            VerificarUsuarioHandler = (_, _) => Task.FromResult<VerificarUsuarioXroadssResponseDto?>(new()
            {
                Resultado = "error",
                Mensaje = "detalle interno renaper"
            })
        };
        var useCase = new RegistrarCuentaUseCase(new FakeLoginService(), renaper);

        var result = await useCase.EjecutarAsync(
            DocumentoPrueba, SexoPrueba, EmailPrueba, TelefonoPrueba,
            ApellidosPrueba, NombresPrueba, EjemplarPrueba, NroTramitePrueba, FechaNacimientoPrueba);

        Assert.False(result.success);
        Assert.Equal(RegistroRechazoMotivo.RenaperError, result.motivo);
    }

    [Fact]
    public async Task EjecutarAsync_renaper_sin_data_devuelve_renaper_sin_datos()
    {
        var renaper = new FakeRenaperService
        {
            VerificarUsuarioHandler = (_, _) => Task.FromResult<VerificarUsuarioXroadssResponseDto?>(new()
            {
                Resultado = "ok",
                Data = null
            })
        };
        var useCase = new RegistrarCuentaUseCase(new FakeLoginService(), renaper);

        var result = await useCase.EjecutarAsync(
            DocumentoPrueba, SexoPrueba, EmailPrueba, TelefonoPrueba,
            ApellidosPrueba, NombresPrueba, EjemplarPrueba, NroTramitePrueba, FechaNacimientoPrueba);

        Assert.False(result.success);
        Assert.Equal(RegistroRechazoMotivo.RenaperSinDatos, result.motivo);
    }

    [Fact]
    public async Task EjecutarAsync_datos_no_coinciden_devuelve_datos_no_coinciden()
    {
        var renaper = new FakeRenaperService
        {
            VerificarUsuarioHandler = (_, _) => Task.FromResult<VerificarUsuarioXroadssResponseDto?>(RenaperOk())
        };
        var useCase = new RegistrarCuentaUseCase(new FakeLoginService(), renaper);

        var result = await useCase.EjecutarAsync(
            DocumentoPrueba, SexoPrueba, EmailPrueba, TelefonoPrueba,
            "OtroApellido", NombresPrueba, EjemplarPrueba, NroTramitePrueba, FechaNacimientoPrueba);

        Assert.False(result.success);
        Assert.Equal(RegistroRechazoMotivo.DatosNoCoinciden, result.motivo);
    }

    [Fact]
    public async Task EjecutarAsync_andes_cuenta_activa_por_error_devuelve_cuenta_activa()
    {
        var renaper = new FakeRenaperService
        {
            VerificarUsuarioHandler = (_, _) => Task.FromResult<VerificarUsuarioXroadssResponseDto?>(RenaperOk())
        };
        var login = new FakeLoginService
        {
            RegistroHandler = _ => Task.FromResult<(RegistroResponseDto?, string?)>(
                (null, "Ya existe una cuenta activa con ese e-mail"))
        };
        var useCase = new RegistrarCuentaUseCase(login, renaper);

        var result = await useCase.EjecutarAsync(
            DocumentoPrueba, SexoPrueba, EmailPrueba, TelefonoPrueba,
            ApellidosPrueba, NombresPrueba, EjemplarPrueba, NroTramitePrueba, FechaNacimientoPrueba);

        Assert.False(result.success);
        Assert.True(result.alreadyActive);
        Assert.Equal(RegistroRechazoMotivo.CuentaActiva, result.motivo);
    }

    [Fact]
    public async Task EjecutarAsync_andes_cuenta_activa_por_activacion_app_devuelve_cuenta_activa()
    {
        var renaper = new FakeRenaperService
        {
            VerificarUsuarioHandler = (_, _) => Task.FromResult<VerificarUsuarioXroadssResponseDto?>(RenaperOk())
        };
        var login = new FakeLoginService
        {
            RegistroHandler = _ => Task.FromResult<(RegistroResponseDto?, string?)>(
                (new RegistroResponseDto { ActivacionApp = true }, null))
        };
        var useCase = new RegistrarCuentaUseCase(login, renaper);

        var result = await useCase.EjecutarAsync(
            DocumentoPrueba, SexoPrueba, EmailPrueba, TelefonoPrueba,
            ApellidosPrueba, NombresPrueba, EjemplarPrueba, NroTramitePrueba, FechaNacimientoPrueba);

        Assert.False(result.success);
        Assert.True(result.alreadyActive);
        Assert.Equal(RegistroRechazoMotivo.CuentaActiva, result.motivo);
    }

    [Fact]
    public async Task EjecutarAsync_andes_rechaza_devuelve_rechazo_andes()
    {
        var renaper = new FakeRenaperService
        {
            VerificarUsuarioHandler = (_, _) => Task.FromResult<VerificarUsuarioXroadssResponseDto?>(RenaperOk())
        };
        var login = new FakeLoginService
        {
            RegistroHandler = _ => Task.FromResult<(RegistroResponseDto?, string?)>(
                (null, "mensaje crudo de andes"))
        };
        var useCase = new RegistrarCuentaUseCase(login, renaper);

        var result = await useCase.EjecutarAsync(
            DocumentoPrueba, SexoPrueba, EmailPrueba, TelefonoPrueba,
            ApellidosPrueba, NombresPrueba, EjemplarPrueba, NroTramitePrueba, FechaNacimientoPrueba);

        Assert.False(result.success);
        Assert.Equal(RegistroRechazoMotivo.RechazoAndes, result.motivo);
    }

    [Fact]
    public async Task EjecutarAsync_respuesta_inesperada_devuelve_desconocido()
    {
        var renaper = new FakeRenaperService
        {
            VerificarUsuarioHandler = (_, _) => Task.FromResult<VerificarUsuarioXroadssResponseDto?>(RenaperOk())
        };
        var login = new FakeLoginService
        {
            RegistroHandler = _ => Task.FromResult<(RegistroResponseDto?, string?)>((null, null))
        };
        var useCase = new RegistrarCuentaUseCase(login, renaper);

        var result = await useCase.EjecutarAsync(
            DocumentoPrueba, SexoPrueba, EmailPrueba, TelefonoPrueba,
            ApellidosPrueba, NombresPrueba, EjemplarPrueba, NroTramitePrueba, FechaNacimientoPrueba);

        Assert.False(result.success);
        Assert.Equal(RegistroRechazoMotivo.Desconocido, result.motivo);
    }

    [Fact]
    public async Task EjecutarAsync_exito_devuelve_success_sin_motivo()
    {
        var renaper = new FakeRenaperService
        {
            VerificarUsuarioHandler = (_, _) => Task.FromResult<VerificarUsuarioXroadssResponseDto?>(RenaperOk())
        };
        var login = new FakeLoginService
        {
            RegistroHandler = _ => Task.FromResult<(RegistroResponseDto?, string?)>(
                (new RegistroResponseDto { ActivacionApp = false }, null))
        };
        var useCase = new RegistrarCuentaUseCase(login, renaper);

        var result = await useCase.EjecutarAsync(
            DocumentoPrueba, SexoPrueba, EmailPrueba, TelefonoPrueba,
            ApellidosPrueba, NombresPrueba, EjemplarPrueba, NroTramitePrueba, FechaNacimientoPrueba);

        Assert.True(result.success);
        Assert.Null(result.motivo);
    }
}