using AndesServices.DTOs.Login;
using AndesServices.Entities;
using AndesServices.Interfaces;

namespace SaludPortal.Web.Tests.Testing;

public sealed class FakeLoginService : ILoginService<User>
{
    public Func<string, string, Ref<string>, Task<User?>>? LoginWithMessage { get; set; }
    public Func<CrearContraseniaRequestDto, Task<(CrearContraseniaResponseDto?, string?)>>? CrearContraseniaHandler { get; set; }
    public Func<RegistroRequestDto, Task<(RegistroResponseDto? response, string? errorMessage)>>? RegistroHandler { get; set; }

    public Task<User?> Login(string email, string password) =>
        throw new NotSupportedException();

    public async Task<User> Login(string email, string password, Ref<string> mensaje)
    {
        if (LoginWithMessage is null)
            return null!;

        return await LoginWithMessage(email, password, mensaje) ?? null!;
    }

    public Task<(CrearContraseniaResponseDto? response, string? errorMessage)> CrearContrasenia(CrearContraseniaRequestDto dto) =>
        CrearContraseniaHandler?.Invoke(dto) ?? Task.FromResult<(CrearContraseniaResponseDto?, string?)>((null, null));

    public Task<bool> Logout(string token) => throw new NotSupportedException();
    public Task<bool> UpdateUser(User user) => throw new NotSupportedException();
    public Task<bool> DeleteUser(string id) => throw new NotSupportedException();
    public Task<User> GetUserById(string id) => throw new NotSupportedException();
    public Task<List<User>> GetAllUsers() => throw new NotSupportedException();
    public Task<OlvideContraseniaResponseDto?> OlvideContrasenia(OlvideContraseniaRequestDto request) => throw new NotSupportedException();
    public Task<bool> RestablecerPassword(string email) => throw new NotSupportedException();
    public Task<ReestablecerPasswordResponseDto?> ReestablecerPassword(ReestablecerPasswordRequestDto request) => throw new NotSupportedException();
    public Task<(RegistroResponseDto? response, string? errorMessage)> Registro(RegistroRequestDto dto) =>
        RegistroHandler?.Invoke(dto) ?? Task.FromResult<(RegistroResponseDto?, string?)>((null, null));
    public Task<ValidarCodigoActivacionResponseDto?> ValidarCodigoActivacion(ValidarCodigoActivacionRequestDto dto) => throw new NotSupportedException();
}