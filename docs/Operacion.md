# Operación del Sistema de Gestión Documental

## 1. Objetivo

Definir las consideraciones básicas para operar, respaldar y monitorear el Sistema de Gestión Documental de ADMOSA en un ambiente de evaluación y describir una propuesta de infraestructura para un eventual ambiente productivo.

## 2. Componentes de operación

La solución está compuesta por:

- **Frontend:** aplicación React con Vite.
- **Backend:** API desarrollada en ASP.NET Core.
- **Base de datos:** PostgreSQL.
- **Almacenamiento:** directorio privado para archivos.
- **Contenedores:** Docker para facilitar la ejecución de PostgreSQL y reproducir el entorno.

## 3. Respaldos y restauración

### 3.1 Base de datos

Se recomienda realizar respaldos periódicos de PostgreSQL mediante `pg_dump`.

Ejemplo de respaldo:

```bash
pg_dump -U admosa_user -d admosa_db -F c -f admosa_backup.dump
```

Ejemplo de restauración:

```bash
pg_restore -U admosa_user -d admosa_db --clean --if-exists admosa_backup.dump
```

Los respaldos deben almacenarse fuera del contenedor de base de datos, con acceso restringido y una política de retención definida.

### 3.2 Archivos

El almacenamiento de archivos debe respaldarse de forma independiente a PostgreSQL.

Se recomienda:

- Copiar periódicamente el directorio privado de archivos.
- Conservar la correspondencia entre los archivos físicos y los registros de `StoredFiles`.
- Proteger los respaldos mediante controles de acceso.
- Verificar periódicamente que los archivos respaldados puedan recuperarse.

### 3.3 Restauración

Para recuperar el sistema:

1. Restaurar la base de datos.
2. Recuperar el directorio privado de archivos.
3. Verificar permisos de acceso al almacenamiento.
4. Iniciar la API.
5. Consultar el endpoint de salud.
6. Realizar pruebas de autenticación, listado y descarga.

La restauración de base de datos y archivos debe corresponder a un punto temporal compatible para evitar inconsistencias.

## 4. Monitoreo y diagnóstico

La aplicación incorpora mecanismos básicos para facilitar el diagnóstico.

| Elemento | Mecanismo |
|---|---|
| Disponibilidad | Endpoint `/api/health` |
| Base de datos | Verificación de conexión PostgreSQL |
| Almacenamiento | Verificación de escritura y eliminación de archivo temporal |
| Solicitudes HTTP | Logs mediante ILogger |
| Trazabilidad | Encabezado `X-Request-ID` |
| Errores de acceso | Registro en auditoría |
| Seguridad | Rate limiting y cabeceras HTTP |

El endpoint de salud devuelve el estado general y el estado de los componentes verificados, sin exponer rutas físicas ni credenciales.

### 4.1 Recomendaciones para un ambiente productivo

- Centralizar logs de la API.
- Configurar alertas ante indisponibilidad.
- Monitorear consumo de CPU, memoria y espacio disponible.
- Supervisar conexiones y rendimiento de PostgreSQL.
- Alertar ante fallos de respaldos.
- Revisar periódicamente los eventos de auditoría.

## 5. Estimación de infraestructura mensual

La siguiente tabla representa una estimación orientativa de una infraestructura pequeña para un ambiente productivo inicial. No corresponde a cotizaciones ni a costos medidos del ambiente de evaluación.

| Componente | Recurso estimado | Costo mensual estimado |
|---|---|---:|
| API y frontend | Servidor virtual pequeño | USD 25–50 |
| PostgreSQL | Base de datos administrada básica | USD 30–70 |
| Almacenamiento | 100 GB de objetos | USD 3–10 |
| Respaldos | Almacenamiento adicional | USD 5–15 |
| Tráfico y servicios auxiliares | Consumo variable | USD 5–20 |
| **Total estimado** | | **USD 68–165** |

Los valores son rangos presupuestarios de referencia, no precios verificados de un proveedor. Pueden variar según región, proveedor, transferencia de datos, disponibilidad y retención de respaldos.

Para el escenario futuro de 1 TB de archivos y mayor volumen de usuarios se requeriría una nueva estimación basada en consumo real.

## 6. Consideraciones del ambiente de evaluación

El ambiente de evaluación debe mantener una infraestructura proporcional al alcance de la prueba.

Se prioriza:

- Ejecución reproducible.
- Configuración externa de secretos.
- Base de datos persistente.
- Almacenamiento privado.
- Acceso mediante HTTPS cuando se publique el ambiente.
- Verificación de salud y trazabilidad de solicitudes.

La configuración local de desarrollo no debe confundirse con una arquitectura productiva de alta disponibilidad.

## 7. Conclusión

La operación del Sistema de Gestión Documental de ADMOSA requiere proteger de manera independiente la base de datos y los archivos, mantener respaldos recuperables y contar con mecanismos básicos de diagnóstico.

Las recomendaciones descritas permiten establecer una base operativa sencilla y ampliar los controles según el crecimiento y los requisitos institucionales.