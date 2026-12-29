ADMOSA – Plataforma de Gestión Segura de Archivos

Aplicación web para la gestión, almacenamiento y control de acceso seguro a archivos mediante roles y áreas organizacionales.

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet" alt=".NET 10">
  <img src="https://img.shields.io/badge/React-19-61DAFB?logo=react" alt="React 19">
  <img src="https://img.shields.io/badge/PostgreSQL-18-4169E1?logo=postgresql" alt="PostgreSQL 18">
  <img src="https://img.shields.io/badge/Docker-Enabled-2496ED?logo=docker" alt="Docker">
  <img src="https://img.shields.io/badge/Status-Evaluation-orange" alt="Evaluation">
</p>---

🌐 Ambiente de evaluación

Recurso| Enlace
Aplicación web| "ADMOSA Web" (https://admosa-web.onrender.com)
API REST| "ADMOSA API" (https://admosa-api.onrender.com)
Health Check| "Estado de la API" (https://admosa-api.onrender.com/api/health)

«Importante: Este proyecto corresponde a una prueba técnica de arquitectura, coordinación y desarrollo de sistemas. El ambiente desplegado es exclusivamente de evaluación y no representa una plataforma productiva de alta disponibilidad ni ofrece un SLA. No utilizar información personal ni documentos reales.»

---

📋 1. Descripción del proyecto

ADMOSA es una aplicación web diseñada para la gestión segura de archivos, implementando un modelo de control de acceso basado en roles (RBAC) y áreas organizacionales.

La plataforma permite:

- Autenticación de usuarios mediante inicio y cierre de sesión.
- Carga y almacenamiento privado de archivos.
- Consulta, búsqueda y descarga de documentos.
- Eliminación lógica de archivos.
- Control de acceso según roles, propietarios y áreas organizacionales.
- Consulta de registros de auditoría según permisos.
- Administración de usuarios y áreas mediante el rol administrador.

El sistema prioriza la separación de responsabilidades, la seguridad de la información, la trazabilidad de operaciones y la mantenibilidad de la solución.

🏗️ 2. Arquitectura y tecnologías

Stack tecnológico

Componente| Tecnología
Backend| ASP.NET Core .NET 10
Frontend| React 19 + Vite
Base de datos| PostgreSQL 18
ORM| Entity Framework Core
Autenticación| ASP.NET Core Identity
Sesiones| Cookies seguras
Almacenamiento| Supabase Storage privado
Almacenamiento local| Proveedor Local
Contenedores| Docker
Pruebas| xUnit
Control de versiones| Git / GitHub
CI/CD| GitHub Actions
Despliegue| Render
Base de datos desplegada| Neon

Arquitectura por capas

La solución utiliza una arquitectura organizada en proyectos independientes:

Capa| Responsabilidad
Domain| Entidades y reglas del dominio.
Application| Contratos y reglas de aplicación.
Infrastructure| Persistencia, Identity, auditoría y almacenamiento.
API| Endpoints HTTP, autenticación, autorización y middleware.
Frontend| Interfaz de usuario desarrollada con React.

Flujo general de arquitectura

                 ┌──────────────────────┐
                 │       Usuario        │
                 └──────────┬───────────┘
                            │
                            ▼
                 ┌──────────────────────┐
                 │    React + Vite      │
                 │      Frontend        │
                 └──────────┬───────────┘
                            │ HTTPS
                            ▼
                 ┌──────────────────────┐
                 │   ASP.NET Core API   │
                 │   Authentication     │
                 │   Authorization      │
                 └──────────┬───────────┘
                            │
              ┌─────────────┼─────────────┐
              │             │             │
              ▼             ▼             ▼
        ┌───────────┐ ┌───────────┐ ┌────────────┐
        │ PostgreSQL│ │  Supabase │ │  Auditoría │
        │           │ │  Storage  │ │            │
        └───────────┘ └───────────┘ └────────────┘

📁 3. Estructura del repositorio

ADMOSA/
│
├── database/
│
├── docs/
│   ├── architecture/
│   ├── security/
│   └── decisions/
│
├── Documentacion_Tecnica/
│   ├── ADMOSA_Manual_Tecnico_v1_4.pdf
│   ├── ADMOSA_Manual_Usuario_v1.pdf
│   ├── ADMOSA_Plan_Coordinacion_v1_1.pdf
│   ├── ADMOSA_Backlog_y_Seguimiento_v1_1.xlsx
│   └── Usuarios.xlsx
│
├── src/
│   ├── Admosa.Api/
│   ├── Admosa.Application/
│   ├── Admosa.Domain/
│   ├── Admosa.Infrastructure/
│   └── admosa-web/
│
├── tests/
│   ├── Admosa.UnitTests/
│   └── Admosa.IntegrationTests/
│
├── docker-compose.yml
├── .env.example
├── .gitignore
└── Admosa.slnx

⚙️ 4. Requisitos previos

Para ejecutar el proyecto localmente se requiere:

- ".NET SDK 10" (https://dotnet.microsoft.com/download/dotnet/10.0)
- "Node.js" (https://nodejs.org/)
- "Docker Desktop" (https://www.docker.com/products/docker-desktop/)
- "Git" (https://git-scm.com/)
- Visual Studio Code (recomendado).

🚀 5. Instalación y configuración local

5.1. Clonar el repositorio

git clone <URL_DEL_REPOSITORIO>
cd ADMOSA

5.2. Configurar variables de entorno

Desde la raíz del proyecto:

Copy-Item .env.example .env

Editar el archivo ".env" y establecer los valores locales correspondientes.

No compartir ni versionar este archivo.

5.3. Iniciar PostgreSQL con Docker

docker compose up -d
docker compose ps

Verificar que el contenedor de PostgreSQL esté en ejecución.

5.4. Configurar User Secrets

Inicializar los secretos de la API:

dotnet user-secrets init --project .\src\Admosa.Api

Configurar la cadena de conexión:

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=admosa_db;Username=admosa_user;Password=[PASSWORD_LOCAL]" --project .\src\Admosa.Api

Configurar también las contraseñas ficticias de las cuentas de prueba mediante las claves "Seed:Passwords:*" utilizadas por el seeder.

5.5. Configurar almacenamiento

Para desarrollo local:

- Proveedor: "Local".
- Configurar la ruta privada de almacenamiento requerida por la aplicación.

Para el ambiente desplegado:

- Proveedor: "Supabase".
- Bucket privado.
- Credenciales configuradas mediante variables de entorno seguras.

Variables de configuración:

Variable| Descripción
"Storage__Provider"| Proveedor de almacenamiento.
"Storage__SupabaseUrl"| URL del proyecto Supabase.
"Storage__SupabaseBucket"| Bucket privado.
"Storage__SupabaseSecretKey"| Clave secreta de Supabase.
"ConnectionStrings__DefaultConnection"| Conexión PostgreSQL.
"ASPNETCORE_ENVIRONMENT"| Entorno de ejecución.

Nunca incluir credenciales reales en GitHub.

5.6. Aplicar migraciones

dotnet ef database update --project .\src\Admosa.Infrastructure --startup-project .\src\Admosa.Api

Requiere una versión compatible de "dotnet-ef" con Entity Framework Core.

▶️ 6. Ejecución del proyecto

Backend

Desde la raíz:

dotnet run --project .\src\Admosa.Api

Endpoint de salud local:

https://localhost:7068/api/health

Frontend

Abrir una segunda terminal:

cd .\src\admosa-web
npm install
npm run dev

Aplicación local:

http://localhost:5173

Vite redirige las solicitudes "/api" hacia el backend local según la configuración de "vite.config.js".

🧪 7. Compilación y pruebas

Backend

dotnet restore .\Admosa.slnx
dotnet build .\Admosa.slnx
dotnet test .\Admosa.slnx

Frontend

cd .\src\admosa-web
npm run build
npm run lint

Se deben revisar los resultados de compilación, pruebas y análisis estático antes de integrar cambios.

👥 8. Roles y permisos

El sistema implementa control de acceso basado en roles y alcance organizacional.

Rol| Permisos principales
"StandardUser"| Gestiona sus propios archivos.
"AreaHead"| Consulta archivos propios y de usuarios estándar de su área; elimina los propios.
"Manager"| Gestiona archivos propios y de las áreas asignadas, conforme a las reglas del backend.
"Admin"| Administración global de usuarios, áreas, archivos y auditoría.

La autorización se valida en el backend. La interfaz gráfica no sustituye los controles de seguridad de la API.

Los usuarios desactivados pierden acceso en las solicitudes autenticadas posteriores. Sus archivos e historial se conservan.

🔐 9. Seguridad

La plataforma incorpora los siguientes controles:

- ASP.NET Core Identity para autenticación.
- Cookies de sesión protegidas.
- Bloqueo y limitación de intentos de inicio de sesión.
- Autorización centralizada por rol, propietario, estado y área.
- Validación de archivos en el servidor.
- Tamaño máximo permitido de 20 MB.
- Identificadores no secuenciales para archivos.
- Almacenamiento privado.
- Descarga de documentos mediante API con validación de permisos.
- Eliminación lógica de registros.
- Registro de eventos relevantes de auditoría.
- Gestión de secretos fuera del repositorio.

Extensiones permitidas

"PDF", "DOCX", "XLSX", "CSV", "TXT", "JPG", "JPEG", "PNG".

«La validación de tipo y contenido no sustituye un antivirus especializado. La plataforma no debe considerarse equipada con escaneo antimalware.»

🔄 10. Integración continua y despliegue

Flujo de trabajo esperado:

1. Crear una rama de trabajo desde "main".
2. Implementar los cambios.
3. Agregar o actualizar las pruebas correspondientes.
4. Crear un Pull Request.
5. Ejecutar el pipeline de integración continua.
6. Revisar compilación, pruebas y análisis configurado.
7. Aprobar e integrar los cambios en "main".
8. Desplegar al ambiente de evaluación.
9. Ejecutar pruebas smoke posteriores al despliegue.

Infraestructura desplegada

Servicio| Proveedor
Frontend| Render
Backend API| Render
PostgreSQL| Neon
Almacenamiento| Supabase Storage

El endpoint "/api/health" reportó estado saludable para la API y sus dependencias en la última validación registrada. Verificar nuevamente antes de una demostración.

📚 11. Documentación técnica

La carpeta "docs/" contiene documentación relacionada con:

- Arquitectura C4 y despliegue.
- Modelo de datos y relaciones.
- Autorización y permisos.
- Registros de decisiones de arquitectura (ADR).
- Modelo de amenazas.
- Operación, respaldo y recuperación.
- Evolución y escenarios de crecimiento.

Entregables formales

La carpeta "Documentacion_Tecnica/" contiene:

Documento| Descripción
"ADMOSA_Manual_Tecnico_v1_4.pdf"| Arquitectura, tecnologías, seguridad, operación y validaciones.
"ADMOSA_Manual_Usuario_v1.pdf"| Guía de uso de la plataforma.
"ADMOSA_Plan_Coordinacion_v1_1.pdf"| Planificación, coordinación y estrategia de pruebas.
"ADMOSA_Backlog_y_Seguimiento_v1_1.xlsx"| Historias, criterios de aceptación, dependencias y seguimiento.
"Usuarios.xlsx"| Matriz de cuentas de prueba para evaluación.

⚠️ 12. Consideraciones importantes

- Utilizar exclusivamente datos ficticios.
- No cargar documentos personales ni información confidencial.
- No compartir cookies, claves API ni cadenas de conexión.
- No versionar archivos ".env" ni secretos.
- Mantener privado el bucket de Supabase.
- Validar permisos en el backend para cada operación.
- Evitar migraciones destructivas sobre información que deba conservarse.
- Verificar el ambiente antes de demostraciones técnicas.

El archivo "Documentacion_Tecnica/Usuarios.xlsx" contiene cuentas destinadas exclusivamente a pruebas. No deben reutilizarse sus credenciales en servicios reales.

📌 13. Alcance del proyecto

ADMOSA corresponde a una prueba técnica de arquitectura, coordinación y desarrollo de sistemas.

La solución busca demostrar:

- Diseño de arquitectura por capas.
- Desarrollo de API REST.
- Desarrollo de interfaz web.
- Persistencia mediante PostgreSQL.
- Autenticación y autorización.
- Gestión segura de archivos.
- Auditoría y trazabilidad.
- Automatización de compilación y pruebas.
- Contenerización y despliegue.

Las estimaciones y sprints del plan de coordinación representan una propuesta de referencia y no un registro histórico de horas ejecutadas por un equipo de cuatro personas.

---

ADMOSA – Plataforma de Gestión Segura de Archivos

Proyecto desarrollado como parte de una prueba técnica de arquitectura, coordinación y desarrollo de sistemas.