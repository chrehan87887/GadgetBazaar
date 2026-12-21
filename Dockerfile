# syntax=docker/dockerfile:1
# ---- Build stage: restore + publish with the .NET 10 SDK -------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files first so NuGet restore is cached between code changes.
COPY src/GadgetBazaar/GadgetBazaar.csproj src/GadgetBazaar/
RUN dotnet restore src/GadgetBazaar/GadgetBazaar.csproj

COPY src/GadgetBazaar/ src/GadgetBazaar/
RUN dotnet publish src/GadgetBazaar/GadgetBazaar.csproj \
    --configuration Release --no-restore --output /app/publish

# ---- Runtime stage: small ASP.NET Core 10 image, non-root user -------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Product image uploads are written under wwwroot/uploads at runtime.
RUN mkdir -p wwwroot/uploads/products && chown -R app:app /app
USER app

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_URLS=http://+:8080 \
    DatabaseProvider=SqlServer
EXPOSE 8080

ENTRYPOINT ["dotnet", "GadgetBazaar.dll"]
