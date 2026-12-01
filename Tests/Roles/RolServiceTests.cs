using Api.Common;
using Api.Dtos;
using Api.Models;
using Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Tests.Infra;

namespace Tests.Roles
{
    public class RolServiceTests
    {
        private static void SembrarPermisosBasicos(Api.Data.PortafolioDbContext ctx)
        {
            ctx.Permisos.AddRange(
                new Permiso { IdPermiso = Permisos.ModVentas, IdPadre = null, Nombre = "Módulo de Ventas", Orden = 1 },
                new Permiso { IdPermiso = Permisos.VentasListar, IdPadre = Permisos.ModVentas, Nombre = "Listar Ventas", Orden = 1 },
                new Permiso { IdPermiso = Permisos.VentasAnular, IdPadre = Permisos.ModVentas, Nombre = "Anular Venta", Orden = 2 },
                new Permiso { IdPermiso = Permisos.ModConfiguracion, IdPadre = null, Nombre = "Módulo de Configuración", Orden = 6 }
            );
        }

        [Fact]
        public async Task RegistrarRol_ConPermisosValidos_CreaRolYPermisos()
        {
            var db = Guid.NewGuid().ToString();
            using (var ctx = TestDb.Nuevo(db))
            {
                SembrarPermisosBasicos(ctx);
                await ctx.SaveChangesAsync();
            }

            using var cache = new MemoryCache(new MemoryCacheOptions());
            var dto = new RegistrarRequestRolDto("Auditor", true, [Permisos.ModVentas, Permisos.VentasListar]);

            RolResultType resultado;
            using (var ctx = TestDb.Nuevo(db))
            {
                var cacheService = new PermisoCacheService(ctx, cache);
                var service = new RolService(ctx, cacheService);
                resultado = await service.RegistrarRolAsync(dto);
            }

            Assert.Equal(RolResultType.Ok, resultado);
            using (var ctx = TestDb.Nuevo(db))
            {
                var rol = ctx.Roles.Single();
                Assert.Equal("Auditor", rol.Nombre);
                var permisos = ctx.PermisosRol.Where(pr => pr.IdRol == rol.IdRol).Select(pr => pr.IdPermiso).ToList();
                Assert.Equal(2, permisos.Count);
                Assert.Contains(Permisos.ModVentas, permisos);
                Assert.Contains(Permisos.VentasListar, permisos);
            }
        }

        [Fact]
        public async Task EditarRol_AlQuitarYVolverAAsignarPermiso_ReactivaSinChocarConPKYInvalidaCache()
        {
            var db = Guid.NewGuid().ToString();
            var idRol = Guid.NewGuid();
            using (var ctx = TestDb.Nuevo(db))
            {
                SembrarPermisosBasicos(ctx);
                ctx.Roles.Add(new Rol { IdRol = idRol, Nombre = "Supervisor", Estado = true });
                ctx.PermisosRol.Add(new PermisoRol { IdRol = idRol, IdPermiso = Permisos.VentasListar });
                await ctx.SaveChangesAsync();
            }

            using var cache = new MemoryCache(new MemoryCacheOptions());

            // 1) Calentar caché: tiene VentasListar
            using (var ctx = TestDb.Nuevo(db))
            {
                var permisos = await new PermisoCacheService(ctx, cache).ObtenerPermisosPorRolAsync(idRol);
                Assert.Contains(Permisos.VentasListar, permisos);
            }

            // 2) Quitar VentasListar (soft-delete en permiso_rol) y verificar invalidación inmediata de caché
            using (var ctx = TestDb.Nuevo(db))
            {
                var cacheService = new PermisoCacheService(ctx, cache);
                var res = await new RolService(ctx, cacheService)
                    .EditarRolAsync(new EditarRequestRolDto(idRol, "Supervisor", true, [Permisos.ModVentas]));
                Assert.Equal(RolResultType.Ok, res);
            }

            using (var ctx = TestDb.Nuevo(db))
            {
                var permisos = await new PermisoCacheService(ctx, cache).ObtenerPermisosPorRolAsync(idRol);
                Assert.DoesNotContain(Permisos.VentasListar, permisos);
                Assert.Contains(Permisos.ModVentas, permisos);
            }

            // 3) Volver a asignar VentasListar: debe reactivar la fila soft-deleted sin violar PK
            using (var ctx = TestDb.Nuevo(db))
            {
                var cacheService = new PermisoCacheService(ctx, cache);
                var res = await new RolService(ctx, cacheService)
                    .EditarRolAsync(new EditarRequestRolDto(idRol, "Supervisor", true, [Permisos.ModVentas, Permisos.VentasListar]));
                Assert.Equal(RolResultType.Ok, res);
            }

            using (var ctx = TestDb.Nuevo(db))
            {
                var permisos = await new PermisoCacheService(ctx, cache).ObtenerPermisosPorRolAsync(idRol);
                Assert.Contains(Permisos.VentasListar, permisos);
                Assert.Equal(2, await ctx.PermisosRol.IgnoreQueryFilters().CountAsync(pr => pr.IdRol == idRol));
            }
        }

