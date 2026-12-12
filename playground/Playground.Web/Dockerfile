# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=true \
    NUGET_PACKAGES=/root/.nuget/packages

COPY ["Directory.Packages.props", "."]
COPY ["playground/Directory.Build.props", "playground/"]
COPY ["Directory.Build.props", "."]
COPY ["src/Directory.Build.props", "src/"]
COPY ["Directory.Build.targets", "."]
COPY ["src/Directory.Build.targets", "src/"]
COPY ["nuget.config", "."]
COPY ["*.sln*", "./"]

# Copy non-test .csproj files from the solution (excluding root eng/*) while preserving directory structure
RUN --mount=type=bind,target=/mnt/ctx \
    set -e && \
    # Debug: inspect working directory and raw solution project list
    # echo "PWD: $(pwd)" && \
    # echo "--- SLN LIST ---" && \
    # dotnet sln list && \
    # cho "--- COPYING ---" && \
    dotnet sln list \
      | tail -n +3 \
      | tr -d '\r' \
      | tr '\\' '/' \
      | grep -E '\.csproj$' \
      | grep -vE '^(\./)?eng(/|$)|(^|/)[^/]*Tests?\.csproj$|(^|/)[Tt]ests?(/|$)' \
      | while IFS= read -r proj; do \
          [ -z "$proj" ] && continue; \
          # Debug: verify each matched project exists in the build context
          # echo "Candidate: '$proj' | exists: $( [ -f "/mnt/ctx/$proj" ] && echo yes || echo no )"; \
          # Copy only existing project files from the build context
          if [ -f "/mnt/ctx/$proj" ]; then \
            mkdir -p "$(dirname "$proj")" && cp "/mnt/ctx/$proj" "$proj"; \
          fi; \
        done

RUN --mount=type=cache,id=nuget,target=$NUGET_PACKAGES \
    dotnet restore "playground/Playground.Web/Playground.Web.csproj"

COPY . .

WORKDIR "/src/playground/Playground.Web"

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN --mount=type=cache,id=nuget,target=$NUGET_PACKAGES \
    dotnet publish "./Playground.Web.csproj" \
    -c $BUILD_CONFIGURATION \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false \
    /p:NoWarn=IDE0055

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Playground.Web.dll"]
