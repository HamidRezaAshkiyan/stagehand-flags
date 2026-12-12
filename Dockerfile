FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/Contracts/Stagehand.Contracts.csproj src/Contracts/
COPY src/Modules/FeatureFlags/Stagehand.Modules.FeatureFlags.csproj src/Modules/FeatureFlags/
COPY src/Modules/Identity/Stagehand.Modules.Identity.csproj src/Modules/Identity/
COPY src/Modules/Dashboard/Stagehand.Modules.Dashboard.csproj src/Modules/Dashboard/
COPY src/Web/Stagehand.Web.csproj src/Web/
RUN dotnet restore src/Web/Stagehand.Web.csproj
COPY src/ src/
RUN dotnet publish src/Web/Stagehand.Web.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir /keys && chown "$APP_UID" /keys
ENV Access__DataProtectionPath=/keys
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Stagehand.Web.dll"]
