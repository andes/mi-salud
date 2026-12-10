using System.Text.Json;
using AndesServices.Entities;

namespace SaludPortal.Web.Tests.Testing;

/// <summary>Carga fixtures sintéticos de pacientes (datos ficticios) como lo hace ReadFromJsonAsync.</summary>
public static class PacienteFixtures
{
    private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web);

    public static Paciente Cargar(string archivo)
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", archivo));
        return JsonSerializer.Deserialize<Paciente>(json, Opciones)
               ?? throw new InvalidOperationException($"No se pudo deserializar el fixture {archivo}");
    }

    public static Paciente FinanciadorNull() => Cargar("paciente-financiador-null.json");
}
