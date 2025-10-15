# Base runtime image
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 1010 1011

# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# 1. First copy just project files for better layer caching
COPY ["DatabaseMigrationLib/DatabaseMigrationLib.csproj", "DatabaseMigrationLib/"]
COPY ["DbMigrationRunner/DbMigrationRunner.csproj", "DbMigrationRunner/"]
COPY ["DbMigrationRunner/Scripts/Task", "/staging/Scripts/Task"]

# 2. Restore dependencies
RUN dotnet restore "./DbMigrationRunner/DbMigrationRunner.csproj"

# 3. Copy remaining source
COPY DbMigrationRunner/ DbMigrationRunner/
COPY DatabaseMigrationLib/ DatabaseMigrationLib/
COPY MicroServices.DataAccess/ MicroServices.DataAccess/

# 4. Build
WORKDIR "/src/DbMigrationRunner"
RUN dotnet build "./DbMigrationRunner.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Publish stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./DbMigrationRunner.csproj" -c $BUILD_CONFIGURATION -o /app/dbmigration_publish /p:UseAppHost=false

# Final stage
FROM base AS final
WORKDIR /app

# Copy published app
COPY --from=publish /app/dbmigration_publish .

# Copy scripts from the build context (correct path)
COPY --from=build /staging/Scripts/Task /app/Scripts/TaskService

# Verify directory structure (optional, for debugging)
RUN ls -la /app/Scripts && \
    ls -la /app/Scripts/TaskService

ENTRYPOINT ["dotnet", "DbMigrationRunner.dll"]