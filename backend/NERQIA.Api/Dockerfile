FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["backend/NERQIA.Api/NERQIA.Api.csproj", "backend/NERQIA.Api/"]
COPY ["backend/NERQIA.Application/NERQIA.Application.csproj", "backend/NERQIA.Application/"]
COPY ["backend/NERQIA.Domain/NERQIA.Domain.csproj", "backend/NERQIA.Domain/"]
COPY ["backend/NERQIA.Infrastructure/NERQIA.Infrastructure.csproj", "backend/NERQIA.Infrastructure/"]
RUN dotnet restore "backend/NERQIA.Api/NERQIA.Api.csproj"
COPY backend/ backend/
RUN dotnet publish "backend/NERQIA.Api/NERQIA.Api.csproj" \
    --configuration "$BUILD_CONFIGURATION" \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "NERQIA.Api.dll"]
