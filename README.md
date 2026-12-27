# ADMOSA â€“ Plataforma de gestiÃ³n segura de archivos

## 1. DescripciÃ³n

ADMOSA es una aplicaciÃ³n web para la gestiÃ³n segura de archivos, con control de acceso basado en roles y Ã¡reas organizacionales.

Permite iniciar y cerrar sesiÃ³n, cargar, consultar, buscar, descargar y eliminar archivos de forma lÃ³gica, consultar auditorÃ­a segÃºn permisos y administrar usuarios y Ã¡reas mediante el rol administrador.

Este repositorio corresponde a una prueba tÃ©cnica de arquitectura, coordinaciÃ³n y desarrollo de sistemas.

## 2. Estado del proyecto

| Componente | Estado conocido |
|---|---|
| Backend | ASP.NET Core .NET 10; compilaciÃ³n validada |
| Frontend | React 19 + Vite; build de producciÃ³n validado |
| Base de datos | PostgreSQL 18 administrado en Neon |
| Almacenamiento desplegado | Supabase Storage, bucket privado |
| Almacenamiento local | Proveedor local disponible para desarrollo |
| Migraciones | Migraciones EF Core versionadas |
| Pruebas | Pruebas unitarias e integraciÃ³n implementadas; ejecutar `dotnet test` para verificar el estado actual |
| Contenedores | Dockerfile de API validado mediante build local |
| Despliegue | API y frontend desplegados en Render; endpoint de salud validado previamente |

**Ambiente de evaluaciÃ³n:**
- Frontend: https://admosa-web.onrender.com
- API: https://admosa-api.onrender.com
- Health check: https://admosa-api.onrender.com/api/health

El ambiente es de evaluaciÃ³n tÃ©cnica. No representa una plataforma productiva de alta disponibilidad ni ofrece un SLA. No cargar informaciÃ³n personal ni documentos reales.

## 3. TecnologÃ­as

| Componente | TecnologÃ­a |
|---|---|
| Backend | ASP.NET Core .NET 10 |
| Frontend | React 19 + Vite |
| Base de datos | PostgreSQL 18 |
| ORM | Entity Framework Core |
| AutenticaciÃ³n | ASP.NET Core Identity con cookie segura |
| Almacenamiento de archivos | Supabase Storage privado en evaluaciÃ³n; proveedor local para desarrollo |
| Contenedores | Docker |
| Pruebas | xUnit |
| Control de versiones | Git y GitHub |
| API / salud | ASP.NET Core Web API; endpoint `/api/health` |

## 4. Estructura del repositorio

```text
ADMOSA/
â”œâ”€â”€ database/
â”œâ”€â”€ docs/
â”œâ”€â”€ Documentacion_Tecnica/
â”‚   â”œâ”€â”€ ADMOSA_Manual_Tecnico_v1_4.pdf
â”‚   â”œâ”€â”€ ADMOSA_Manual_Usuario_v1.pdf
â”‚   â”œâ”€â”€ ADMOSA_Plan_Coordinacion_v1_1.pdf
â”‚   â”œâ”€â”€ ADMOSA_Backlog_y_Seguimiento_v1_1.xlsx
â”‚   â””â”€â”€ Usuarios.xlsx
â”œâ”€â”€ src/
â”‚   â”œâ”€â”€ Admosa.Api/
â”‚   â”œâ”€â”€ Admosa.Application/
â”‚   â”œâ”€â”€ Admosa.Domain/
â”‚   â”œâ”€â”€ Admosa.Infrastructure/
â”‚   â””â”€â”€ admosa-web/
â”œâ”€â”€ tests/
â”‚   â”œâ”€â”€ Admosa.UnitTests/
â”‚   â””â”€â”€ Admosa.IntegrationTests/
â”œâ”€â”€ docker-compose.yml
â”œâ”€â”€ .env.example
â”œâ”€â”€ .gitignore
â””â”€â”€ Admosa.slnx
```

Responsabilidades principales:

- **Domain:** entidades y reglas del dominio.
- **Application:** contratos y reglas de aplicaciÃ³n.
- **Infrastructure:** persistencia, Identity, auditorÃ­a y proveedores de almacenamiento.
- **API:** endpoints HTTP, autenticaciÃ³n, autorizaciÃ³n y middleware.
- **admosa-web:** interfaz web React.
- **tests:** pruebas unitarias y de integraciÃ³n.
- **docs:** arquitectura, modelo de datos, permisos, amenazas, decisiones y operaciÃ³n.
- **Documentacion_Tecnica:** manuales, plan de coordinaciÃ³n, backlog y cuentas de prueba para la evaluaciÃ³n.

## 5. Requisitos previos

Instalar:

