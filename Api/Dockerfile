# Etapa base de ejecución (.NET 10 ASP.NET Runtime)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app

# Creamos los directorios de archivos públicos y privados con dueño $APP_UID (usuario no-root)
# para que FileService pueda escribir y los volúmenes Docker hereden los permisos correctos.
RUN mkdir -p /app/Almacenamiento/Privado/comprobantes /app/wwwroot/imagenes/productos \
    && chown -R $APP_UID:$APP_UID /app/Almacenamiento /app/wwwroot

USER $APP_UID
EXPOSE 8080

# Etapa de compilación
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Api/Api.csproj", "Api/"]
RUN dotnet restore "./Api/Api.csproj"
COPY . .
WORKDIR "/src/Api"
RUN dotnet build "./Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Etapa de publicación
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Imagen final
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Api.dll"]
