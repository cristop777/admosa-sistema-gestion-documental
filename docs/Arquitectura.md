
# Arquitectura del Sistema de Gestión Documental

## 1. Objetivo

El Sistema de Gestión Documental es una aplicación web de ADMOSA para la gestión segura de archivos mediante autenticación, autorización basada en roles y áreas organizacionales, almacenamiento privado y auditoría de operaciones.

La arquitectura separa la interfaz web, la API, las reglas de aplicación, el dominio y la infraestructura de persistencia y almacenamiento.

## 2. Diagrama C4 – Contexto

```mermaid
flowchart TB
    User["Usuario del Sistema de Gestión Documental<br/>StandardUser / AreaHead / Manager / Admin"]
    System["Sistema de Gestión Documental<br/>Aplicación de ADMOSA"]
    DB[("PostgreSQL")]
    Storage[("Almacenamiento privado")]

    User -->|"Inicia sesión y gestiona archivos"| System
    System -->|"Metadatos, usuarios, roles y auditoría"| DB
    System -->|"Guarda y recupera archivos"| Storage
```

### Descripción

Los usuarios interactúan con el Sistema de Gestión Documental de ADMOSA mediante una interfaz web. La aplicación valida su identidad y permisos antes de permitir operaciones sobre archivos.

La información estructurada se conserva en PostgreSQL. El contenido de los archivos se almacena separadamente en un directorio privado, no expuesto directamente al navegador.

## 3. Diagrama C4 – Contenedores

```mermaid
flowchart TB
    Browser["Navegador web<br/>React 19 + Vite"]
    API["API REST<br/>ASP.NET Core .NET 10"]
    DB[("PostgreSQL 18")]
    Storage[("Sistema de archivos privado")]

    Browser -->|"HTTPS / solicitudes HTTP API"| API
    API -->|"Entity Framework Core + Npgsql"| DB
    API -->|"Servicio de almacenamiento"| Storage
```

### Responsabilidades

| Contenedor | Responsabilidad |
|---|---|
| Navegador web | Interfaz, navegación y presentación de información. |
| API REST | Autenticación, autorización, validación y exposición de operaciones. |
| PostgreSQL | Usuarios, roles, áreas, metadatos de archivos y auditoría. |
| Almacenamiento privado | Contenido físico de los archivos cargados. |

La API es el único componente que accede directamente a la base de datos y al almacenamiento privado.

## 4. Diagrama de componentes – Backend

```mermaid
flowchart TB
    subgraph API["Admosa.Api"]
        Controllers["Controllers<br/>Auth / Files / Admin / Audit / Health"]
        Middleware["ActiveUserMiddleware"]
    end

    subgraph Application["Admosa.Application"]
        Rules["UserRoleRules"]
        Contracts["Interfaces y contratos<br/>IFileService / IFileAccessService / IFileStorageService"]
    end

    subgraph Domain["Admosa.Domain"]
        Entities["Entidades<br/>Area / StoredFile / AuditLog / UserManagedArea"]
        Enums["Enumeraciones<br/>AuditAction"]
    end

    subgraph Infrastructure["Admosa.Infrastructure"]
        Identity["ASP.NET Core Identity"]
        Persistence["ApplicationDbContext<br/>Entity Framework Core"]
        FileService["FileService"]
        Access["FileAccessService"]
        StorageService["LocalFileStorageService"]
        AuditService["AuditLogService"]
    end

    Controllers --> Middleware
    Controllers --> Contracts
    Controllers --> Rules
    Contracts --> FileService
    Contracts --> Access
    Contracts --> StorageService
    FileService --> Access
    FileService --> StorageService
    FileService --> AuditService
    FileService --> Persistence
    Identity --> Persistence
    Persistence --> Entities
    Persistence --> Enums
```

### Responsabilidades por capa

#### Admosa.Api

- Expone los endpoints HTTP.
- Gestiona las solicitudes de autenticación.
- Aplica autorización mediante roles.
- Ejecuta middleware para validar el estado activo del usuario.
- Expone el estado de salud de la aplicación.

#### Admosa.Application

- Define contratos de servicios.
- Centraliza reglas generales de roles.
- Define las operaciones disponibles para la gestión de archivos.

#### Admosa.Domain

- Contiene las entidades principales del negocio.
- Define los tipos de eventos de auditoría.
- Representa áreas, archivos, auditoría y asignaciones de áreas.

#### Admosa.Infrastructure

- Implementa autenticación y gestión de identidad.
- Administra persistencia con Entity Framework Core.
- Implementa validación de acceso a archivos.
- Administra almacenamiento privado.
- Registra eventos de auditoría.

## 5. Persistencia y almacenamiento

Se utiliza PostgreSQL para conservar:

- Usuarios y roles.
- Áreas organizacionales.
- Asignaciones de áreas administradas por gerentes.
- Metadatos de archivos.
- Eventos de auditoría.

Los archivos físicos se conservan en almacenamiento privado administrado por `LocalFileStorageService`.

La API no entrega rutas físicas ni enlaces públicos directos. Las operaciones de descarga pasan por la API y requieren validación de permisos.

## 6. Decisiones arquitectónicas principales

