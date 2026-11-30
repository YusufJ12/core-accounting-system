FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY CoreAccounting.slnx ./
COPY src/CoreAccounting.Domain/CoreAccounting.Domain.csproj src/CoreAccounting.Domain/
COPY src/CoreAccounting.Application/CoreAccounting.Application.csproj src/CoreAccounting.Application/
COPY src/CoreAccounting.Infrastructure/CoreAccounting.Infrastructure.csproj src/CoreAccounting.Infrastructure/
COPY src/CoreAccounting.Api/CoreAccounting.Api.csproj src/CoreAccounting.Api/

RUN dotnet restore src/CoreAccounting.Api/CoreAccounting.Api.csproj

COPY src/ src/
RUN dotnet publish src/CoreAccounting.Api/CoreAccounting.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Install Noto CJK fonts for Simplified Chinese PDFs and curl for container healthcheck
RUN apt-get update \
    && apt-get install -y --no-install-recommends fonts-noto-cjk curl \
    && rm -rf /var/lib/apt/lists/*

ENV TZ=Asia/Jakarta
COPY --from=build --chown=$APP_UID:$APP_UID /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "CoreAccounting.Api.dll"]
