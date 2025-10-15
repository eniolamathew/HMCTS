# Base image for runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 4000
EXPOSE 4001

# Build image
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Ensure Directory.Build.props is present so CopyToPublishDirectory settings are honored
COPY ["Directory.Build.props", "./"]

# Copy only csproj files for restore
COPY ["Task/Task.csproj", "Task/"]
COPY ["MicroServices.DataAccess/MicroServices.DataAccess.csproj", "MicroServices.DataAccess/"]
COPY ["MicroServices.API/MicroServices.API.csproj", "MicroServices.API/"]

# Restore dependencies
RUN dotnet restore "./Task/Task.csproj"

# Copy source code (all projects)
COPY Task/ Task/
COPY MicroServices.DataAccess/ MicroServices.DataAccess/
COPY MicroServices.API/ MicroServices.API/

# Build Task project
WORKDIR "/src/Task"
RUN dotnet build "./Task.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Publish Task project
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Task.csproj" -c $BUILD_CONFIGURATION -o /app/task_publish /p:UseAppHost=false

# Final image
FROM base AS final
WORKDIR /app
COPY --from=publish /app/task_publish .
ENTRYPOINT ["dotnet", "Task.dll"]
