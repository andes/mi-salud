using SaludPortal.Web.Services;

namespace SaludPortal.Web.Tests;

public class AuthAttemptLogTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void SanitizarEmail_vacio_o_null_devuelve_marcador(string? input)
    {
        Assert.Equal("(vacío)", AuthAttemptLog.SanitizarEmail(input));
    }

    [Fact]
    public void SanitizarEmail_quita_cr_lf_y_control()
    {
        const string raw = "user\r\n@mail.com\u0007";
        Assert.Equal("user@mail.com", AuthAttemptLog.SanitizarEmail(raw));
    }

    [Fact]
    public void SanitizarEmail_trunca_a_254()
    {
        var input = new string('a', 300);
        var result = AuthAttemptLog.SanitizarEmail(input);
        Assert.Equal(254, result.Length);
        Assert.Equal(new string('a', 254), result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void SanitizarDetalle_vacio_o_null_devuelve_marcador(string? input)
    {
        Assert.Equal("(vacío)", AuthAttemptLog.SanitizarDetalle(input));
    }

    [Fact]
    public void SanitizarDetalle_quita_control_y_trunca_a_200()
    {
        var input = new string('x', 180) + "\n" + new string('y', 50);
        var result = AuthAttemptLog.SanitizarDetalle(input);
        Assert.Equal(200, result.Length);
        Assert.DoesNotContain('\n', result);
        Assert.DoesNotContain('\r', result);
    }
}