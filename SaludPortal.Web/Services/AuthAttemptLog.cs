using System.Text;

namespace SaludPortal.Web.Services;

public static class AuthAttemptLog
{
    public const string MotivoDatosInvalidos = "datos_invalidos";
    public const string MotivoRechazoAndes = "rechazo_andes";
    public const string MotivoCodigoInvalido = "codigo_invalido";

    private const int MaxEmailLength = 254;
    private const int MaxDetalleLength = 200;
    private const string Vacio = "(vacío)";

    public static string SanitizarEmail(string? value) => Sanitizar(value, MaxEmailLength);

    public static string SanitizarDetalle(string? value) => Sanitizar(value, MaxDetalleLength);

    private static string Sanitizar(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
            return Vacio;

        var sb = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (!char.IsControl(c))
                sb.Append(c);
        }

        var result = sb.ToString().Trim();
        if (result.Length == 0)
            return Vacio;

        return result.Length <= maxLength ? result : result[..maxLength];
    }
}