# syntax=docker/dockerfile:1
#
# Imagem da TaskHub API, em dois estágios: o SDK compila e publica; só o runtime ASP.NET
# vai para a imagem final, que fica menor e sem compilador nem código-fonte.
# Contexto de build: a raiz do repositório (veja docker-compose.yml).

FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

# Primeiro só os arquivos de projeto: enquanto as dependências não mudam, a camada do restore
# vem do cache e alterações no código não baixam os pacotes de novo.
COPY global.json Directory.Build.props .editorconfig ./
COPY src/TaskHub.Domain/TaskHub.Domain.csproj src/TaskHub.Domain/
COPY src/TaskHub.Application/TaskHub.Application.csproj src/TaskHub.Application/
COPY src/TaskHub.Infrastructure/TaskHub.Infrastructure.csproj src/TaskHub.Infrastructure/
COPY src/TaskHub.Api/TaskHub.Api.csproj src/TaskHub.Api/
RUN dotnet restore src/TaskHub.Api/TaskHub.Api.csproj

COPY src/ src/
RUN dotnet publish src/TaskHub.Api/TaskHub.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app

# A imagem já define a porta 8080 (ASPNETCORE_HTTP_PORTS) e o usuário sem privilégios "app".
ENV ASPNETCORE_ENVIRONMENT=Production

# O .NET procura a biblioteca GSSAPI (Kerberos) ao abrir conexões de rede; sem ela, o Alpine
# registra um erro falso a cada inicialização.
RUN apk add --no-cache krb5-libs

COPY --from=build /app/publish .

USER $APP_UID
EXPOSE 8080

# wget vem no BusyBox do Alpine; a imagem não precisa de curl só para o health check.
HEALTHCHECK --interval=15s --timeout=3s --start-period=20s --retries=3 \
    CMD wget -qO- http://localhost:8080/health/ready > /dev/null || exit 1

ENTRYPOINT ["dotnet", "TaskHub.Api.dll"]
