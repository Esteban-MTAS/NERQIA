# NERQIA

NERQIA es una plataforma web de gestión de citas y atención médica. Este repositorio contiene la arquitectura técnica base del proyecto; las historias de usuario y funcionalidades clínicas se implementarán por módulos a partir del Módulo 03.

## Arquitectura

```text
Next.js + TypeScript
        ↓
ASP.NET Core Web API
        ↓
Application / Domain / Infrastructure
        ↓
Entity Framework Core
        ↓
SQL Server
```

Componentes disponibles: ASP.NET Core Identity, registro público de pacientes, login/logout seguro con JWT, roles oficiales, Swagger/OpenAPI, NUnit y Selenium WebDriver. Docker, n8n y la futura integración oficial con WhatsApp permanecen preparados para sus módulos.

## Tecnologías y versiones base

- Node.js 24 LTS, npm y Next.js 16.
- TypeScript y React.
- .NET 10 LTS y ASP.NET Core Web API.
- Entity Framework Core 10 y SQL Server 2025.
- ASP.NET Core Identity.
- Swagger/OpenAPI.
- NUnit y Selenium WebDriver.
- Docker Desktop y Docker Compose.

## Estructura

```text
frontend/                       Next.js y TypeScript
backend/NERQIA.Api/             Composición, HTTP y Swagger
backend/NERQIA.Application/     Casos de uso y contratos
backend/NERQIA.Domain/          Modelos y reglas centrales
backend/NERQIA.Infrastructure/  EF Core, Identity e integraciones
tests/NERQIA.Tests/             Pruebas técnicas NUnit
tests/NERQIA.E2E.Tests/         Prueba técnica Selenium
n8n/workflows/                  Workflows futuros
docker/                         Docker Compose y configuración local
Documentacion/                  Entregables académicos oficiales
```

## Requisitos

- Node.js 24 LTS y npm.
- .NET SDK 10.0.302 o revisión compatible.
- SQL Server accesible para desarrollo.
- Docker Desktop para la validación contenerizada.
- Microsoft Edge para la prueba Selenium incluida.

## Configuración local

La configuración de desarrollo usa estos puertos:

- Frontend: `http://localhost:3100`.
- API: `http://localhost:5080`.
- Swagger: `http://localhost:5080/swagger`.
- SQL Server local: instancia predeterminada `localhost` con autenticación integrada.
- n8n opcional: `http://localhost:5678`.

El frontend admite `NEXT_PUBLIC_API_URL`. La API admite `ConnectionStrings__DefaultConnection`, `Jwt__Key` y orígenes CORS mediante configuración jerárquica de ASP.NET Core. `Jwt__Key` es obligatorio, debe tener al menos 32 caracteres y debe proporcionarse mediante variable de entorno o un almacén local de secretos; nunca debe versionarse.

Los archivos `.env` reales, credenciales, tokens y cadenas sensibles no se versionan. Los archivos `.env.example` solo documentan nombres de variables.

## Base de datos

Restaurar la herramienta local y aplicar migraciones:

```powershell
dotnet tool restore
dotnet ef database update `
  --project backend/NERQIA.Infrastructure `
  --startup-project backend/NERQIA.Api
```

La migración inicial contiene únicamente la infraestructura de Identity y los roles `Paciente`, `Medico` y `Administrador`. No crea usuarios ni contraseñas.

## Ejecutar el backend

```powershell
dotnet restore
$env:Jwt__Key = "<clave-local-segura-de-al-menos-32-caracteres>"
dotnet run --project backend/NERQIA.Api
Remove-Item Env:Jwt__Key
```

Validaciones técnicas:

- `GET http://localhost:5080/api/health`
- `GET http://localhost:5080/api/health/database`
- `http://localhost:5080/swagger`

## Ejecutar el frontend

```powershell
Set-Location frontend
npm install
npm run dev
```

Abrir `http://localhost:3100`. Las rutas funcionales del Módulo 03 son `/registro`, `/login` e `/inicio` (esta última requiere autenticación).

## Pruebas

Pruebas técnicas y unitarias:

```powershell
dotnet test
```

La prueba E2E usa Selenium Manager; no requiere descargar drivers manualmente. Para ejecutarla con el frontend activo:

```powershell
$env:NERQIA_E2E_BASE_URL = "http://localhost:3100"
dotnet test tests/NERQIA.E2E.Tests
Remove-Item Env:NERQIA_E2E_BASE_URL
```

## Docker

Validar y construir:

```powershell
docker compose -f docker/compose.yml config
docker compose -f docker/compose.yml build api frontend
docker compose -f docker/compose.yml up api frontend
```

n8n queda disponible como perfil opcional, sin workflows funcionales:

```powershell
docker compose -f docker/compose.yml --profile automation up n8n
```

SQL Server se mantiene local para no reemplazar una instalación funcional. Consultar `docker/README.md` antes de conectar la API contenerizada con SQL Server.

## Estado funcional

HU-01 (registro de paciente) y HU-02 (inicio de sesión, logout y acceso por roles) están implementadas. Catálogos médicos, citas, historial, ARS, paneles funcionales y WhatsApp permanecen fuera del Módulo 03.
