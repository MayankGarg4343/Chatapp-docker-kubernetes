
# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY ChatApp.Api/ChatApp.Api.csproj ChatApp.Api/

RUN dotnet restore ChatApp.Api/ChatApp.Api.csproj

COPY ChatApp.Api/ ChatApp.Api/

WORKDIR /src/ChatApp.Api

RUN dotnet build ChatApp.Api.csproj -c Release -o /app/build --no-restore


# Stage 2: Publish
FROM build AS publish

RUN dotnet publish ChatApp.Api.csproj -c Release -o /app/publish --no-restore


# Stage 3: Final runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080

COPY --from=publish /app/publish .

USER $APP_UID

EXPOSE 8080

ENTRYPOINT ["dotnet", "ChatApp.Api.dll"]
