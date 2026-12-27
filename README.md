# ADMOSA – Plataforma de gestión segura de archivos

## 1. Descripción

ADMOSA es una aplicación web para la gestión segura de archivos, con control de acceso basado en roles y áreas organizacionales.

Permite iniciar y cerrar sesión, cargar, consultar, buscar, descargar y eliminar archivos de forma lógica, consultar auditoría según permisos y administrar usuarios y áreas mediante el rol administrador.

Este repositorio corresponde a una prueba técnica de arquitectura, coordinación y desarrollo de sistemas.

## 2. Estado del proyecto

| Componente | Estado conocido |
|---|---|
| Backend | ASP.NET Core .NET 10; compilación validada |
| Frontend | React 19 + Vite; build de producción validado |
| Base de datos | PostgreSQL 18 administrado en Neon |
| Almacenamiento desplegado | Supabase Storage, bucket privado |
| Almacenamiento local | Proveedor local disponible para desarrollo |
| Migraciones | Migraciones EF Core versionadas |
| Pruebas | Pruebas unitarias e integración implementadas; ejecutar `dotnet test` para verificar el estado actual |
| Contenedores | Dockerfile de API validado mediante build local |
| Despliegue | API y frontend desplegados en Render; endpoint de salud validado previamente |

**Ambiente de evaluación:**
- Frontend: https://admosa-web.onrender.com
- API: https://admosa-api.onrender.com
- Health check: https://admosa-api.onrender.com/api/health

El ambiente es de evaluación técnica. No representa una plataforma productiva de alta disponibilidad ni ofrece un SLA. No cargar información personal ni documentos reales.

## 3. Tecnologías

| Componente | Tecnología |
|---|---|
| Backend | ASP.NET Core .NET 10 |
| Frontend | React 19 + Vite |
| Base de datos | PostgreSQL 18 |
| ORM | Entity Framework Core |
| Autenticación | ASP.NET Core Identity con cookie segura |
| Almacenamiento de archivos | Supabase Storage privado en evaluación; proveedor local para desarrollo |
| Contenedores | Docker |
| Pruebas | xUnit |
| Control de versiones | Git y GitHub |
| API / salud | ASP.NET Core Web API; endpoint `/api/health` |

## 4. Estructura del repositorio

```text
ADMOSA/
├── database/
├── docs/
├── Documentacion_Tecnica/
│   ├── ADMOSA_Manual_Tecnico_v1_3.pdf
│   ├── ADMOSA_Manual_Usuario_v1.pdf
│   ├── ADMOSA_Plan_Coordinacion_v1_1.pdf
│   ├── ADMOSA_Backlog_y_Seguimiento_v1_1.xlsx
│   └── Usuarios.xlsx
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
- **Infrastructure:** persistencia, Identity, auditoría y proveedores de almacenamiento.
- **API:** endpoints HTTP, autenticación, autorización y middleware.
- **admosa-web:** interfaz web React.
- **tests:** pruebas unitarias y de integración.
- **docs:** arquitectura, modelo de datos, permisos, amenazas, decisiones y operación.
- **Documentacion_Tecnica:** manuales, plan de coordinación, backlog y cuentas de prueba para la evaluación.

## 5. Requisitos previos

Instalar:

- .NET SDK 10.
- Node.js y npm.
- Docker Desktop.
- Git.
- Acceso al repositorio.

## 6. Configuración local

### 6.1. Preparar variables de entorno

Desde la raíz del repositorio:

```powershell
Copy-Item .env.example .env
```

Editar `.env` y establecer una contraseña local para PostgreSQL. No compartir ni versionar este archivo.

### 6.2. Iniciar PostgreSQL

```powershell
docker compose up -d
docker compose ps
```

Confirmar que el servicio de base de datos esté en ejecución.

### 6.3. Configurar User Secrets para la API

Inicializar User Secrets:

```powershell
dotnet user-secrets init --project .\src\Admosa.Api
```

Configurar la cadena de conexión local. Sustituir el marcador por los valores locales definidos para PostgreSQL:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=admosa_db;Username=admosa_user;Password=[PASSWORD_LOCAL]" --project .\src\Admosa.Api
```

