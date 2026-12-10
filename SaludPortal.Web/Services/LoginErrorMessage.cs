namespace SaludPortal.Web.Services;

/// <summary>
/// Mensaje a mostrar en la pantalla de login según el status HTTP de <c>api/auth/login</c>.
/// 400/401: mensaje del servidor o "Credenciales inválidas". 5xx, red (0) u otros: mensaje de servicio.
/// </summary>
public static class LoginErrorMessage
{
    public const string CredencialesInvalidas = "Credenciales inválidas";
    public const string ServicioNoDisponible = "No pudimos iniciar sesión. Intentá de nuevo en unos minutos.";

    public static string Desde(int status, string? message) => status switch
    {
        400 or 401 => string.IsNullOrWhiteSpace(message) ? CredencialesInvalidas : message,
        _ => ServicioNoDisponible
    };
}
