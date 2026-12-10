using SaludPortal.Web.Services;

namespace SaludPortal.Web.Tests;

public class LoginErrorMessageTests
{
    private const string CredencialesInvalidas = "Credenciales inválidas";
    private const string MensajeServicio = "No pudimos iniciar sesión. Intentá de nuevo en unos minutos.";

    [Fact]
    public void Status_401_con_mensaje_devuelve_ese_mensaje()
    {
        Assert.Equal("Usuario bloqueado", LoginErrorMessage.Desde(401, "Usuario bloqueado"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Status_401_sin_mensaje_devuelve_credenciales_invalidas(string? mensaje)
    {
        Assert.Equal(CredencialesInvalidas, LoginErrorMessage.Desde(401, mensaje));
    }

    [Fact]
    public void Status_400_con_mensaje_devuelve_ese_mensaje()
    {
        Assert.Equal("Email requerido", LoginErrorMessage.Desde(400, "Email requerido"));
    }

    [Fact]
    public void Status_400_sin_mensaje_devuelve_credenciales_invalidas()
    {
        Assert.Equal(CredencialesInvalidas, LoginErrorMessage.Desde(400, null));
    }

    [Theory]
    [InlineData(500, "Error interno del servidor")]
    [InlineData(500, null)]
    [InlineData(503, null)]
    [InlineData(0, null)]
    [InlineData(0, "Failed to fetch")]
    public void Status_5xx_o_red_devuelve_mensaje_de_servicio(int status, string? mensaje)
    {
        Assert.Equal(MensajeServicio, LoginErrorMessage.Desde(status, mensaje));
    }
}
