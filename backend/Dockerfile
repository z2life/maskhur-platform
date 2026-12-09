# Build:  docker build -t maskhur-api -f backend/Dockerfile backend
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/Maskhur.Api/Maskhur.Api.csproj src/Maskhur.Api/
RUN dotnet restore src/Maskhur.Api/Maskhur.Api.csproj
COPY src/ src/
RUN dotnet publish src/Maskhur.Api/Maskhur.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
# Render gives the port in $PORT
ENV ASPNETCORE_ENVIRONMENT=Production
CMD ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} dotnet Maskhur.Api.dll"]
