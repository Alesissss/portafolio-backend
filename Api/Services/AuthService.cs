using Api.Data;
using Api.Dtos;
using Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Api.Services
{
    public class AuthService : IAuthService
    {
        private readonly PortafolioDbContext _context;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly IPermisoCacheService _permisoCacheService;

        public AuthService(
            PortafolioDbContext context,
            IJwtTokenService jwtTokenService,
            IPermisoCacheService permisoCacheService)
        {
            _context = context;
            _jwtTokenService = jwtTokenService;
            _permisoCacheService = permisoCacheService;
        }

        // Login
        public async Task<AuthResult> LoginAsync(LoginRequestDto dto)
        {
            var usuario = await _context.Usuarios
                .Include(u => u.Rol)
                .FirstOrDefaultAsync(u => u.Username == dto.Username);

            // Usuario no encontrado (no se deberían dar detalles de si el usuario existe o no)
            if (usuario == null) return new AuthResult(AuthResultType.CredencialesInvalidas);

            // Rol no encontrado o inactivo
            if (usuario.Rol == null || !usuario.Rol.Estado) return new AuthResult(AuthResultType.RolNoEncontrado);

            // Usuario inactivo
            if (!usuario.Estado) return new AuthResult(AuthResultType.UsuarioInactivo);

            // Verificar la contraseña y solo arrojar error de credenciales inválidas si no coincide
            bool isPasswordValid = BCrypt.Net.BCrypt.Verify(dto.Password, usuario.PasswordHash);
            if (!isPasswordValid) return new AuthResult(AuthResultType.CredencialesInvalidas);

            var (token, expiraEn) = _jwtTokenService.GenerarToken(usuario);
            var permisos = await _permisoCacheService.ObtenerPermisosPorRolAsync(usuario.IdRol);

            var loginResponse = new LoginResponseDto(
                Token: token,
                Expiration: expiraEn,
                Usuario: new UsuarioAuthDto(
                    IdUsuario: usuario.IdUsuario,
                    IdRol: usuario.IdRol,
                    NombreRol: usuario.Rol.Nombre,
                    ApellidoPaterno: usuario.ApellidoPaterno,
                    ApellidoMaterno: usuario.ApellidoMaterno,
                    Nombres: usuario.Nombres,
                    Correo: usuario.Correo,
                    Username: usuario.Username,
                    Estado: usuario.Estado
                ),
                Permisos: permisos.OrderBy(p => p).ToList()
            );

            return new AuthResult(AuthResultType.Ok, loginResponse);
        }

        public async Task<List<string>> ObtenerPermisosPorRolAsync(Guid idRol)
        {
            var permisos = await _permisoCacheService.ObtenerPermisosPorRolAsync(idRol);
            return permisos.OrderBy(p => p).ToList();
        }
    }
}
