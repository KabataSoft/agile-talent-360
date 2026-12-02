# Etapa 1: Construcción
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/AgileTalent360.WebApi/AgileTalent360.WebApi.csproj", "src/AgileTalent360.WebApi/"]
RUN dotnet restore "src/AgileTalent360.WebApi/AgileTalent360.WebApi.csproj"

COPY . .
WORKDIR "/src/src/AgileTalent360.WebApi"
RUN dotnet build "AgileTalent360.WebApi.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "AgileTalent360.WebApi.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Etapa 2: Imagen Final Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Instalar curl para la comprobación de salud en Docker
USER root
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Crear usuario seguro sin privilegios de root
RUN adduser --disabled-password --home /app --gecos '' appuser \
    && mkdir -p /var/agile-talent/keys \
    && chown -R appuser /app /var/agile-talent \
    && chmod 700 /var/agile-talent/keys
USER appuser

COPY --from=publish /app/publish .

EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000

ENTRYPOINT ["dotnet", "AgileTalent360.WebApi.dll"]
