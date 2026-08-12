# Docker de NERQIA

La configuración base contiene frontend y API. El servicio n8n está aislado bajo el perfil opcional `automation` y no contiene workflows funcionales. Su imagen está fijada por digest para que el entorno sea reproducible; las actualizaciones deben revisarse y aplicarse deliberadamente.

SQL Server permanece en la instalación local existente para evitar duplicar o modificar un servicio funcional. La integración completa API-SQL se valida localmente con autenticación integrada de Windows.

Los contenedores Linux necesitan una cadena de conexión explícita para consultar SQL Server en el host. Si se requiere esa validación, copiar `.env.example` a `.env` y configurar localmente una credencial de desarrollo; `docker/.env` está excluido de Git.

Comandos:

```powershell
docker compose -f docker/compose.yml config
docker compose -f docker/compose.yml build api frontend
docker compose -f docker/compose.yml up api frontend
docker compose -f docker/compose.yml --profile automation up n8n
```
