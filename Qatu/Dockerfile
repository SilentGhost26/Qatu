FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /builder

COPY qatu.domain/qatu.domain.csproj qatu.domain/
COPY qatu.application/qatu.application.csproj qatu.application/
COPY qatu.infrastructure/qatu.infrastructure.csproj qatu.infrastructure/
COPY qatu.presentation/qatu.presentation.csproj qatu.presentation/

RUN dotnet restore qatu.presentation/qatu.presentation.csproj

COPY . .

RUN dotnet publish qatu.presentation/qatu.presentation.csproj \
    --no-restore \
    --configuration Release \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "qatu.presentation.dll"]