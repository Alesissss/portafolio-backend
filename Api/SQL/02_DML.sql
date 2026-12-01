-- 1. Insertar el rol de soporte/infraestructura (Superadmin)
INSERT INTO rol (nombre, estado) 
VALUES ('Superadmin', TRUE);

-- 2. Insertar el rol para el cliente/dueño del negocio
INSERT INTO rol (nombre, estado) 
VALUES ('Administrador', TRUE);

-- 3. Insertar el rol operativo
INSERT INTO rol (nombre, estado) 
VALUES ('Vendedor', TRUE);

-- Usuario superadmin
INSERT INTO usuario (
    id_rol, apellido_paterno, apellido_materno, nombres, correo, username, password_hash, estado, estado_registro
) 
SELECT 
    (SELECT id_rol FROM rol WHERE nombre = 'Superadmin' LIMIT 1),
    'Torres', 'Cabrejos', 'Jorge Alexis', 'alexistorrescabrejos@outlook.com', 'atorres', 
    crypt('AlexisD3v$', gen_salt('bf', 11)), 
    TRUE, TRUE
WHERE NOT EXISTS (
    SELECT 1 FROM usuario WHERE username = 'atorres' AND estado_registro = TRUE
);

-- Estados de venta (configuración)
INSERT INTO estado_venta (id_estado_venta, nombre, descripcion) VALUES
('BO', 'BORRADOR', 'Puede eliminarse y editarse.'),
('GEN', 'GENERADA', 'Solo puede ser anulada.'),
('PAG', 'PAGADA', 'Estado irreversible.'),
('AN', 'ANULADA', 'Estado irreversible');

-- Permisos (configuración)
INSERT INTO permiso (id_permiso, id_padre, nombre, descripcion, orden) VALUES
-- Permisos de ventas
('MOD_VENTAS', NULL, 'Módulo de Ventas', 'Acceso principal al módulo de ventas', 1),
('ACC_VENTAS_LISTAR', 'MOD_VENTAS', 'Listar Ventas', 'Ver historial y listado de ventas', 1),
('ACC_VENTAS_REGISTRAR', 'MOD_VENTAS', 'Registrar Venta', 'Registrar nuevas ventas (Borrador)', 2),
('ACC_VENTAS_EDITAR', 'MOD_VENTAS', 'Editar Venta', 'Editar ventas (Borrador)', 3),
('ACC_VENTAS_ELIMINAR', 'MOD_VENTAS', 'Eliminar Venta', 'Eliminar ventas (Borrador)', 4),
('ACC_VENTAS_GENERAR', 'MOD_VENTAS', 'Generar Venta', 'Generar ventas y actualizar stock (Borrador)', 5),
('ACC_VENTAS_PAGAR', 'MOD_VENTAS', 'Pagar Venta', 'Pagar ventas generadas y subir comprobante (Generada)', 6),
('ACC_VENTAS_ANULAR', 'MOD_VENTAS', 'Anular Venta', 'Cambiar estado de venta a anulada y revertir stock (Generada)', 7),

-- Permisos de categorias
('MOD_CATEGORIAS', NULL, 'Módulo de Categorías', 'Acceso a categorías de productos', 2),
('ACC_CAT_LISTAR', 'MOD_CATEGORIAS', 'Listar Categorías', 'Ver listado de categorías', 1),
('ACC_CAT_REGISTRAR', 'MOD_CATEGORIAS', 'Registrar Categoría', 'Registrar nuevas categorías', 2),
('ACC_CAT_EDITAR', 'MOD_CATEGORIAS', 'Editar Categoría', 'Modificar nombres o descripciones', 3),
('ACC_CAT_BAJA', 'MOD_CATEGORIAS', 'Dar de baja Categoría', 'Inhabilitar categorías', 4),
('ACC_CAT_ELIMINAR', 'MOD_CATEGORIAS', 'Eliminar Categoría', 'Eliminar categorías', 5),

-- Permisos de productos
('MOD_PRODUCTOS', NULL, 'Módulo de Productos', 'Acceso al catálogo de productos', 3),
('ACC_PROD_LISTAR', 'MOD_PRODUCTOS', 'Listar Productos', 'Ver catálogo y stock de productos', 1),
('ACC_PROD_REGISTRAR', 'MOD_PRODUCTOS', 'Registrar Producto', 'Registrar nuevos productos', 2),
('ACC_PROD_EDITAR', 'MOD_PRODUCTOS', 'Editar Producto', 'Modificar datos o precios de productos', 3),
('ACC_PROD_BAJA', 'MOD_PRODUCTOS', 'Dar de baja Producto', 'Inhabilitar productos del sistema', 4),
('ACC_PROD_ELIMINAR', 'MOD_PRODUCTOS', 'Eliminar Producto', 'Eliminar productos del sistema', 5),

-- Permisos de usuarios
('MOD_USUARIOS', NULL, 'Módulo de Usuarios', 'Acceso al listado de usuarios', 4),
('ACC_USUARIO_LISTAR', 'MOD_USUARIOS', 'Listar Usuario', 'Ver listado e información de usuarios', 1),
('ACC_USUARIO_REGISTRAR', 'MOD_USUARIOS', 'Registrar Usuario', 'Registrar nuevos usuarios', 2),
('ACC_USUARIO_EDITAR', 'MOD_USUARIOS', 'Editar Usuario', 'Modificar datos de usuarios', 3),
('ACC_USUARIO_BAJA', 'MOD_USUARIOS', 'Dar de baja Usuario', 'Inhabilitar usuarios del sistema', 4),
('ACC_USUARIO_ELIMINAR', 'MOD_USUARIOS', 'Eliminar Usuario', 'Eliminar usuarios del sistema', 5),

-- Permisos de reportes
('MOD_REPORTES', NULL, 'Módulo de Reportes', 'Dashboard y analíticas de negocio', 5),

-- Permisos de configuracion
('MOD_CONFIGURACION', NULL, 'Módulo de Configuración', 'Ajustes del sistema y control de accesos', 6)
ON CONFLICT (id_permiso) DO NOTHING;


-- Asignar absolutamente todos los permisos existentes al rol 'Superadmin'
INSERT INTO permiso_rol (id_permiso, id_rol)
SELECT p.id_permiso, r.id_rol
FROM permiso p, rol r
WHERE r.nombre = 'Superadmin'
ON CONFLICT (id_permiso, id_rol) DO NOTHING;

-- Asignar todos los permisos operativos y de gestión al rol 'Administrador' (sin Configuración)
INSERT INTO permiso_rol (id_permiso, id_rol)
SELECT p.id_permiso, r.id_rol
FROM permiso p, rol r
WHERE r.nombre = 'Administrador'
  AND p.id_permiso <> 'MOD_CONFIGURACION'
ON CONFLICT (id_permiso, id_rol) DO NOTHING;

-- Asignar permisos operativos de ventas al rol 'Vendedor' (sin Anular ni módulos administrativos)
INSERT INTO permiso_rol (id_permiso, id_rol)
SELECT p.id_permiso, r.id_rol
FROM permiso p, rol r
WHERE r.nombre = 'Vendedor'
  AND p.id_permiso IN (
      'MOD_VENTAS',
      'ACC_VENTAS_LISTAR',
      'ACC_VENTAS_REGISTRAR',
      'ACC_VENTAS_EDITAR',
      'ACC_VENTAS_ELIMINAR',
      'ACC_VENTAS_GENERAR',
      'ACC_VENTAS_PAGAR'
  )
ON CONFLICT (id_permiso, id_rol) DO NOTHING;