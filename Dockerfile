# Build stage: restore and publish the API with the .NET SDK image.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Project files first, so the restore layer is cached until a dependency changes.
COPY Directory.Packages.props ./
COPY src/AirportsAi.Api/AirportsAi.Api.csproj src/AirportsAi.Api/
COPY src/AirportsAi.Application/AirportsAi.Application.csproj src/AirportsAi.Application/
COPY src/AirportsAi.Contracts/AirportsAi.Contracts.csproj src/AirportsAi.Contracts/
COPY src/AirportsAi.Domain/AirportsAi.Domain.csproj src/AirportsAi.Domain/
COPY src/AirportsAi.Infrastructure/AirportsAi.Infrastructure.csproj src/AirportsAi.Infrastructure/
COPY src/AirportsAi.Presentation/AirportsAi.Presentation.csproj src/AirportsAi.Presentation/
RUN dotnet restore src/AirportsAi.Api/AirportsAi.Api.csproj
COPY src/ src/
RUN dotnet publish src/AirportsAi.Api/AirportsAi.Api.csproj -c Release -o /app --no-restore

# Run stage: the smaller ASP.NET runtime image, running as its built-in non-root user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
# Render sets PORT at run time; 8080 is the fallback for running the image locally.
ENV PORT=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "AirportsAi.Api.dll"]
