using Api.Common;
using Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Api.Configurations
{
    public sealed class PermisoRequirement(string permiso) : IAuthorizationRequirement
    {
        public string Permiso { get; } = permiso;
    }

    /// <summary>
    /// Evalúa si el rol del usuario autenticado (claim "role" del JWT) posee el permiso requerido.
    /// Se registra como Scoped para poder inyectar IPermisoCacheService (que depende del DbContext).
    /// </summary>
    public sealed class PermisoAuthorizationHandler(IPermisoCacheService _permisoCache)
        : AuthorizationHandler<PermisoRequirement>
    {
        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            PermisoRequirement requirement)
        {
            var roleClaim = context.User.FindFirst("role")?.Value;
            if (!Guid.TryParse(roleClaim, out var idRol))
                return;

            var permisos = await _permisoCache.ObtenerPermisosPorRolAsync(idRol);
            if (permisos.Contains(requirement.Permiso))
            {
                context.Succeed(requirement);
            }
        }
    }

    /// <summary>
    /// Devuelve el mismo sobre uniforme ApiResponse en 403 Forbidden (en vez de un cuerpo vacío),
    /// para que el frontend muestre el mensaje de error sin lógica especial.
    /// </summary>
    public sealed class ApiAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
    {
        private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

        public async Task HandleAsync(
            RequestDelegate next,
            HttpContext context,
            AuthorizationPolicy policy,
            PolicyAuthorizationResult authorizeResult)
        {
            if (authorizeResult.Forbidden)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(
                    ApiResponse<object>.Fail("No tienes permisos para realizar esta acción."));
                return;
            }

            await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
        }
    }
}
