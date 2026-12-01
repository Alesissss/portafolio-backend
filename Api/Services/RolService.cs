using Api.Common;
using Api.Data;
using Api.Dtos;
using Api.Models;
using Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Api.Services
{
    public class RolService(PortafolioDbContext _context, IPermisoCacheService _permisoCache) : IRolService
    {
        private const string NombreRolSuperadmin = "Superadmin";

        private static bool EsSuperadmin(string nombre) =>
            string.Equals(nombre.Trim(), NombreRolSuperadmin, StringComparison.OrdinalIgnoreCase);

        public async Task<List<RolDto>> ListarRolesAsync()
        {
            var roles = await _context.Roles
                .AsNoTracking()
                .OrderBy(r => r.Nombre)
                .ToListAsync();

            var asignaciones = await _context.PermisosRol
                .AsNoTracking()
                .Select(pr => new { pr.IdRol, pr.IdPermiso })
                .ToListAsync();

            var permisosPorRol = asignaciones
                .GroupBy(a => a.IdRol)
                .ToDictionary(g => g.Key, g => g.Select(x => x.IdPermiso).OrderBy(p => p).ToList());

            return roles.Select(r => new RolDto(
                IdRol: r.IdRol,
                Nombre: r.Nombre,
                Estado: r.Estado,
                Permisos: permisosPorRol.TryGetValue(r.IdRol, out var lista) ? lista : []
            )).ToList();
        }

        public async Task<RolResult> ObtenerUnRolAsync(Guid id)
        {
            var rol = await _context.Roles
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.IdRol == id);

            if (rol == null) return new RolResult(RolResultType.NoExiste);

            var permisos = await _context.PermisosRol
                .AsNoTracking()
                .Where(pr => pr.IdRol == id)
                .Select(pr => pr.IdPermiso)
                .OrderBy(p => p)
                .ToListAsync();

            return new RolResult(
                RolResultType.Ok,
                new RolDto(rol.IdRol, rol.Nombre, rol.Estado, permisos)
            );
        }

        public async Task<List<PermisoNodoDto>> ListarPermisosArbolAsync()
        {
            var permisos = await _context.Permisos
                .AsNoTracking()
                .OrderBy(p => p.Orden)
                .ThenBy(p => p.Nombre)
                .ToListAsync();

            var hijosPorPadre = permisos
                .Where(p => p.IdPadre != null)
                .GroupBy(p => p.IdPadre!)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderBy(p => p.Orden)
                          .Select(p => new PermisoNodoDto(
                              p.IdPermiso,
                              p.IdPadre,
                              p.Nombre,
                              p.Descripcion,
                              p.Orden,
                              []
                          ))
                          .ToList()
                );

            return permisos
                .Where(p => p.IdPadre == null)
                .OrderBy(p => p.Orden)
                .Select(p => new PermisoNodoDto(
                    p.IdPermiso,
                    p.IdPadre,
                    p.Nombre,
                    p.Descripcion,
                    p.Orden,
                    hijosPorPadre.TryGetValue(p.IdPermiso, out var hijos) ? hijos : []
                ))
                .ToList();
        }

        public async Task<RolResultType> RegistrarRolAsync(RegistrarRequestRolDto dto)
        {
            var nombre = dto.Nombre.Trim();

            bool existeNombre = await _context.Roles
                .AnyAsync(r => r.Nombre.ToLower() == nombre.ToLower());
            if (existeNombre) return RolResultType.NombreRepetido;

            var permisosUnicos = dto.Permisos
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (permisosUnicos.Count > 0)
            {
                var existentes = await _context.Permisos
                    .Where(p => permisosUnicos.Contains(p.IdPermiso))
                    .CountAsync();
                if (existentes != permisosUnicos.Count)
                    return RolResultType.PermisoNoExiste;
            }

            var rol = new Rol
            {
                IdRol = Guid.NewGuid(),
                Nombre = nombre,
                Estado = dto.Estado,
            };

            _context.Roles.Add(rol);

            foreach (var idPermiso in permisosUnicos)
            {
                _context.PermisosRol.Add(new PermisoRol
                {
                    IdRol = rol.IdRol,
                    IdPermiso = idPermiso,
                });
            }

            await _context.SaveChangesAsync();
            return RolResultType.Ok;
        }

        public async Task<RolResultType> EditarRolAsync(EditarRequestRolDto dto)
        {
            var rol = await _context.Roles.FirstOrDefaultAsync(r => r.IdRol == dto.IdRol);
            if (rol == null) return RolResultType.NoExiste;

            var nombre = dto.Nombre.Trim();
            var permisosUnicos = dto.Permisos
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToHashSet(StringComparer.Ordinal);

            // Protección anti-bloqueo: el rol Superadmin no puede renombrarse, inactivarse ni perder MOD_CONFIGURACION.
            if (EsSuperadmin(rol.Nombre))
            {
                if (!EsSuperadmin(nombre) || !dto.Estado || !permisosUnicos.Contains(Permisos.ModConfiguracion))
                    return RolResultType.RolProtegido;
            }

            bool existeNombre = await _context.Roles
                .AnyAsync(r => r.Nombre.ToLower() == nombre.ToLower() && r.IdRol != dto.IdRol);
            if (existeNombre) return RolResultType.NombreRepetido;

            if (permisosUnicos.Count > 0)
            {
                var existentes = await _context.Permisos
                    .Where(p => permisosUnicos.Contains(p.IdPermiso))
                    .CountAsync();
                if (existentes != permisosUnicos.Count)
                    return RolResultType.PermisoNoExiste;
            }

            rol.Nombre = nombre;
            rol.Estado = dto.Estado;

            // IgnoreQueryFilters: permiso_rol tiene PK compuesta (id_permiso, id_rol) y soft-delete.
            // Si un permiso fue quitado antes (EstadoRegistro = false) y vuelve a marcarse,
            // reactivamos esa fila en vez de hacer INSERT (evita violación de PK).
            var filasActuales = await _context.PermisosRol
                .IgnoreQueryFilters()
                .Where(pr => pr.IdRol == rol.IdRol)
                .ToListAsync();

            var filasPorPermiso = filasActuales.ToDictionary(pr => pr.IdPermiso, StringComparer.Ordinal);

            foreach (var fila in filasActuales)
            {
                if (!permisosUnicos.Contains(fila.IdPermiso) && fila.EstadoRegistro)
                {
                    fila.EstadoRegistro = false;
                }
            }

            foreach (var idPermiso in permisosUnicos)
            {
                if (filasPorPermiso.TryGetValue(idPermiso, out var existente))
                {
                    if (!existente.EstadoRegistro)
                        existente.EstadoRegistro = true;
                }
                else
                {
                    _context.PermisosRol.Add(new PermisoRol
                    {
                        IdRol = rol.IdRol,
                        IdPermiso = idPermiso,
                        EstadoRegistro = true,
                    });
                }
            }

            await _context.SaveChangesAsync();

            // Invalidación inmediata: los usuarios con este rol ven el cambio en su próximo request sin reloguear.
            _permisoCache.InvalidarRol(rol.IdRol);

            return RolResultType.Ok;
        }

        public async Task<RolResultType> DarBajaRolAsync(Guid id)
        {
            var rol = await _context.Roles.FirstOrDefaultAsync(r => r.IdRol == id);
            if (rol == null) return RolResultType.NoExiste;

            if (EsSuperadmin(rol.Nombre)) return RolResultType.RolProtegido;
            if (!rol.Estado) return RolResultType.YaEsBaja;

            rol.Estado = false;
            await _context.SaveChangesAsync();

            _permisoCache.InvalidarRol(rol.IdRol);
            return RolResultType.Ok;
        }

        public async Task<RolResultType> EliminarRolAsync(Guid id)
        {
            var rol = await _context.Roles.FirstOrDefaultAsync(r => r.IdRol == id);
            if (rol == null) return RolResultType.NoExiste;

            if (EsSuperadmin(rol.Nombre)) return RolResultType.RolProtegido;

            bool tieneUsuarios = await _context.Usuarios.AnyAsync(u => u.IdRol == id);
            if (tieneUsuarios) return RolResultType.ExisteReferencia;

            var permisosRol = await _context.PermisosRol
                .Where(pr => pr.IdRol == id)
                .ToListAsync();

            foreach (var pr in permisosRol)
                pr.EstadoRegistro = false;

            rol.EstadoRegistro = false;
            await _context.SaveChangesAsync();

            _permisoCache.InvalidarRol(rol.IdRol);
            return RolResultType.Ok;
        }
    }
}
