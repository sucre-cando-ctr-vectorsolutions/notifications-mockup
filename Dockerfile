# ── Stage 1: build ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution & project files first so layer caching works for NuGet restore
COPY notifications.sln ./
COPY src/Application/Application.csproj   src/Application/
COPY src/Infrastructure/Infrastructure.csproj src/Infrastructure/
COPY src/Api/Api.csproj                   src/Api/

RUN dotnet restore src/Api/Api.csproj

# Copy remaining source
COPY src/ src/
COPY data/ data/

WORKDIR /src/src/Api
RUN dotnet publish -c Release -o /app/publish --no-restore

# Belt-and-suspenders: ensure schema.gql is always in the publish output
# even if the CopyToPublishDirectory MSBuild property is missed.
RUN cp /src/data/schema.gql /app/publish/schema.gql

# ── Stage 2: runtime ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime

WORKDIR /app

# Non-root user for security
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser

COPY --from=build /app/publish .

# schema.gql is copied next to the assembly by the .csproj <None> item
# Confirm it's present at runtime (fails fast if missing)
RUN test -f schema.gql || (echo "ERROR: schema.gql not found in publish output" && exit 1)

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "Api.dll"]
