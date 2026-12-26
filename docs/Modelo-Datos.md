
# Modelo de datos – Sistema de Gestión Documental

## 1. Objetivo

Este documento describe el modelo relacional utilizado por el Sistema de Gestión Documental de ADMOSA, incluyendo las entidades principales, sus atributos, relaciones, restricciones e índices.

La persistencia se implementa mediante PostgreSQL y Entity Framework Core, utilizando ASP.NET Core Identity para la administración de usuarios, credenciales y roles.

## 2. Diagrama entidad-relación (ERD)

```mermaid
erDiagram
    Areas ||--o{ AspNetUsers : "asigna"
    Areas ||--o{ StoredFiles : "clasifica"
    AspNetUsers ||--o{ StoredFiles : "es propietario"
    AspNetUsers ||--o{ StoredFiles : "elimina"
    AspNetUsers ||--o{ UserManagedAreas : "administra"
    Areas ||--o{ UserManagedAreas : "es administrada"
    AspNetUsers ||--o| AspNetUserRoles : "tiene como máximo un rol"
    AspNetRoles ||--o{ AspNetUserRoles : "asignado a"

    Areas {
        uuid Id PK
        varchar Name UK
        varchar Description
        boolean IsActive
        timestamptz CreatedAt
    }

    AspNetUsers {
        uuid Id PK
        varchar FullName
        uuid AreaId FK
        boolean IsActive
        timestamptz CreatedAt
        timestamptz UpdatedAt
        varchar UserName
        varchar Email
        text PasswordHash
    }

    AspNetRoles {
        uuid Id PK
        varchar Name
        varchar NormalizedName UK
        text Description
    }

    AspNetUserRoles {
        uuid UserId PK,FK
        uuid RoleId PK,FK
    }

    UserManagedAreas {
        uuid UserId PK,FK
        uuid AreaId PK,FK
        timestamptz AssignedAt
    }

    StoredFiles {
        uuid Id PK
        uuid OwnerUserId FK
        uuid AreaId FK
        varchar OwnerNameSnapshot
        varchar OriginalName
        varchar StorageKey UK
        varchar ContentType
        bigint SizeBytes
        varchar ChecksumSha256
        boolean IsDeleted
        uuid DeletedByUserId FK
        varchar DeletedByNameSnapshot
        timestamptz DeletedAt
        timestamptz UploadedAt
    }

    AuditLogs {
        uuid Id PK
        uuid ActorUserId
        uuid FileId
        varchar ActorNameSnapshot
        varchar FileNameSnapshot
        varchar Action
        varchar SourceIp
        timestamptz OccurredAt
    }
```

**Nota:** `AuditLogs.ActorUserId` y `AuditLogs.FileId` no tienen claves foráneas. Son referencias históricas y pueden conservar valores aunque el usuario o archivo relacionado deje de existir.

## 3. Entidades principales

### 3.1. Areas

Representa las áreas organizacionales.

| Campo | Tipo | Descripción |
|---|---|---|
| Id | UUID | Identificador principal. |
| Name | varchar(150) | Nombre único del área. |
| Description | varchar(500) | Descripción opcional. |
| IsActive | boolean | Estado del área. |
| CreatedAt | timestamptz | Fecha de creación. |

Restricciones:
- Clave primaria: `Id`.
- Índice único: `Name`.

### 3.2. AspNetUsers

Tabla de usuarios administrada por ASP.NET Core Identity, extendida con información propia del Sistema de Gestión Documental.

| Campo | Tipo | Descripción |
|---|---|---|
| Id | UUID | Identificador del usuario. |
| FullName | varchar(256) | Nombre completo. |
| AreaId | UUID | Área asociada, opcional según rol. |
| IsActive | boolean | Estado del usuario. |
| CreatedAt | timestamptz | Fecha de creación. |
| UpdatedAt | timestamptz | Última actualización. |
| UserName | varchar(256) | Nombre de usuario Identity. |
| Email | varchar(256) | Correo electrónico. |
| PasswordHash | text | Hash de contraseña. |

Relación:
- `AreaId` referencia `Areas.Id`.
- La eliminación de un área relacionada está restringida.

La asignación de rol se conserva en `AspNetUserRoles`. Se aplica un índice único sobre `UserId` para permitir como máximo un rol por usuario.

### 3.3. AspNetRoles

Contiene los roles de la aplicación administrados por Identity.

Roles funcionales:

- StandardUser
- AreaHead
- Manager
- Admin

### 3.4. UserManagedAreas

Tabla intermedia que representa las áreas administradas por cada gerente.

| Campo | Tipo | Descripción |
|---|---|---|
| UserId | UUID | Usuario gerente. |
| AreaId | UUID | Área administrada. |
| AssignedAt | timestamptz | Fecha de asignación. |

Restricciones:
- Clave primaria compuesta: `UserId`, `AreaId`.
- `UserId` referencia `AspNetUsers.Id`.
- `AreaId` referencia `Areas.Id`.
- Índice sobre `AreaId`.

