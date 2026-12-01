using Api.Common;
using Api.Dtos;
using Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers
{
    [Authorize(Policy = Permisos.ModConfiguracion)]
    [Route("api/[controller]")]
    [ApiController]
    public class RolController(IRolService _rolService) : ControllerBase
    {
        // Listar todos los roles con sus permisos asignados
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<List<RolDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApiResponse<List<RolDto>>>> ListarRoles()
        {
            var roles = await _rolService.ListarRolesAsync();
            return Ok(ApiResponse<List<RolDto>>.Success(roles, "Roles listados correctamente"));
        }

        // Obtener el catálogo jerárquico de permisos (módulos y acciones)
        [HttpGet("permisos")]
        [ProducesResponseType(typeof(ApiResponse<List<PermisoNodoDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApiResponse<List<PermisoNodoDto>>>> ListarPermisos()
        {
            var permisos = await _rolService.ListarPermisosArbolAsync();
            return Ok(ApiResponse<List<PermisoNodoDto>>.Success(permisos, "Permisos listados correctamente"));
        }

        // Obtener un rol por ID
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ApiResponse<RolDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApiResponse<RolDto>>> ListarUnRol(Guid id)
        {
            var result = await _rolService.ObtenerUnRolAsync(id);
            return result.Estado switch
            {
                RolResultType.Ok =>
                    Ok(ApiResponse<RolDto>.Success(result.Data!, "Rol obtenido correctamente")),
                RolResultType.NoExiste =>
                    NotFound(ApiResponse<object>.Fail("El rol buscado no existe.")),
                _ => StatusCode(500, ApiResponse<object>.Fail("Ocurrió un error inesperado al consultar el rol."))
            };
        }

        // Registrar rol y sus permisos
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApiResponse<object>>> RegistrarRol([FromBody] RegistrarRequestRolDto dto)
        {
            var result = await _rolService.RegistrarRolAsync(dto);
            return result switch
            {
                RolResultType.Ok =>
                    StatusCode(201, ApiResponse<object>.Success("Rol registrado correctamente")),
                RolResultType.NombreRepetido =>
                    BadRequest(ApiResponse<object>.Fail("El nombre del rol ya está en uso. Por favor, elija otro.")),
                RolResultType.PermisoNoExiste =>
                    BadRequest(ApiResponse<object>.Fail("Uno o más permisos seleccionados no existen.")),
                _ => StatusCode(500, ApiResponse<object>.Fail("Ocurrió un error inesperado al registrar el rol."))
            };
        }

        // Editar rol y sus permisos
        [HttpPut]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApiResponse<object>>> EditarRol([FromBody] EditarRequestRolDto dto)
        {
            var result = await _rolService.EditarRolAsync(dto);
            return result switch
            {
                RolResultType.Ok =>
                    Ok(ApiResponse<object>.Success("Rol actualizado correctamente")),
                RolResultType.NoExiste =>
                    NotFound(ApiResponse<object>.Fail("El rol que intenta editar no existe.")),
                RolResultType.NombreRepetido =>
                    BadRequest(ApiResponse<object>.Fail("El nombre del rol ya está en uso por otro rol.")),
                RolResultType.PermisoNoExiste =>
                    BadRequest(ApiResponse<object>.Fail("Uno o más permisos seleccionados no existen.")),
                RolResultType.RolProtegido =>
                    BadRequest(ApiResponse<object>.Fail("El rol Superadmin no puede renombrarse, inactivarse ni perder el acceso a Configuración.")),
                _ => StatusCode(500, ApiResponse<object>.Fail("Ocurrió un error inesperado al actualizar el rol."))
            };
        }

        // Dar de baja rol
        [HttpPatch("{id:guid}")]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApiResponse<object>>> DarBajaRol(Guid id)
        {
            var result = await _rolService.DarBajaRolAsync(id);
            return result switch
            {
                RolResultType.Ok =>
                    Ok(ApiResponse<object>.Success("Rol dado de baja correctamente")),
                RolResultType.NoExiste =>
                    NotFound(ApiResponse<object>.Fail("El rol que intenta dar de baja no existe.")),
                RolResultType.YaEsBaja =>
                    BadRequest(ApiResponse<object>.Fail("El rol ya está dado de baja.")),
                RolResultType.RolProtegido =>
                    BadRequest(ApiResponse<object>.Fail("El rol Superadmin no puede ser dado de baja.")),
                _ => StatusCode(500, ApiResponse<object>.Fail("Ocurrió un error inesperado al dar de baja el rol."))
            };
        }

        // Eliminar rol (soft delete)
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ApiResponse<object>>> EliminarRol(Guid id)
        {
            var result = await _rolService.EliminarRolAsync(id);
            return result switch
            {
                RolResultType.Ok =>
                    Ok(ApiResponse<object>.Success("Rol eliminado correctamente")),
                RolResultType.NoExiste =>
                    NotFound(ApiResponse<object>.Fail("El rol que intenta eliminar no existe.")),
                RolResultType.RolProtegido =>
                    BadRequest(ApiResponse<object>.Fail("El rol Superadmin no puede ser eliminado.")),
                RolResultType.ExisteReferencia =>
                    BadRequest(ApiResponse<object>.Fail("No se puede eliminar el rol porque tiene usuarios asociados.")),
                _ => StatusCode(500, ApiResponse<object>.Fail("Ocurrió un error inesperado al eliminar el rol."))
            };
        }
    }
}
