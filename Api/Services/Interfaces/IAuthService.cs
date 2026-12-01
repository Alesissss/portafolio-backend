using Api.Dtos;

namespace Api.Services.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResult> LoginAsync(LoginRequestDto dto);
        Task<List<string>> ObtenerPermisosPorRolAsync(Guid idRol);
    }
}
