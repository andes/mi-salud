using AndesServices.DTOs;
using AndesServices.Entities;
using AndesServices.Interfaces;

namespace SaludPortal.Web.Tests.Testing;

public sealed class FakePacienteService : IPaciente
{
    public Func<string, string?, Task<Paciente>>? ObtenerPorId { get; set; }

    public Task<Paciente> ObtenerPacientePorIdAsync(string idPaciente, string? token = null) =>
        ObtenerPorId?.Invoke(idPaciente, token) ?? Task.FromResult(new Paciente { id = idPaciente });

    public Task<List<FamiliarRelacion>?> ObtenerRelacionesAsync(string titularId) =>
        throw new NotSupportedException();

    public Task<userLocation> ObtenerGeoreferenciaPaciente(string direccion) =>
        throw new NotSupportedException();

    public Task<Paciente> ModificarDatos(string idPaciente, ActualizarPacienteDto paciente) =>
        throw new NotSupportedException();

    public Direccion? ObtenerDireccionPrioritaria(Paciente? paciente) => throw new NotSupportedException();

    public ActualizarPacienteDireccionDto? ObtenerDireccionPrioritaria(ActualizarPacienteDto paciente) =>
        throw new NotSupportedException();
}