# Etapa 1: Compilación con el SDK de .NET 10
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY MiWebAPI/*.csproj ./MiWebAPI/
RUN dotnet restore MiWebAPI/

COPY MiWebAPI/ ./MiWebAPI/
RUN dotnet publish MiWebAPI/ -c Release -o /app/publish --no-restore

# Etapa 2: Ejecución ligera en Linux (puerto 8080 de Cloud Run)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "TuriStar.dll"]