- .NET SDK 10.
- Node.js y npm.
- Docker Desktop.
- Git.
- Acceso al repositorio.

## 6. ConfiguraciÃ³n local

### 6.1. Preparar variables de entorno

Desde la raÃ­z del repositorio:

```powershell
Copy-Item .env.example .env
```

Editar `.env` y establecer una contraseÃ±a local para PostgreSQL. No compartir ni versionar este archivo.

### 6.2. Iniciar PostgreSQL

```powershell
docker compose up -d
docker compose ps
```

Confirmar que el servicio de base de datos estÃ© en ejecuciÃ³n.

### 6.3. Configurar User Secrets para la API

Inicializar User Secrets:

```powershell
dotnet user-secrets init --project .\src\Admosa.Api
```

Configurar la cadena de conexiÃ³n local. Sustituir el marcador por los valores locales definidos para PostgreSQL:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=admosa_db;Username=admosa_user;Password=[PASSWORD_LOCAL]" --project .\src\Admosa.Api
```

En entorno `Development`, configurar tambiÃ©n las contraseÃ±as de las cuentas de prueba mediante las claves `Seed:Passwords:*` que consume el seeder. Usar contraseÃ±as ficticias y no incluirlas en Git ni en este documento.

### 6.4. Configurar proveedor de almacenamiento

Para desarrollo local, seleccionar el proveedor `Local` mediante configuraciÃ³n de usuario/entorno y establecer la ruta privada local requerida por la aplicaciÃ³n.

Para el entorno desplegado se utiliza `Supabase`. Configurar los siguientes nombres de variables en el entorno correspondiente:

| Variable | Uso |
|---|---|
| `Storage__Provider` | `Local` o `Supabase` |
| `Storage__SupabaseUrl` | URL del proyecto Supabase |
| `Storage__SupabaseBucket` | Nombre del bucket privado |
| `Storage__SupabaseSecretKey` | Clave secreta del proveedor; nunca publicar |
| `ConnectionStrings__DefaultConnection` | Cadena PostgreSQL |
| `ASPNETCORE_ENVIRONMENT` | Entorno de ejecuciÃ³n |

Los valores sensibles se deben almacenar en User Secrets o en la configuraciÃ³n segura del proveedor de despliegue. Nunca guardar claves reales, contraseÃ±as ni cadenas de conexiÃ³n en el repositorio, capturas o documentaciÃ³n.

## 7. Migraciones de base de datos

Aplicar las migraciones existentes:

```powershell
dotnet ef database update --project .\src\Admosa.Infrastructure --startup-project .\src\Admosa.Api
```

El comando requiere una versiÃ³n compatible de `dotnet-ef` con Entity Framework Core utilizado por la soluciÃ³n.

## 8. EjecuciÃ³n del backend

Desde la raÃ­z del repositorio:

```powershell
dotnet run --project .\src\Admosa.Api
```

Comprobar el estado de la API:

```text
https://localhost:7068/api/health
```

El endpoint comprueba las dependencias configuradas de base de datos y almacenamiento. Aceptar el certificado HTTPS de desarrollo si el entorno local lo solicita.

## 9. EjecuciÃ³n del frontend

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

Vite redirige las solicitudes `/api` hacia la API local segÃºn `vite.config.js`.

## 10. CompilaciÃ³n y pruebas

Desde la raÃ­z:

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

El resultado de las pruebas y del anÃ¡lisis estÃ¡tico debe revisarse en cada cambio. No considerar una advertencia como aprobada sin verificar su impacto y el criterio de CI configurado.

## 11. Roles y alcance funcional

| Rol | Alcance principal |
|---|---|
| `StandardUser` | Gestiona sus propios archivos |
| `AreaHead` | Consulta archivos propios y de usuarios estÃ¡ndar de su Ã¡rea; elimina los propios |
| `Manager` | Gestiona archivos propios y de las Ã¡reas que tiene asignadas, conforme a las reglas del backend |
| `Admin` | AdministraciÃ³n global de usuarios, Ã¡reas, archivos y auditorÃ­a |

La autorizaciÃ³n se valida en el servidor. Ocultar botones en la interfaz no sustituye los controles de API. Los usuarios desactivados deben perder acceso en las solicitudes autenticadas posteriores; sus archivos e historial se conservan.

## 12. Seguridad y manejo de archivos

- AutenticaciÃ³n mediante ASP.NET Core Identity.
- Cookie de sesiÃ³n protegida, con atributos de seguridad.
- Bloqueo y limitaciÃ³n de intentos de inicio de sesiÃ³n.
- AutorizaciÃ³n centralizada por rol, propietario, estado y alcance de Ã¡rea.
- ValidaciÃ³n de archivos en servidor, con tamaÃ±o mÃ¡ximo de 20 MB.
- Extensiones permitidas: PDF, DOCX, XLSX, CSV, TXT, JPG, JPEG y PNG.
- Identificadores no secuenciales para archivos.
- Almacenamiento privado; la descarga pasa por la API y por la validaciÃ³n de permisos.
- EliminaciÃ³n lÃ³gica de registros de archivo.
- Registro de eventos relevantes de auditorÃ­a.
- Secretos fuera del repositorio.

La validaciÃ³n de tipo y contenido no equivale a un antivirus especializado. No se debe afirmar que los archivos pasan por escaneo antimalware.

## 13. IntegraciÃ³n y despliegue

El flujo esperado de contribuciÃ³n y entrega es:

1. Crear una rama de trabajo desde `main`.
2. Implementar el cambio y agregar/actualizar pruebas.
3. Abrir un pull request.
4. Ejecutar el pipeline de integraciÃ³n continua: restauraciÃ³n, compilaciÃ³n, pruebas y anÃ¡lisis configurado.
5. Revisar y aprobar el pull request.
6. Integrar en `main`.
7. Desplegar al ambiente de evaluaciÃ³n Ãºnicamente cuando los controles requeridos estÃ©n aprobados.
8. Ejecutar pruebas smoke despuÃ©s del despliegue.

La API y el frontend estÃ¡n desplegados en Render. El entorno de evaluaciÃ³n utiliza Neon PostgreSQL y Supabase Storage privado. El endpoint `/api/health` reportÃ³ estado saludable para la API y sus dependencias en la Ãºltima validaciÃ³n registrada. Verificar nuevamente antes de una demostraciÃ³n, ya que el ambiente gratuito puede tener suspensiÃ³n o latencia de arranque.

**URL del ambiente de evaluaciÃ³n:**
- Frontend: https://admosa-web.onrender.com
- API: https://admosa-api.onrender.com
- Health check: https://admosa-api.onrender.com/api/health

## 14. DocumentaciÃ³n relacionada

Consultar la carpeta `docs/` para:

- Arquitectura C4 y despliegue.
- Modelo de datos y relaciones.
- AutorizaciÃ³n y permisos.
- Registros de decisiones de arquitectura (ADR).
- Modelo de amenazas.
- OperaciÃ³n, respaldo y recuperaciÃ³n.
- EvoluciÃ³n y escenarios de crecimiento.

Consultar `Documentacion_Tecnica/` para los entregables formales de evaluaciÃ³n.

## 15. Datos de prueba y buenas prÃ¡cticas

- Utilizar Ãºnicamente datos ficticios.
- No cargar documentos personales ni informaciÃ³n confidencial.
- No compartir cookies, claves API ni cadenas de conexiÃ³n.
- No versionar `.env`, archivos de secretos ni artefactos temporales.
- Mantener el bucket de Supabase privado.
- Revisar permisos en el backend para cada operaciÃ³n sobre archivos.
- No ejecutar migraciones destructivas sobre datos que deban conservarse.
- Verificar el estado del ambiente antes de una demostraciÃ³n o revisiÃ³n tÃ©cnica.

El archivo `Documentacion_Tecnica/Usuarios.xlsx` contiene las cuentas, correos, roles y contraseÃ±as destinados a las pruebas del entorno de evaluaciÃ³n. Estas credenciales son exclusivamente de prueba, deben utilizarse solo en dicho entorno y no deben reutilizarse en servicios reales. El archivo no debe contener contraseÃ±as personales ni credenciales compartidas con otros sistemas. Si se modifica o regenera alguna cuenta, actualizar la matriz para que coincida con las cuentas activas del entorno.

## 16. Entregables de documentaciÃ³n

La carpeta `Documentacion_Tecnica/` contiene:

- `ADMOSA_Manual_Tecnico_v1_4.pdf`: arquitectura, tecnologÃ­as, seguridad, operaciÃ³n, validaciones funcionales y resultados de CI/CD.
- `ADMOSA_Manual_Usuario_v1.pdf`: guÃ­a de uso de la plataforma.
- `ADMOSA_Plan_Coordinacion_v1_1.pdf`: planificaciÃ³n de referencia, coordinaciÃ³n y estrategia de pruebas.
- `ADMOSA_Backlog_y_Seguimiento_v1_1.xlsx`: historias, criterios de aceptaciÃ³n, dependencias y estado tÃ©cnico conocido.
- `Usuarios.xlsx`: matriz de cuentas de prueba, correos, roles y contraseÃ±as para el entorno de evaluaciÃ³n.

Las estimaciones y sprints del plan de coordinaciÃ³n son una propuesta de referencia; no representan horas ni un registro histÃ³rico de trabajo ejecutado por un equipo de cuatro personas.
