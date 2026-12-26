
# Architecture Decision Records (ADR)

Proyecto: ADMOSA – Sistema de Gestión Documental

## ADR-001 – Selección de tecnologías principales

**Estado:** Aceptado.

### Contexto

Se requiere desarrollar una plataforma web de gestión segura de archivos, con autenticación, autorización por roles, persistencia relacional y una interfaz web.

La solución debe ser demostrable, mantenible y proporcional al alcance de la prueba técnica.

### Opciones consideradas

1. ASP.NET Core con React y PostgreSQL.
2. Node.js con React y PostgreSQL.
3. ASP.NET Core con una interfaz server-side.

### Decisión

Utilizar:

- ASP.NET Core .NET 10 para el backend.
- React 19 y Vite para el frontend.
- PostgreSQL 18 para persistencia.
- Entity Framework Core como ORM.

### Consecuencias

**Positivas:**

- Separación clara entre frontend y backend.
- Tipado y estructura en el backend.
- Persistencia relacional.
- Migraciones versionadas.
- Tecnologías adecuadas para la solución solicitada.

**Negativas:**

- Se mantienen dos proyectos tecnológicos principales.
- Se requiere administrar la comunicación entre frontend y API.

---

## ADR-002 – Almacenamiento privado de archivos

**Estado:** Aceptado.

### Contexto

Los archivos deben estar protegidos y no deben exponerse mediante rutas físicas o URL públicas directas.

### Opciones consideradas

1. Guardar los archivos directamente en PostgreSQL.
2. Utilizar un directorio privado administrado por el backend.
3. Utilizar un servicio de almacenamiento de objetos en la nube.

### Decisión

Utilizar almacenamiento privado mediante `LocalFileStorageService`.

Los metadatos permanecen en PostgreSQL y el contenido físico se conserva fuera del directorio público de la aplicación.

### Consecuencias

**Positivas:**

- Separación entre metadatos y contenido.
- Descarga controlada por la API.
- Implementación sencilla para el ambiente de evaluación.
- No requiere contratar almacenamiento externo.

**Negativas:**

- La disponibilidad depende del almacenamiento local.
- La solución requiere una estrategia de respaldo coordinado entre archivos y base de datos.
- No proporciona escalabilidad distribuida por sí sola.

---

## ADR-003 – Autenticación y administración de sesiones

**Estado:** Aceptado.

### Contexto

La plataforma necesita autenticar usuarios y controlar sus sesiones, con protección frente a intentos repetidos de acceso y desactivación de cuentas.

### Opciones consideradas

1. Implementar autenticación y emisión de tokens manualmente.
2. Utilizar ASP.NET Core Identity con cookies.
3. Integrar un proveedor externo de identidad.

### Decisión

Utilizar ASP.NET Core Identity con autenticación basada en cookies.

Configuración implementada:

- Cookie HttpOnly.
- Secure Always.
- SameSite Lax.
- Duración de ocho horas.
- Renovación deslizante.
- Bloqueo de cuenta después de intentos fallidos.
- Rate limiting en el endpoint de login.
- Validación del estado activo mediante middleware.

### Consecuencias

**Positivas:**

- Se aprovechan mecanismos integrados del framework.
- Se evita implementar manualmente el manejo de contraseñas.
- Se centraliza la administración de usuarios y roles.
- Los usuarios desactivados pierden acceso en solicitudes posteriores.

**Negativas:**

- La autenticación depende del mecanismo de cookies del servidor.
- El frontend debe realizar solicitudes compatibles con el manejo de cookies.

---

## ADR-004 – Modelo de autorización por roles y áreas

**Estado:** Aceptado.

### Contexto

Los usuarios tienen diferentes niveles de acceso y pertenecen a áreas organizacionales. Los gerentes pueden administrar varias áreas.

La autorización debe ejecutarse en el backend y no depender de controles visuales del frontend.

### Opciones consideradas

1. Controlar permisos exclusivamente en la interfaz.
2. Implementar verificaciones distribuidas en cada controlador.
3. Centralizar las reglas mediante servicios de autorización y acceso a archivos.

### Decisión

Utilizar cuatro roles funcionales y centralizar las reglas de acceso a archivos en `FileAccessService`.

Los permisos se validan mediante:

- Rol del usuario.
- Estado activo.
- Propiedad del archivo.
- Área del archivo.
- Áreas asignadas al gerente.
- Tipo de operación solicitada.

### Consecuencias

**Positivas:**

- Reglas consistentes entre operaciones.
- Menor dependencia de la interfaz.
- Posibilidad de probar permisos por rol.
- Protección frente a modificaciones de identificadores y solicitudes.

**Negativas:**

- Las reglas de acceso requieren mantenimiento cuando cambian los roles o el alcance funcional.
- Las consultas deben aplicar correctamente los filtros de autorización.

---

## ADR-005 – Estrategia de despliegue y ejecución

**Estado:** Aceptado para el alcance de la prueba técnica.

### Contexto

La solución debe poder ejecutarse de forma reproducible y demostrar su funcionamiento en un ambiente de evaluación.

No se requiere una infraestructura empresarial de producción para demostrar el alcance solicitado.

### Opciones consideradas

1. Desplegar todos los componentes en infraestructura empresarial distribuida.
2. Ejecutar localmente todos los componentes sin contenedores.
3. Utilizar Docker Compose para la base de datos y ejecutar API y frontend durante desarrollo, preparando un ambiente HTTPS de evaluación.

### Decisión

Utilizar Docker Compose para PostgreSQL y mantener la API y el frontend como aplicaciones independientes durante desarrollo.

El despliegue de evaluación debe proporcionar acceso HTTPS y mantener el almacenamiento privado disponible para la API.

### Consecuencias

**Positivas:**

- Configuración local reproducible.
- Menor complejidad operativa.
- Separación de componentes.
- Posibilidad de demostrar la solución sin infraestructura sobredimensionada.

**Negativas:**

- El ambiente de evaluación requiere configuración adicional de publicación, HTTPS y persistencia.
- El almacenamiento local requiere respaldo y protección del volumen correspondiente.

---

## Resumen de decisiones

| ADR | Decisión | Estado |
|---|---|---|
| ADR-001 | Tecnologías principales | Aceptado |
| ADR-002 | Almacenamiento privado | Aceptado |
| ADR-003 | Autenticación y sesiones | Aceptado |
| ADR-004 | Autorización por roles y áreas | Aceptado |
| ADR-005 | Despliegue y ejecución | Aceptado para la prueba |