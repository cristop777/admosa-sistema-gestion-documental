# Modelo de amenazas (Threat Model)

## 1. Objetivo y alcance

Este documento identifica las principales amenazas de seguridad del Sistema de Gestión Documental de ADMOSA, una aplicación web para la gestión de archivos con controles de acceso por usuario, rol y área.

El análisis se enfoca en los riesgos relacionados con autenticación, autorización, sesiones y almacenamiento de archivos.

## 2. Activos que se deben proteger

- Archivos cargados por los usuarios.
- Credenciales de acceso.
- Sesiones autenticadas.
- Información de usuarios y áreas.
- Historial de auditoría.
- Configuración y secretos de conexión.
- Integridad de los permisos y relaciones entre usuarios y áreas.

## 3. Actores de amenaza

- Usuario autenticado que intenta acceder a información fuera de sus permisos.
- Atacante externo que intenta obtener acceso mediante credenciales o sesiones comprometidas.
- Usuario que intenta cargar archivos manipulados o potencialmente maliciosos.

## 4. Amenazas y mitigaciones

### 4.1 Acceso a archivos ajenos (IDOR)

**Amenaza**

Un usuario manipula el identificador de un archivo en una petición HTTP para intentar consultar, descargar o eliminar archivos que pertenecen a otro usuario o área.

**Impacto**

- Exposición de información confidencial.
- Eliminación no autorizada de archivos.
- Incumplimiento de las reglas de acceso por rol y área.

**Mitigaciones implementadas**

- La autorización se valida en el backend.
- Los permisos se centralizan en `FileAccessService`.
- Las operaciones de descarga y eliminación verifican los permisos antes de ejecutarse.
- Los archivos eliminados no se muestran como disponibles.
- Los identificadores utilizan GUID.
- Los archivos se descargan mediante la API, sin exponer rutas físicas ni enlaces directos al almacenamiento.
- Los accesos denegados se registran en auditoría.

### 4.2 Robo o secuestro de sesión

**Amenaza**

Un atacante obtiene o intenta reutilizar la cookie de autenticación de un usuario legítimo para acceder a la plataforma.

**Impacto**

- Acceso no autorizado a archivos.
- Suplantación de identidad.
- Ejecución de operaciones con los permisos del usuario afectado.

**Mitigaciones implementadas**

- Autenticación mediante ASP.NET Core Identity.
- Cookie configurada con `HttpOnly`, `Secure` y `SameSite`.
- Tiempo de expiración de sesión de ocho horas.
- Cierre de sesión mediante invalidación de la cookie.
- Bloqueo de cuentas después de intentos fallidos de autenticación.
- Limitación de solicitudes al endpoint de login.
- Verificación del estado activo del usuario en cada petición autenticada.

### 4.3 Carga de archivos maliciosos

**Amenaza**

Un usuario intenta cargar archivos con extensiones no permitidas, contenido manipulado o tamaños superiores al límite establecido.

**Impacto**

- Almacenamiento de contenido no permitido.
- Consumo excesivo de recursos.
- Posible exposición a contenido peligroso si posteriormente se procesa o distribuye.

**Mitigaciones implementadas**

- Límite máximo de 20 MB.
- Lista de extensiones permitidas.
- Validación del contenido en el servidor mediante `FileContentValidator`.
- El tipo MIME se determina en el servidor y no se confía en el valor enviado por el cliente.
- Nombres físicos de almacenamiento generados mediante GUID.
- Almacenamiento privado fuera de `wwwroot`.
- Descarga controlada mediante la API.

## 5. Controles transversales

| Control | Implementación |
|---|---|
| Validación de permisos | Backend y FileAccessService |
| Autenticación | ASP.NET Core Identity |
| Protección de sesión | Cookie segura y middleware de usuario activo |
| Protección contra fuerza bruta | Bloqueo de Identity y rate limiting |
| Validación de archivos | Extensión, tamaño y contenido |
| Almacenamiento | Directorio privado |
| Auditoría | Registro de acciones y accesos denegados |
| Cabeceras HTTP | Protección contra MIME sniffing, framing y restricciones de permisos |
| Trazabilidad | Request ID y logs estructurados |

## 6. Riesgos residuales y consideraciones

- La validación del contenido reduce riesgos, pero no equivale a un análisis antivirus especializado.
- El almacenamiento local requiere protección del sistema operativo y controles de acceso al directorio.
- La protección de cookies depende también del uso de HTTPS en el ambiente de evaluación.
- Los secretos deben mantenerse fuera del repositorio y configurarse mediante variables de entorno o almacenamiento seguro.
- Para un ambiente productivo se recomienda evaluar análisis antivirus, monitoreo de seguridad y políticas formales de retención.

## 7. Conclusión

La solución incorpora controles en autenticación, autorización, almacenamiento y auditoría para reducir los riesgos principales identificados.

Las validaciones se ejecutan en el servidor para evitar depender exclusivamente de las restricciones de la interfaz web. Los riesgos residuales se documentan como consideraciones para una futura evolución del sistema.