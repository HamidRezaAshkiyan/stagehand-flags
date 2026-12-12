FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/Core/Stagehand.Core.csproj src/Core/
COPY src/UseCases/Stagehand.UseCases.csproj src/UseCases/
COPY src/Infrastructure/Stagehand.Infrastructure.csproj src/Infrastructure/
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