        [Fact]
        public async Task EditarRol_SuperadminSinConfiguracion_DevuelveRolProtegido()
        {
            var db = Guid.NewGuid().ToString();
            var idRol = Guid.NewGuid();
            using (var ctx = TestDb.Nuevo(db))
            {
                SembrarPermisosBasicos(ctx);
                ctx.Roles.Add(new Rol { IdRol = idRol, Nombre = "Superadmin", Estado = true });
                ctx.PermisosRol.Add(new PermisoRol { IdRol = idRol, IdPermiso = Permisos.ModConfiguracion });
                await ctx.SaveChangesAsync();
            }

            using var cache = new MemoryCache(new MemoryCacheOptions());
            using (var ctx = TestDb.Nuevo(db))
            {
                var service = new RolService(ctx, new PermisoCacheService(ctx, cache));
                var res = await service.EditarRolAsync(
                    new EditarRequestRolDto(idRol, "Superadmin", true, [Permisos.ModVentas]));
                Assert.Equal(RolResultType.RolProtegido, res);
            }
        }

        [Fact]
        public async Task EliminarRol_ConUsuariosAsociados_DevuelveExisteReferencia()
        {
            var db = Guid.NewGuid().ToString();
            var idRol = Guid.NewGuid();
            using (var ctx = TestDb.Nuevo(db))
            {
                ctx.Roles.Add(new Rol { IdRol = idRol, Nombre = "Vendedor", Estado = true });
                ctx.Usuarios.Add(new Usuario
                {
                    IdUsuario = Guid.NewGuid(),
                    IdRol = idRol,
                    Nombres = "Juan",
                    ApellidoPaterno = "Perez",
                    ApellidoMaterno = "Lopez",
                    Correo = "jperez@demo.com",
                    Username = "jperez",
                    PasswordHash = "hash",
                    Estado = true,
                });
                await ctx.SaveChangesAsync();
            }

            using var cache = new MemoryCache(new MemoryCacheOptions());
            using (var ctx = TestDb.Nuevo(db))
            {
                var service = new RolService(ctx, new PermisoCacheService(ctx, cache));
                var res = await service.EliminarRolAsync(idRol);
                Assert.Equal(RolResultType.ExisteReferencia, res);
            }
        }

        [Fact]
        public async Task PermisoCacheService_RolInactivo_DevuelveConjuntoVacio()
        {
            var db = Guid.NewGuid().ToString();
            var idRol = Guid.NewGuid();
            using (var ctx = TestDb.Nuevo(db))
            {
                SembrarPermisosBasicos(ctx);
                ctx.Roles.Add(new Rol { IdRol = idRol, Nombre = "Inactivo", Estado = false });
                ctx.PermisosRol.Add(new PermisoRol { IdRol = idRol, IdPermiso = Permisos.ModVentas });
                await ctx.SaveChangesAsync();
            }

            using var cache = new MemoryCache(new MemoryCacheOptions());
            using (var ctx = TestDb.Nuevo(db))
            {
                var permisos = await new PermisoCacheService(ctx, cache).ObtenerPermisosPorRolAsync(idRol);
                Assert.Empty(permisos);
            }
        }

        [Fact]
        public async Task ListarPermisosArbol_OrganizaPadresEHijosPorOrden()
        {
            var db = Guid.NewGuid().ToString();
            using (var ctx = TestDb.Nuevo(db))
            {
                SembrarPermisosBasicos(ctx);
                await ctx.SaveChangesAsync();
            }

            using var cache = new MemoryCache(new MemoryCacheOptions());
            using (var ctx = TestDb.Nuevo(db))
            {
                var arbol = await new RolService(ctx, new PermisoCacheService(ctx, cache)).ListarPermisosArbolAsync();
                Assert.Equal(2, arbol.Count);
                Assert.Equal(Permisos.ModVentas, arbol[0].IdPermiso);
                Assert.Equal(2, arbol[0].Hijos.Count);
                Assert.Equal(Permisos.VentasListar, arbol[0].Hijos[0].IdPermiso);
                Assert.Equal(Permisos.ModConfiguracion, arbol[1].IdPermiso);
                Assert.Empty(arbol[1].Hijos);
            }
        }
    }
}
