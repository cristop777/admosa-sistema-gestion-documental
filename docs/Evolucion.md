# Evolución de la solución

## 1. Objetivo

Este documento describe cómo podría evolucionar el Sistema de Gestión Documental de ADMOSA ante un incremento de usuarios, necesidades de almacenamiento e integración con servicios corporativos.

Las propuestas representan una evolución futura. No forman parte de la implementación actual de la prueba técnica.

## 2. Escenario: crecimiento de 10 veces en usuarios y 1 TB de archivos

### Situación actual

La solución utiliza:

- ASP.NET Core para la API.
- React para la interfaz web.
- PostgreSQL para los datos y metadatos.
- Almacenamiento privado local para los archivos.
- Docker para facilitar la ejecución del entorno.

Esta arquitectura es proporcional al alcance de la prueba técnica.

### Evolución propuesta

Ante un crecimiento considerable, se recomienda separar la capacidad de procesamiento de la API y la capacidad de almacenamiento.

**API y aplicación**

- Ejecutar múltiples instancias de la API detrás de un balanceador de carga.
- Mantener la lógica de autorización centralizada.
- Incorporar monitoreo de consumo de CPU, memoria y tiempos de respuesta.
- Evaluar procesamiento asíncrono para operaciones pesadas.

**Base de datos**

- Mantener PostgreSQL como base de datos principal.
- Evaluar recursos de cómputo y almacenamiento según el crecimiento.
- Incorporar respaldos automatizados y pruebas periódicas de restauración.
- Evaluar réplicas de lectura si el volumen de consultas lo justifica.

**Almacenamiento**

- Migrar el almacenamiento local a almacenamiento de objetos, por ejemplo, Amazon S3 o Azure Blob Storage.
- Mantener los archivos privados.
- Conservar en PostgreSQL los metadatos, identificadores y referencias de almacenamiento.
- Utilizar políticas de ciclo de vida y respaldos según los requisitos de retención.

**Resultado esperado**

La aplicación podría escalar sus componentes de forma independiente sin modificar las reglas principales de negocio y autorización.

## 3. Integración con Microsoft Entra ID

### Objetivo

Permitir que los usuarios accedan mediante las identidades corporativas administradas por Microsoft Entra ID.

### Propuesta

- Implementar autenticación federada mediante OpenID Connect.
- Utilizar OAuth 2.0 para los flujos de autorización correspondientes.
- Configurar la aplicación en Microsoft Entra ID.
- Validar tokens, emisor, audiencia y vigencia en el backend.
- Definir la correspondencia entre identidades corporativas y usuarios internos del Sistema de Gestión Documental de ADMOSA.
- Mantener los roles y permisos de negocio dentro de la aplicación, salvo que se apruebe una integración formal con grupos corporativos.

### Consideraciones

La integración permitiría centralizar la autenticación y aprovechar las políticas corporativas de identidad.

La autorización sobre archivos seguiría siendo responsabilidad de la aplicación.

## 4. Retención y purga automática de archivos eliminados

### Situación actual

La aplicación implementa eliminación lógica (*soft delete*).

Se conserva el registro del archivo, incluyendo la fecha de eliminación y el usuario que realizó la operación. El archivo no se elimina inmediatamente del almacenamiento físico.

### Evolución propuesta

Implementar un proceso programado de retención y purga.

Flujo propuesto:

1. Consultar los archivos marcados como eliminados.
2. Identificar aquellos cuya fecha de eliminación supera el período de retención aprobado.
3. Verificar que no exista una retención legal o administrativa aplicable.
4. Eliminar el archivo físico del almacenamiento.
5. Conservar el registro de auditoría según la política institucional.
6. Registrar el resultado de la purga para fines de seguimiento.

### Consideraciones de seguridad y operación

- El período de retención debe ser definido por la organización ADMOSA.
- El proceso debe ejecutarse con una identidad de servicio y permisos mínimos.
- Se deben registrar los errores y resultados de cada ejecución.
- Se recomienda que la purga sea idempotente para evitar inconsistencias ante reintentos.
- Los respaldos deben considerar sus propios períodos de retención y eliminación.

## 5. Estrategia de evolución por etapas

| Etapa | Evolución | Prioridad |
|---|---|---|
| 1 | Monitoreo y respaldos automatizados | Alta |
| 2 | Almacenamiento de objetos privado | Alta ante crecimiento |
| 3 | Escalamiento horizontal de la API | Según demanda |
| 4 | Integración con Microsoft Entra ID | Según necesidad corporativa |
| 5 | Retención y purga automatizada | Según política institucional |

## 6. Conclusión

La arquitectura actual permite desarrollar las funcionalidades requeridas sin incorporar complejidad innecesaria.

Las evoluciones propuestas permiten atender un mayor volumen de usuarios y archivos, integrar la identidad corporativa y establecer políticas de retención, manteniendo las responsabilidades de autenticación, autorización, almacenamiento y auditoría claramente separadas.