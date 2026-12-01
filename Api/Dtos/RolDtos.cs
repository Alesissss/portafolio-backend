namespace Api.Dtos;

public enum RolResultType
{
    Ok,
    NoExiste,
    NombreRepetido,
    PermisoNoExiste,
    YaEsBaja,
    ExisteReferencia,
    RolProtegido,
}

public record RolResult(RolResultType Estado, RolDto? Data = null);

public record PermisoNodoDto(
    string IdPermiso,
    string? IdPadre,
    string Nombre,
    string? Descripcion,
    short Orden,
    List<PermisoNodoDto> Hijos
);

public record RolDto(
    Guid IdRol,
    string Nombre,
    bool Estado,
    List<string> Permisos
);

public record RegistrarRequestRolDto(
    string Nombre,
    bool Estado,
    List<string> Permisos
);

public record EditarRequestRolDto(
    Guid IdRol,
    string Nombre,
    bool Estado,
    List<string> Permisos
);
