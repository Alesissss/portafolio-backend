namespace Api.Services.Interfaces
{
    public interface IPermisoCacheService
    {
        Task<HashSet<string>> ObtenerPermisosPorRolAsync(Guid idRol);
        void InvalidarRol(Guid idRol);
    }
}
