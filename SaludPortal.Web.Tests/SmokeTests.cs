using SaludPortal.Application.Models.Paciente;

namespace SaludPortal.Web.Tests;

public class SmokeTests
{
    [Fact]
    public void Referencias_de_proyecto_resuelven_tipos_del_stack_web()
    {
        Assert.NotNull(typeof(PacienteModel));
        Assert.NotNull(typeof(AdminLogsServices.DependencyInjection.AdminLogsServiceCollectionExtensions));
        Assert.NotNull(typeof(Program));
    }
}