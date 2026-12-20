FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY CRDigital/CRDigital.csproj CRDigital/
COPY CRDigital.Core/CRDigital.Core.csproj CRDigital.Core/
COPY CRDigital.Application/CRDigital.Application.csproj CRDigital.Application/
COPY CRDigital.Infrastructure/CRDigital.Infrastructure.csproj CRDigital.Infrastructure/
RUN dotnet restore CRDigital/CRDigital.csproj
COPY . .
RUN dotnet publish CRDigital/CRDigital.csproj -c $BUILD_CONFIGURATION --no-restore -o /app/publish /p:UseAppHost=false

FROM build AS testes
RUN dotnet restore CRDigital.Tests/CRDigital.Tests.csproj
ENTRYPOINT ["dotnet", "test", "CRDigital.Tests/CRDigital.Tests.csproj", "-c", "Release", "--no-restore"]

FROM base AS final
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CRDigital.dll"]
