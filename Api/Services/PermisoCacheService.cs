using Api.Data;
using Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Api.Services
{
    /// <summary>
    /// Resuelve los permisos activos de un rol usando caché en memoria por IdRol.
    /// - En operación normal evita golpear PostgreSQL en cada request (clave para carga alta).
    /// - Al editar/dar de baja/eliminar un rol, se invalida su clave inmediatamente para que
    ///   los cambios apliquen al instante sin que el usuario tenga que volver a iniciar sesión.
    /// </summary>
    public class PermisoCacheService(PortafolioDbContext _context, IMemoryCache _cache) : IPermisoCacheService
    {
        private static string Clave(Guid idRol) => $"permisos_rol_{idRol}";

        public async Task<HashSet<string>> ObtenerPermisosPorRolAsync(Guid idRol)
        {
            var clave = Clave(idRol);

            if (_cache.TryGetValue(clave, out HashSet<string>? permisosEnCache) && permisosEnCache is not null)
                return permisosEnCache;

            // Verificamos que el rol siga activo (Estado = true y EstadoRegistro = true vía query filter).
            var rolActivo = await _context.Roles
                .AsNoTracking()
                .AnyAsync(r => r.IdRol == idRol && r.Estado);

            HashSet<string> permisos;
            if (!rolActivo)
            {
                permisos = [];
            }
            else
            {
                // El query filter global filtra EstadoRegistro = true en PermisosRol y Permisos.
                var lista = await _context.PermisosRol
                    .AsNoTracking()
                    .Where(pr => pr.IdRol == idRol && pr.Permiso.EstadoRegistro)
                    .Select(pr => pr.IdPermiso)
                    .ToListAsync();

                permisos = lista.ToHashSet(StringComparer.Ordinal);
            }

            _cache.Set(clave, permisos, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10),
                SlidingExpiration = TimeSpan.FromMinutes(5),
            });

            return permisos;
        }

        public void InvalidarRol(Guid idRol)
        {
            _cache.Remove(Clave(idRol));
        }
    }
}
