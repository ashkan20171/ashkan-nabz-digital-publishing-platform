FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY backend/src/Nabz.Api/Nabz.Api.csproj backend/src/Nabz.Api/
RUN dotnet restore backend/src/Nabz.Api/Nabz.Api.csproj
COPY backend/src/ backend/src/
RUN dotnet publish backend/src/Nabz.Api/Nabz.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
RUN apt-get update && apt-get install -y --no-install-recommends chromium fonts-noto-core fonts-noto-extra \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 ASPNETCORE_ENVIRONMENT=Production Pdf__ChromiumPath=/usr/bin/chromium
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Nabz.Api.dll"]
