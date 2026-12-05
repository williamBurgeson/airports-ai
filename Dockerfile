# Build stage: restore and publish the server with the .NET SDK image.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/AirportsAi.Server/AirportsAi.Server.csproj src/AirportsAi.Server/
RUN dotnet restore src/AirportsAi.Server/AirportsAi.Server.csproj
COPY src/ src/
RUN dotnet publish src/AirportsAi.Server/AirportsAi.Server.csproj -c Release -o /app --no-restore

# Run stage: the smaller ASP.NET runtime image, running as its built-in non-root user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
# Render sets PORT at run time; 8080 is the fallback for running the image locally.
ENV PORT=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "AirportsAi.Server.dll"]
