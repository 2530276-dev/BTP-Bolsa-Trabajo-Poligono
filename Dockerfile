# BTP · Bolsa de Trabajo Polígono
# Imagen para publicar en Render (o cualquier servidor con Docker).
# Ver DESPLIEGUE.md, sección "Render + Neon".

# ---------- 1. Compilar ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS compilacion
WORKDIR /src

# Primero solo el proyecto, para que Docker reutilice los paquetes si no cambian
COPY BTP.Web/BTP.Web.csproj BTP.Web/
RUN dotnet restore BTP.Web/BTP.Web.csproj

COPY BTP.Web/ BTP.Web/
RUN dotnet publish BTP.Web/BTP.Web.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publicado

# ---------- 2. Ejecutar ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# Zona horaria de México para que las fechas y horas se guarden y muestren bien
RUN apt-get update \
    && apt-get install -y --no-install-recommends tzdata \
    && rm -rf /var/lib/apt/lists/*

ENV TZ=America/Mexico_City \
    ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false

COPY --from=compilacion /app/publicado .

EXPOSE 8080
ENTRYPOINT ["dotnet", "BTP.Web.dll"]
