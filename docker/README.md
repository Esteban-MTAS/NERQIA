# Docker - NERQIA

La configuración Docker contiene los componentes principales de NERQIA:

- ASP.NET Core API
- Next.js frontend

## Ejecución

Definir una clave JWT segura antes de iniciar:

```powershell
$env:NERQIA_JWT_KEY="CLAVE_SEGURA_DE_AL_MENOS_32_CARACTERES"
docker compose -f docker\compose.yml config
docker compose -f docker\compose.yml build
docker compose -f docker\compose.yml up
```

API: http://localhost:5080

Frontend: http://localhost:3100

Health: http://localhost:5080/api/health