En entorno `Development`, configurar también las contraseñas de las cuentas de prueba mediante las claves `Seed:Passwords:*` que consume el seeder. Usar contraseñas ficticias y no incluirlas en Git ni en este documento.

### 6.4. Configurar proveedor de almacenamiento

Para desarrollo local, seleccionar el proveedor `Local` mediante configuración de usuario/entorno y establecer la ruta privada local requerida por la aplicación.

Para el entorno desplegado se utiliza `Supabase`. Configurar los siguientes nombres de variables en el entorno correspondiente:

| Variable | Uso |
|---|---|
| `Storage__Provider` | `Local` o `Supabase` |
| `Storage__SupabaseUrl` | URL del proyecto Supabase |
| `Storage__SupabaseBucket` | Nombre del bucket privado |
| `Storage__SupabaseSecretKey` | Clave secreta del proveedor; nunca publicar |
| `ConnectionStrings__DefaultConnection` | Cadena PostgreSQL |
| `ASPNETCORE_ENVIRONMENT` | Entorno de ejecución |

Los valores sensibles se deben almacenar en User Secrets o en la configuración segura del proveedor de despliegue. Nunca guardar claves reales, contraseñas ni cadenas de conexión en el repositorio, capturas o documentación.

## 7. Migraciones de base de datos

Aplicar las migraciones existentes:

```powershell
dotnet ef database update --project .\src\Admosa.Infrastructure --startup-project .\src\Admosa.Api
```

El comando requiere una versión compatible de `dotnet-ef` con Entity Framework Core utilizado por la solución.

## 8. Ejecución del backend

Desde la raíz del repositorio:

```powershell
dotnet run --project .\src\Admosa.Api
```

Comprobar el estado de la API:

```text
https://localhost:7068/api/health
```

El endpoint comprueba las dependencias configuradas de base de datos y almacenamiento. Aceptar el certificado HTTPS de desarrollo si el entorno local lo solicita.

## 9. Ejecución del frontend

Abrir otra terminal:

```powershell
cd .\src\admosa-web
npm install
npm run dev
```

Abrir:

```text
http://localhost:5173
```

Vite redirige las solicitudes `/api` hacia la API local según `vite.config.js`.

## 10. Compilación y pruebas

Desde la raíz:

```powershell
dotnet restore .\Admosa.slnx
dotnet build .\Admosa.slnx
dotnet test .\Admosa.slnx
```

Para el frontend:

```powershell
cd .\src\admosa-web
npm run build
npm run lint
```

El resultado de las pruebas y del análisis estático debe revisarse en cada cambio. No considerar una advertencia como aprobada sin verificar su impacto y el criterio de CI configurado.

## 11. Roles y alcance funcional

| Rol | Alcance principal |
|---|---|
| `StandardUser` | Gestiona sus propios archivos |
| `AreaHead` | Consulta archivos propios y de usuarios estándar de su área; elimina los propios |
| `Manager` | Gestiona archivos propios y de las áreas que tiene asignadas, conforme a las reglas del backend |
| `Admin` | Administración global de usuarios, áreas, archivos y auditoría |

La autorización se valida en el servidor. Ocultar botones en la interfaz no sustituye los controles de API. Los usuarios desactivados deben perder acceso en las solicitudes autenticadas posteriores; sus archivos e historial se conservan.

## 12. Seguridad y manejo de archivos

- Autenticación mediante ASP.NET Core Identity.
- Cookie de sesión protegida, con atributos de seguridad.
- Bloqueo y limitación de intentos de inicio de sesión.
- Autorización centralizada por rol, propietario, estado y alcance de área.
- Validación de archivos en servidor, con tamaño máximo de 20 MB.
- Extensiones permitidas: PDF, DOCX, XLSX, CSV, TXT, JPG, JPEG y PNG.
- Identificadores no secuenciales para archivos.
- Almacenamiento privado; la descarga pasa por la API y por la validación de permisos.
- Eliminación lógica de registros de archivo.
- Registro de eventos relevantes de auditoría.
- Secretos fuera del repositorio.

