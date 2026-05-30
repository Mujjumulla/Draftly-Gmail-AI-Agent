# ── Stage 1: Build ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files first (for better Docker layer caching)
COPY ["src/Draftly.API/Draftly.API.csproj",             "src/Draftly.API/"]
COPY ["src/Draftly.Application/Draftly.Application.csproj", "src/Draftly.Application/"]
COPY ["src/Draftly.Core/Draftly.Core.csproj",           "src/Draftly.Core/"]
COPY ["src/Draftly.Infrastructure/Draftly.Infrastructure.csproj", "src/Draftly.Infrastructure/"]

# Restore NuGet packages
RUN dotnet restore "src/Draftly.API/Draftly.API.csproj"

# Copy all source code
COPY . .

# Build the project
WORKDIR "/src/src/Draftly.API"
RUN dotnet build "Draftly.API.csproj" -c Release -o /app/build

# ── Stage 2: Publish ─────────────────────────────────────────────────────────
FROM build AS publish
RUN dotnet publish "Draftly.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ── Stage 3: Final Runtime Image ─────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Expose port
EXPOSE 8080

# Copy published output from publish stage
COPY --from=publish /app/publish .

# Run the app
ENTRYPOINT ["dotnet", "Draftly.API.dll"]