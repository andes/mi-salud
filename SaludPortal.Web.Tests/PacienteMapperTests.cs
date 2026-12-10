using AndesServices.Entities;
using SaludPortal.Application.Mappers;
using SaludPortal.Web.Tests.Testing;

namespace SaludPortal.Web.Tests;

public class PacienteMapperTests
{
    [Fact]
    public void Fixture_deserializa_con_financiador_null()
    {
        var paciente = PacienteFixtures.FinanciadorNull();

        Assert.Equal("90000001", paciente.documento);
        Assert.NotNull(paciente.financiador);
        Assert.Single(paciente.financiador);
        Assert.Null(paciente.financiador[0]);
    }

    [Fact]
    public void MapToPacienteModel_con_financiador_null_no_tira_y_deja_financiadores_vacio()
    {
        var paciente = PacienteFixtures.FinanciadorNull();

        var modelo = paciente.MapToPacienteModel();

        Assert.NotNull(modelo);
        Assert.Equal("PRUEBA", modelo.Nombre);
        Assert.NotNull(modelo.Financiadores);
        Assert.Empty(modelo.Financiadores);
    }

    [Fact]
    public void MapToPacienteModel_descarta_financiador_null_y_conserva_el_valido()
    {
        var paciente = PacienteFixtures.FinanciadorNull();
        paciente.financiador = [null!, new Financiador { nombre = "OBRA SOCIAL PRUEBA", codigoPuco = 999999 }];

        var modelo = paciente.MapToPacienteModel();

        var financiador = Assert.Single(modelo.Financiadores!);
        Assert.Equal("OBRA SOCIAL PRUEBA", financiador.Nombre);
    }

    [Fact]
    public void MapToPacienteModel_descarta_contacto_null()
    {
        var paciente = PacienteConListasSinNull();
        paciente.contacto = [null!, new Contacto { tipo = "email", valor = "prueba@prueba.test" }];

        var modelo = paciente.MapToPacienteModel();

        Assert.Single(modelo.Contactos!);
    }

    [Fact]
    public void MapToPacienteModel_descarta_direccion_null()
    {
        var paciente = PacienteConListasSinNull();
        paciente.direccion = [null!, new Direccion { valor = "CALLE FICTICIA 123" }];

        var modelo = paciente.MapToPacienteModel();

        Assert.Single(modelo.Direcciones!);
    }

    [Fact]
    public void MapToPacienteModel_descarta_identificador_null()
    {
        var paciente = PacienteConListasSinNull();
        paciente.identificadores = [null!, new Identificador { entidad = "ENTIDAD PRUEBA", valor = "000001" }];

        var modelo = paciente.MapToPacienteModel();

        Assert.Single(modelo.Identificadores!);
    }

    [Fact]
    public void MapToPacienteModel_descarta_documento_null()
    {
        var paciente = PacienteConListasSinNull();
        paciente.documentos = [null!, new DocumentoAdjunto { tipo = new TipoDocumento { id = "1", label = "DNI" } }];

        var modelo = paciente.MapToPacienteModel();

        Assert.Single(modelo.Documentos!);
    }

    [Fact]
    public void MapToPacienteModel_descarta_relacion_null()
    {
        var paciente = PacienteConListasSinNull();
        paciente.relaciones = [null!, new Relacion { relacion = new RelacionTipo { nombre = "hijo/a" } }];

        var modelo = paciente.MapToPacienteModel();

        Assert.Single(modelo.Relaciones!);
    }

    /// <summary>Fixture sintético sin elementos null en financiador, para aislar cada lista.</summary>
    private static Paciente PacienteConListasSinNull()
    {
        var paciente = PacienteFixtures.FinanciadorNull();
        paciente.financiador = [];
        return paciente;
    }
}
