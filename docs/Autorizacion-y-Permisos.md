
# Autorización y permisos – Sistema de Gestión Documental

## 1. Objetivo

Definir las reglas de autorización que controlan el acceso a archivos y funciones administrativas del Sistema de Gestión Documental de ADMOSA.

La autorización se valida en el backend. La interfaz web presenta las opciones correspondientes al rol, pero no constituye el mecanismo de seguridad.

## 2. Roles

La plataforma utiliza cuatro roles funcionales:

- StandardUser
- AreaHead
- Manager
- Admin

Cada usuario tiene como máximo un rol, aplicado mediante una restricción de unicidad sobre `AspNetUserRoles.UserId`.

StandardUser y AreaHead deben estar asociados a un área. Manager puede administrar una o varias áreas mediante `UserManagedAreas`.

## 3. Matriz de permisos sobre archivos

| Operación | StandardUser | AreaHead | Manager | Admin |
|---|---|---|---|---|
| Ver archivos propios | Sí | Sí | Sí | Sí |
| Ver archivos de usuarios estándar de su área | No | Sí | Según áreas gestionadas | Sí |
| Ver archivos de jefes de área gestionadas | No | No | Sí | Sí |
| Ver archivos de otras áreas | No | No | No | Sí |
| Cargar archivos | Sí | Sí | Sí | Sí |
| Descargar archivos autorizados | Sí | Sí | Sí | Sí |
| Eliminar archivos propios | Sí | Sí | Sí | Sí |
| Eliminar archivos de otros usuarios | No | No | Dentro de áreas gestionadas | Sí |
| Consultar historial de auditoría | No | No | De sus áreas y propio | Completo |

## 4. Reglas por rol

### 4.1. StandardUser

- Consulta sus propios archivos.
- Puede cargar archivos.
- Puede descargar sus propios archivos.
- Puede eliminar sus propios archivos.
- No consulta el historial de auditoría.
- No accede a archivos de otros usuarios.

### 4.2. AreaHead

- Consulta sus propios archivos.
- Consulta archivos de usuarios StandardUser de su misma área.
- Puede cargar archivos.
- Puede descargar archivos dentro de su alcance.
- Solo puede eliminar sus propios archivos.
- No consulta el historial de auditoría.

### 4.3. Manager

- Consulta sus propios archivos.
- Consulta archivos de las áreas que tiene asignadas.
- Puede acceder a archivos de usuarios estándar y jefes de área de las áreas gestionadas.
- Puede cargar y descargar archivos.
- Puede eliminar archivos dentro de su alcance.
- Consulta su propio historial y el de usuarios de las áreas gestionadas.
- No accede a archivos de áreas que no administra.

### 4.4. Admin

- Consulta todos los archivos.
- Puede cargar, descargar y eliminar archivos.
- Consulta el historial completo.
- Administra usuarios y áreas.
- No puede desactivarse ni cambiar su propio rol mediante la administración de usuarios.

## 5. Implementación técnica

### 5.1. Reglas de roles

`UserRoleRules` centraliza los nombres de roles y reglas generales:

- Roles permitidos.
- Roles que requieren área.
- Roles con funciones administrativas.

### 5.2. Validación de acceso a archivos

`FileAccessService` implementa:

- `CanAccessFileAsync`
- `CanDeleteFileAsync`

Estas operaciones verifican el estado del usuario, su rol, la propiedad del archivo y las áreas gestionadas.

### 5.3. Servicio de archivos

`FileService` utiliza el servicio de acceso antes de permitir operaciones de descarga y eliminación.

El listado de archivos aplica filtros según el rol del usuario.

### 5.4. Controladores

Los controladores requieren autenticación y, cuando corresponde, roles específicos.

- `FilesController`: operaciones de archivos.
- `AdminController`: administración exclusiva de Admin.
- `AuditController`: consulta de auditoría para Admin y Manager.
- `AuthController`: inicio y cierre de sesión.

## 6. Autenticación y sesión

La autenticación se implementa mediante ASP.NET Core Identity y cookies.

Configuración de sesión:

- Cookie: `Admosa.Auth`.
- HttpOnly habilitado.
- Secure Always.
- SameSite Lax.
- Duración de ocho horas.
- Renovación deslizante habilitada.

El middleware `ActiveUserMiddleware` consulta el estado del usuario autenticado en cada solicitud protegida. Si el usuario está desactivado, se invalida su acceso y se responde con HTTP 401.

Los cambios de permisos se aplican en las solicitudes siguientes mediante la validación de los permisos actuales.

## 7. Matriz de endpoints

| Endpoint | Acceso |
|---|---|
| POST /api/auth/login | Público |
| POST /api/auth/logout | Autenticado |
| GET /api/auth/me | Autenticado |
| GET /api/files | Autenticado |
| POST /api/files | Autenticado |
| GET /api/files/{fileId}/download | Autenticado + permiso sobre archivo |
| DELETE /api/files/{fileId} | Autenticado + permiso de eliminación |
| GET /api/admin/users | Admin |
| POST /api/admin/users | Admin |
| PUT /api/admin/users/{userId} | Admin |
| PATCH /api/admin/users/{userId}/status | Admin |
| GET /api/admin/areas | Admin |
| POST /api/admin/areas | Admin |
| PUT /api/admin/areas/{areaId} | Admin |
| GET /api/audit | Admin o Manager |
| GET /api/health | Público |

## 8. Protección de archivos

- Los archivos se almacenan fuera del directorio público.
- No se exponen rutas físicas.
- La descarga se realiza mediante la API.
- El backend verifica permisos antes de entregar el contenido.
- Los archivos eliminados lógicamente no se incluyen en las consultas normales.
- Los identificadores UUID reducen la posibilidad de enumeración, pero no sustituyen la autorización.

## 9. Consideraciones

La autorización se implementa en el servidor y no depende de que la interfaz oculte botones o secciones.

Conocer un identificador de archivo o modificar una petición no debe permitir acceder a recursos fuera del alcance autorizado.

La matriz describe las reglas funcionales del Sistema de Gestión Documental de ADMOSA y debe utilizarse como referencia para las pruebas unitarias y de integración.