La validación de tipo y contenido no equivale a un antivirus especializado. No se debe afirmar que los archivos pasan por escaneo antimalware.

## 13. Integración y despliegue

El flujo esperado de contribución y entrega es:

1. Crear una rama de trabajo desde `main`.
2. Implementar el cambio y agregar/actualizar pruebas.
3. Abrir un pull request.
4. Ejecutar el pipeline de integración continua: restauración, compilación, pruebas y análisis configurado.
5. Revisar y aprobar el pull request.
6. Integrar en `main`.
7. Desplegar al ambiente de evaluación únicamente cuando los controles requeridos estén aprobados.
8. Ejecutar pruebas smoke después del despliegue.

La API y el frontend están desplegados en Render. El entorno de evaluación utiliza Neon PostgreSQL y Supabase Storage privado. El endpoint `/api/health` reportó estado saludable para la API y sus dependencias en la última validación registrada. Verificar nuevamente antes de una demostración, ya que el ambiente gratuito puede tener suspensión o latencia de arranque.

**URL del ambiente de evaluación:**
- Frontend: https://admosa-web.onrender.com
- API: https://admosa-api.onrender.com
- Health check: https://admosa-api.onrender.com/api/health

## 14. Documentación relacionada

Consultar la carpeta `docs/` para:

- Arquitectura C4 y despliegue.
- Modelo de datos y relaciones.
- Autorización y permisos.
- Registros de decisiones de arquitectura (ADR).
- Modelo de amenazas.
- Operación, respaldo y recuperación.
- Evolución y escenarios de crecimiento.

Consultar `Documentacion_Tecnica/` para los entregables formales de evaluación.

## 15. Datos de prueba y buenas prácticas

- Utilizar únicamente datos ficticios.
- No cargar documentos personales ni información confidencial.
- No compartir cookies, claves API ni cadenas de conexión.
- No versionar `.env`, archivos de secretos ni artefactos temporales.
- Mantener el bucket de Supabase privado.
- Revisar permisos en el backend para cada operación sobre archivos.
- No ejecutar migraciones destructivas sobre datos que deban conservarse.
- Verificar el estado del ambiente antes de una demostración o revisión técnica.

El archivo `Documentacion_Tecnica/Usuarios.xlsx` contiene las cuentas, correos, roles y contraseñas destinados a las pruebas del entorno de evaluación. Estas credenciales son exclusivamente de prueba, deben utilizarse solo en dicho entorno y no deben reutilizarse en servicios reales. El archivo no debe contener contraseñas personales ni credenciales compartidas con otros sistemas. Si se modifica o regenera alguna cuenta, actualizar la matriz para que coincida con las cuentas activas del entorno.

## 16. Entregables de documentación

La carpeta `Documentacion_Tecnica/` contiene:

- `ADMOSA_Manual_Tecnico_v1_3.pdf`: arquitectura, tecnologías, seguridad, operación, validaciones funcionales y resultados de CI/CD.
- `ADMOSA_Manual_Usuario_v1.pdf`: guía de uso de la plataforma.
- `ADMOSA_Plan_Coordinacion_v1_1.pdf`: planificación de referencia, coordinación y estrategia de pruebas.
- `ADMOSA_Backlog_y_Seguimiento_v1_1.xlsx`: historias, criterios de aceptación, dependencias y estado técnico conocido.
- `Usuarios.xlsx`: matriz de cuentas de prueba, correos, roles y contraseñas para el entorno de evaluación.

Las estimaciones y sprints del plan de coordinación son una propuesta de referencia; no representan horas ni un registro histórico de trabajo ejecutado por un equipo de cuatro personas.