Permite que un gerente administre varias áreas y que un área tenga varios gerentes.

### 3.5. StoredFiles

Conserva los metadatos de los archivos y su información de almacenamiento.

| Campo | Tipo | Descripción |
|---|---|---|
| Id | UUID | Identificador del archivo. |
| OwnerUserId | UUID | Propietario actual asociado. |
| AreaId | UUID | Área registrada al cargar el archivo. |
| OwnerNameSnapshot | varchar(256) | Nombre del propietario al cargar. |
| OriginalName | varchar(255) | Nombre original del archivo. |
| StorageKey | varchar(500) | Identificador interno del almacenamiento. |
| ContentType | varchar(150) | Tipo de contenido validado. |
| SizeBytes | bigint | Tamaño del archivo. |
| ChecksumSha256 | varchar(64) | Huella SHA-256. |
| IsDeleted | boolean | Indicador de eliminación lógica. |
| DeletedByUserId | UUID | Usuario que eliminó el archivo. |
| DeletedByNameSnapshot | varchar(256) | Nombre del responsable de eliminación. |
| DeletedAt | timestamptz | Fecha de eliminación. |
| UploadedAt | timestamptz | Fecha de carga. |

Relaciones:
- `OwnerUserId` referencia `AspNetUsers.Id`, con `SetNull`.
- `DeletedByUserId` referencia `AspNetUsers.Id`, con `SetNull`.
- `AreaId` referencia `Areas.Id`, con eliminación restringida.

Índices:
- `StorageKey`: único.
- `AreaId` y `UploadedAt`.
- `OwnerUserId` y `UploadedAt`.

El campo `AreaId` conserva el área asociada al archivo al momento de la carga, independientemente de cambios posteriores en el área del propietario.

La eliminación de archivos se realiza mediante eliminación lógica.

### 3.6. AuditLogs

Conserva el historial de operaciones de la plataforma.

| Campo | Tipo | Descripción |
|---|---|---|
| Id | UUID | Identificador del evento. |
| ActorUserId | UUID | Identificador histórico del actor. |
| FileId | UUID | Identificador histórico del archivo, cuando aplica. |
| ActorNameSnapshot | varchar(256) | Nombre del actor al registrar el evento. |
| FileNameSnapshot | varchar(255) | Nombre del archivo al registrar el evento. |
| Action | varchar(50) | Tipo de evento. |
| SourceIp | varchar(45) | Dirección IP de origen. |
| OccurredAt | timestamptz | Fecha y hora del evento. |

Tipos de eventos:

- LoginSuccess
- LoginFailed
- Logout
- FileUploaded
- FileDownloaded
- FileDeleted
- AccessDenied

Índices:
- `OccurredAt`.
- `Action`.
- `ActorUserId` y `OccurredAt`.
- `FileId`.

**Integridad histórica:** `ActorUserId` y `FileId` no poseen claves foráneas. Se conservan como referencias históricas para que la eliminación de usuarios o archivos no elimine ni invalide los registros de auditoría.

La aplicación impide modificaciones y eliminaciones de registros de auditoría mediante las operaciones `SaveChanges` del contexto.

## 4. Tablas de ASP.NET Core Identity

Además de las tablas descritas, se utilizan las tablas estándar de Identity:

- `AspNetRoleClaims`
- `AspNetUserClaims`
- `AspNetUserLogins`
- `AspNetUserTokens`

Estas tablas permiten administrar claims, proveedores externos y tokens de identidad.

## 5. Reglas de integridad

| Regla | Implementación |
|---|---|
| Identificadores no secuenciales | UUID. |
| Nombre de área único | Índice único en Areas.Name. |
| Un rol como máximo por usuario | Índice único en AspNetUserRoles.UserId. |
| Unicidad de almacenamiento | Índice único en StoredFiles.StorageKey. |
| Relación usuario-área | Clave foránea con restricción de eliminación. |
| Relación archivo-área | Clave foránea con restricción de eliminación. |
| Auditoría independiente | Sin claves foráneas hacia usuarios y archivos. |
| Eliminación lógica de archivos | IsDeleted, DeletedAt y DeletedByUserId. |

## 6. Migraciones

Las migraciones versionadas se encuentran en:

`src/Admosa.Infrastructure/Persistence/Migrations`

Migraciones actuales:

1. `20261225173440_InitialCreate`: creación inicial de tablas, claves, relaciones e índices.
2. `20261226005647_AuditLogsWithoutForeignKeys`: eliminación de las claves foráneas de auditoría hacia usuarios y archivos.

El modelo actual se refleja en `ApplicationDbContextModelSnapshot.cs`.

## 7. Consideraciones de almacenamiento

El contenido físico de los archivos no se almacena en PostgreSQL.

PostgreSQL conserva los metadatos y la clave interna de almacenamiento. El contenido se administra mediante `LocalFileStorageService` en un directorio privado.

La API controla las operaciones de carga, descarga y eliminación.
