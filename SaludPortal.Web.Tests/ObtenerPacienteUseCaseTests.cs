using SaludPortal.Application.UseCases.Paciente;
using SaludPortal.Web.Tests.Testing;

namespace SaludPortal.Web.Tests;

public class ObtenerPacienteUseCaseTests
{
    [Fact]
    public async Task EjecutarAsync_con_financiador_null_devuelve_modelo()
    {
        var fake = new FakePacienteService
        {
            ObtenerPorId = (_, _) => Task.FromResult(PacienteFixtures.FinanciadorNull())
        };
        var useCase = new ObtenerPacienteUseCase(fake);

        var modelo = await useCase.EjecutarAsync("000000000000000000000001", "token-prueba");

        Assert.NotNull(modelo);
        Assert.Equal("90000001", modelo.Documento);
    }
}