1. Separar la API, aplicación, dominio e infraestructura para mantener responsabilidades claras.
2. Utilizar ASP.NET Core Identity para autenticación y administración de roles.
3. Utilizar PostgreSQL como base de datos relacional.
4. Mantener el contenido de los archivos fuera de la base de datos.
5. Centralizar las comprobaciones de acceso mediante `FileAccessService`.
6. Registrar las operaciones relevantes mediante auditoría.

## 7. Alcance

La arquitectura está dimensionada para cumplir los requisitos de la prueba técnica y permitir una ejecución reproducible en un ambiente de evaluación.

No se incorporan microservicios, colas de mensajería ni almacenamiento distribuido porque no son necesarios para el alcance actual.

## 8. Diagrama de despliegue

El siguiente diagrama representa la distribución lógica de los componentes del Sistema de Gestión Documental de ADMOSA en un ambiente de evaluación. No representa un proveedor de infraestructura específico.

```mermaid
flowchart TB
    User["Usuario"]
    Browser["Navegador web"]
    Frontend["Frontend React + Vite"]
    API["Servidor API<br/>ASP.NET Core .NET 10"]
    DB[("PostgreSQL 18")]
    Storage[("Almacenamiento privado")]

    User --> Browser
    Browser -->|"HTTPS"| Frontend
    Browser -->|"HTTPS / API"| API
    API -->|"Conexión de base de datos"| DB
    API -->|"Lectura y escritura controlada"| Storage
```

### Consideraciones de despliegue

- El navegador accede a la aplicación mediante HTTPS.
- La API es responsable de autenticar y autorizar las operaciones.
- PostgreSQL conserva los datos estructurados.
- El almacenamiento privado no está expuesto directamente a Internet.
- Las credenciales y cadenas de conexión se configuran mediante secretos o variables de entorno.
- El ambiente de evaluación debe permitir acceder a la aplicación desde Internet mediante HTTPS.

## 9. Diagrama de secuencia – Autenticación (Login)

El flujo describe la autenticación mediante ASP.NET Core Identity y la creación de una sesión mediante cookie.

```mermaid
sequenceDiagram
    actor Usuario
    participant Frontend
    participant API as AuthController
    participant Identity as ASP.NET Core Identity
    participant DB as PostgreSQL
    participant Audit as AuditLogService

    Usuario->>Frontend: Ingresa correo y contraseña
    Frontend->>API: POST /api/auth/login
    API->>Identity: PasswordSignInAsync()
    Identity->>DB: Verificar credenciales y estado de bloqueo
    DB-->>Identity: Resultado de autenticación

    alt Credenciales válidas
        Identity-->>API: Autenticación exitosa
        API->>Audit: Registrar LoginSuccess
        API-->>Frontend: Respuesta y cookie de sesión
        Frontend-->>Usuario: Acceso a la plataforma
    else Credenciales inválidas
        Identity-->>API: Autenticación fallida
        API->>Audit: Registrar LoginFailed
        API-->>Frontend: Respuesta de error
        Frontend-->>Usuario: Mostrar mensaje de acceso no válido
    end
```

## 10. Diagrama de secuencia – Descarga con autorización

La descarga se realiza a través de la API. El backend comprueba que el usuario esté activo y tenga permisos sobre el archivo antes de recuperar su contenido del almacenamiento privado.

```mermaid
sequenceDiagram
    actor Usuario
    participant Frontend
    participant API as FilesController
    participant Middleware as ActiveUserMiddleware
    participant Service as FileService
    participant Access as FileAccessService
    participant DB as PostgreSQL
    participant Storage as LocalFileStorageService
    participant Audit as AuditLogService

    Usuario->>Frontend: Solicita descargar archivo
    Frontend->>API: GET /api/files/{fileId}/download
    API->>Middleware: Validar usuario activo
    Middleware->>DB: Consultar estado del usuario

    alt Usuario activo y autenticado
        Middleware-->>API: Continuar solicitud
        API->>Service: DownloadAsync(fileId, userId)
        Service->>Access: CanAccessFileAsync()
        Access->>DB: Consultar rol, área y permisos
        DB-->>Access: Resultado de autorización

        alt Acceso permitido
            Access-->>Service: Permiso concedido
            Service->>Storage: GetAsync(storageKey)
            Storage-->>Service: Contenido del archivo
            Service->>Audit: Registrar FileDownloaded
            Service-->>API: Archivo y metadatos
            API-->>Frontend: Respuesta con archivo
            Frontend-->>Usuario: Descarga del archivo
        else Acceso denegado
            Access-->>Service: Permiso denegado
            Service->>Audit: Registrar AccessDenied
            Service-->>API: Archivo no disponible
            API-->>Frontend: Respuesta de acceso no disponible
            Frontend-->>Usuario: Mostrar mensaje de error
        end
    else Usuario inactivo
        Middleware-->>API: Rechazar solicitud
        API-->>Frontend: HTTP 401
        Frontend-->>Usuario: Solicitar autenticación
    end
```

## 11. Consideraciones de los flujos

- La autenticación se realiza en el backend mediante ASP.NET Core Identity.
- La sesión utiliza una cookie protegida.
- El middleware comprueba el estado activo del usuario en las solicitudes autenticadas.
- La autorización de archivos se centraliza en `FileAccessService`.
- Los accesos denegados y las descargas exitosas quedan registrados en auditoría.
- El contenido de los archivos se obtiene mediante el almacenamiento privado, sin exponer su ubicación física.