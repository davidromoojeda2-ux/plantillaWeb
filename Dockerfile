# ==============================================================================
# Etapa 1: Compilación de Frontend (Tailwind CSS v4 y TypeScript con pnpm)
# ==============================================================================
FROM node:22-alpine AS frontend
WORKDIR /src/frontend

# Habilitar pnpm versión fijada
RUN npm install -g pnpm@12.11.2

# Copiar manifiestos de dependencias para aprovechar caché
COPY paginaWeb/package.json paginaWeb/pnpm-lock.yaml paginaWeb/pnpm-workspace.yaml* ./
RUN pnpm config set dangerously-allow-all-builds true && pnpm install --frozen-lockfile

# Copiar estilos y vistas para que el motor de Tailwind analice las clases CSS
COPY paginaWeb/Styles ./Styles
COPY paginaWeb/Views ./Views
COPY paginaWeb/Areas ./Areas
COPY paginaWeb/Components ./Components
COPY paginaWeb/ViewComponents ./ViewComponents
COPY paginaWeb/wwwroot ./wwwroot
COPY paginaWeb/Scripts ./Scripts

# Compilar CSS y scripts minificados para producción (los tipos y las pruebas los comprueba el CI)
RUN pnpm run build:css && pnpm run build:js

# ==============================================================================
# Etapa 2: Compilación y Publicación de .NET 10
# ==============================================================================
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar archivos de proyecto y restaurar dependencias NuGet (cacheable)
COPY ["Domain/Domain.csproj", "Domain/"]
COPY ["Application/Application.csproj", "Application/"]
COPY ["Infrastructure/Infrastructure.csproj", "Infrastructure/"]
COPY ["paginaWeb/paginaWeb.csproj", "paginaWeb/"]
COPY ["Worker/Worker.csproj", "Worker/"]

RUN dotnet restore "paginaWeb/paginaWeb.csproj" -r linux-x64

# Copiar el resto del código fuente
COPY Domain/ Domain/
COPY Application/ Application/
COPY Infrastructure/ Infrastructure/
COPY paginaWeb/ paginaWeb/
COPY Worker/ Worker/

# Inyectar el CSS y los scripts compilados en la etapa frontend
COPY --from=frontend /src/frontend/wwwroot/css/tailwind.css ./paginaWeb/wwwroot/css/tailwind.css
COPY --from=frontend /src/frontend/wwwroot/js/dist ./paginaWeb/wwwroot/js/dist

# Publicar los binarios de la aplicación optimizados para producción
RUN dotnet publish "paginaWeb/paginaWeb.csproj" \
    -c Release \
    -o /app/publish \
    -r linux-x64 \
    --self-contained false \
    -p:SkipTailwind=true \
    --no-restore

# ==============================================================================
# Etapa 3: Worker de trabajos en segundo plano (ADR-004, docs/operacion/worker.md)
#   docker build --target worker -t <imagen>-worker .
# Va antes de la etapa web para que la imagen por defecto (sin --target) siga siendo la web.
# ==============================================================================
FROM build AS worker-publish
RUN dotnet restore "Worker/Worker.csproj" -r linux-x64 \
    && dotnet publish "Worker/Worker.csproj" \
        -c Release \
        -o /app/worker \
        -r linux-x64 \
        --self-contained false \
        --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS worker
WORKDIR /app

ENV DOTNET_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

# El worker no expone HTTP: renueva /tmp/worker-alive cada 30 s mientras está vivo.
HEALTHCHECK --interval=30s --timeout=5s --start-period=60s --retries=3 \
    CMD test -n "$(find /tmp/worker-alive -mmin -2 2>/dev/null)" || exit 1

COPY --from=worker-publish /app/worker .

ENTRYPOINT ["dotnet", "Worker.dll"]

# ==============================================================================
# Etapa 4: Runtime de Producción (web, imagen por defecto)
# ==============================================================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Puerto estándar de ASP.NET Core en .NET 8/9/10
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 8080

# curl para la comprobación de salud (también la usa Dokploy en su configuración de Swarm)
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# El orquestador solo retira el contenedor anterior cuando este está sano.
# /health/live no consulta MongoDB: un corte breve de Atlas no debe reiniciar el contenedor.
HEALTHCHECK --interval=15s --timeout=5s --start-period=60s --retries=3 \
    CMD curl -fsS http://localhost:8080/health/live || exit 1

# Copiar la aplicación publicada
COPY --from=build /app/publish .

# Crear directorios para almacenamiento local de imágenes y documentos
RUN mkdir -p /app/wwwroot/uploads /app/storage/documents

ENTRYPOINT ["dotnet", "paginaWeb.dll"]
