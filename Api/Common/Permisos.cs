namespace Api.Common
{
    /// <summary>
    /// Códigos de permiso del sistema. Deben coincidir 1 a 1 con los registros de la tabla `permiso` (02_DML.sql).
    /// Se usan como nombres de Policy en [Authorize(Policy = Permisos.X)].
    /// </summary>
    public static class Permisos
    {
        // Ventas
        public const string ModVentas = "MOD_VENTAS";
        public const string VentasListar = "ACC_VENTAS_LISTAR";
        public const string VentasRegistrar = "ACC_VENTAS_REGISTRAR";
        public const string VentasEditar = "ACC_VENTAS_EDITAR";
        public const string VentasEliminar = "ACC_VENTAS_ELIMINAR";
        public const string VentasGenerar = "ACC_VENTAS_GENERAR";
        public const string VentasPagar = "ACC_VENTAS_PAGAR";
        public const string VentasAnular = "ACC_VENTAS_ANULAR";

        // Categorías
        public const string ModCategorias = "MOD_CATEGORIAS";
        public const string CategoriasListar = "ACC_CAT_LISTAR";
        public const string CategoriasRegistrar = "ACC_CAT_REGISTRAR";
        public const string CategoriasEditar = "ACC_CAT_EDITAR";
        public const string CategoriasBaja = "ACC_CAT_BAJA";
        public const string CategoriasEliminar = "ACC_CAT_ELIMINAR";

        // Productos
        public const string ModProductos = "MOD_PRODUCTOS";
        public const string ProductosListar = "ACC_PROD_LISTAR";
        public const string ProductosRegistrar = "ACC_PROD_REGISTRAR";
        public const string ProductosEditar = "ACC_PROD_EDITAR";
        public const string ProductosBaja = "ACC_PROD_BAJA";
        public const string ProductosEliminar = "ACC_PROD_ELIMINAR";

        // Usuarios
        public const string ModUsuarios = "MOD_USUARIOS";
        public const string UsuariosListar = "ACC_USUARIO_LISTAR";
        public const string UsuariosRegistrar = "ACC_USUARIO_REGISTRAR";
        public const string UsuariosEditar = "ACC_USUARIO_EDITAR";
        public const string UsuariosBaja = "ACC_USUARIO_BAJA";
        public const string UsuariosEliminar = "ACC_USUARIO_ELIMINAR";

        // Reportes
        public const string ModReportes = "MOD_REPORTES";

        // Configuración (Roles y Permisos)
        public const string ModConfiguracion = "MOD_CONFIGURACION";

        public static readonly IReadOnlyList<string> Todos =
        [
            ModVentas,
            VentasListar,
            VentasRegistrar,
            VentasEditar,
            VentasEliminar,
            VentasGenerar,
            VentasPagar,
            VentasAnular,
            ModCategorias,
            CategoriasListar,
            CategoriasRegistrar,
            CategoriasEditar,
            CategoriasBaja,
            CategoriasEliminar,
            ModProductos,
            ProductosListar,
            ProductosRegistrar,
            ProductosEditar,
            ProductosBaja,
            ProductosEliminar,
            ModUsuarios,
            UsuariosListar,
            UsuariosRegistrar,
            UsuariosEditar,
            UsuariosBaja,
            UsuariosEliminar,
            ModReportes,
            ModConfiguracion,
        ];
    }
}
