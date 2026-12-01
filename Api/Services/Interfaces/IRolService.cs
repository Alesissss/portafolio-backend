using Api.Dtos;

namespace Api.Services.Interfaces
{
    public interface IRolService
    {
        Task<List<RolDto>> ListarRolesAsync();
        Task<RolResult> ObtenerUnRolAsync(Guid id);
        Task<List<PermisoNodoDto>> ListarPermisosArbolAsync();
        Task<RolResultType> RegistrarRolAsync(RegistrarRequestRolDto dto);
        Task<RolResultType> EditarRolAsync(EditarRequestRolDto dto);
        Task<RolResultType> DarBajaRolAsync(Guid id);
        Task<RolResultType> EliminarRolAsync(Guid id);
    }
}
