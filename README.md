# ADMOSA – Sistema de Gestión Documental

## 1. Descripción

El Sistema de Gestión Documental de ADMOSA es una aplicación web para la gestión segura de archivos, con control de acceso basado en roles y áreas organizacionales.

El sistema permite cargar, consultar, descargar y eliminar archivos, administrar usuarios y áreas, y consultar un historial de auditoría según los permisos de cada rol.

Este repositorio contiene el desarrollo del Sistema de Gestión Documental de ADMOSA y corresponde a una prueba técnica de arquitectura y desarrollo de sistemas.

## 2. Tecnologías

| Componente | Tecnología |
|---|---|
| Backend | ASP.NET Core .NET 10 |
| Frontend | React 19 + Vite |
| Base de datos | PostgreSQL 18 |
| ORM | Entity Framework Core |
| Autenticación | ASP.NET Core Identity |
| Almacenamiento | Sistema de archivos privado |
| Contenedores | Docker Compose |
| Pruebas | xUnit |
| Control de versiones | Git |

## 3. Arquitectura del proyecto

```text
ADMOSA/
├── database/
├── docs/
├── src/
│   ├── Admosa.Api/
│   ├── Admosa.Application/
│   ├── Admosa.Domain/
│   ├── Admosa.Infrastructure/
│   └── admosa-web/
├── tests/
│   ├── Admosa.UnitTests/
│   └── Admosa.IntegrationTests/
├── docker-compose.yml
├── .env.example
├── .gitignore
└── Admosa.slnx
```

Responsabilidades principales:

- **Domain:** entidades y reglas del dominio.
- **Application:** contratos y reglas de aplicación.
- **Infrastructure:** persistencia, identidad, auditoría y almacenamiento.
- **API:** endpoints HTTP, autenticación y middleware.
- **admosa-web:** interfaz web React.
- **tests:** pruebas unitarias y de integración.

## 4. Requisitos previos

Instalar las siguientes herramientas:

- .NET SDK 10.
- Node.js y npm.
- Docker Desktop.
- Git.

## 5. Configuración local

### 5.1. Variables de entorno

Crear el archivo `.env` a partir de la plantilla:

```powershell
Copy-Item .env.example .env
```

Editar `.env` y establecer una contraseña local para PostgreSQL.

No compartir ni versionar este archivo.

### 5.2. Iniciar PostgreSQL

Desde la raíz del repositorio:

```powershell
docker compose up -d
```

Verificar el contenedor:

```powershell
docker compose ps
```

### 5.3. Configurar la conexión de la API

Configurar la cadena de conexión mediante User Secrets:

```powershell
dotnet user-secrets init --project .\src\Admosa.Api
```

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=admosa_db;Username=admosa_user;Password=CAMBIAR_PASSWORD" --project .\src\Admosa.Api
```

Sustituir `CAMBIAR_PASSWORD` por el valor definido en `.env`.

### 5.4. Configurar usuarios de prueba

El seeder crea los roles, áreas y usuarios iniciales cuando la API se ejecuta en entorno Development.

Las contraseñas se configuran mediante User Secrets. Se deben establecer las claves `Seed:Passwords:Admin`, `Seed:Passwords:Manager`, `Seed:Passwords:AreaHead`, `Seed:Passwords:OperationsUser` y `Seed:Passwords:TechnologyUser` con contraseñas que cumplan la política de Identity.

No almacenar contraseñas reales en el repositorio.

## 6. Migraciones de base de datos

Aplicar las migraciones existentes:

```powershell
dotnet ef database update --project .\src\Admosa.Infrastructure --startup-project .\src\Admosa.Api
```

Este comando requiere la herramienta `dotnet-ef` compatible con la versión de Entity Framework Core del proyecto.

## 7. Ejecución del backend

Desde la raíz:

```powershell
dotnet run --project .\src\Admosa.Api
```

La API utiliza HTTPS en el puerto local 7068.

Comprobar el estado:

```text
https://localhost:7068/api/health
```

El endpoint verifica la conexión con PostgreSQL y el almacenamiento privado.

## 8. Ejecución del frontend

Abrir otra terminal:

```powershell
cd .\src\admosa-web
npm install
npm run dev
```

Abrir en el navegador:

```text
http://localhost:5173
```

Vite redirige las solicitudes `/api` hacia la API local configurada en `vite.config.js`.

## 9. Pruebas

Desde la raíz del repositorio:

```powershell
dotnet test .\Admosa.slnx
```

Compilar la solución:

```powershell
dotnet build .\Admosa.slnx
```

Compilar el frontend:

```powershell
cd .\src\admosa-web
npm run build
```

Ejecutar análisis estático del frontend:

```powershell
npm run lint
```

## 10. Seguridad

La solución contempla:

- Autenticación mediante ASP.NET Core Identity.
- Autorización por roles y áreas.
- Validación de permisos en el backend.
- Almacenamiento privado de archivos.
- Validación de extensión, contenido y tamaño.
- Límite de carga de 20 MB.
- Eliminación lógica de archivos.
- Registro de eventos de auditoría.
- Limitación de intentos de inicio de sesión.
- Invalidación de acceso para usuarios desactivados.
- Secretos fuera del repositorio mediante User Secrets y variables de entorno.

## 11. Roles

| Rol | Alcance |
|---|---|
| StandardUser | Archivos propios |
| AreaHead | Archivos propios y de usuarios estándar de su área |
| Manager | Archivos propios y de las áreas que administra |
| Admin | Administración global de usuarios, áreas, archivos y auditoría |

## 12. Almacenamiento

Los archivos se almacenan fuera del directorio público de la aplicación, utilizando almacenamiento privado controlado por el backend.

La base de datos conserva los metadatos y referencias de almacenamiento. Las descargas se realizan mediante la API, previa validación de permisos.

## 13. Estado del despliegue

La configuración descrita en este documento corresponde al entorno local de desarrollo.

La dirección del ambiente de evaluación se incorporará cuando el despliegue HTTPS esté configurado y validado.

## 14. Consideraciones

- Utilizar exclusivamente datos ficticios para las pruebas.
- No versionar archivos `.env`, contraseñas, cookies ni documentos privados.
- No utilizar el almacenamiento local de desarrollo como almacenamiento de producción.
- Las credenciales de demostración deben compartirse por un canal separado del repositorio.
