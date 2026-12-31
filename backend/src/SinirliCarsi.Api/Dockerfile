FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/SinirliCarsi.Domain/SinirliCarsi.Domain.csproj src/SinirliCarsi.Domain/
COPY src/SinirliCarsi.Application/SinirliCarsi.Application.csproj src/SinirliCarsi.Application/
COPY src/SinirliCarsi.Infrastructure/SinirliCarsi.Infrastructure.csproj src/SinirliCarsi.Infrastructure/
COPY src/SinirliCarsi.Api/SinirliCarsi.Api.csproj src/SinirliCarsi.Api/
RUN --mount=type=cache,id=sinirli-carsi-nuget,target=/root/.nuget/packages dotnet restore src/SinirliCarsi.Api/SinirliCarsi.Api.csproj
COPY . .
RUN --mount=type=cache,id=sinirli-carsi-nuget,target=/root/.nuget/packages dotnet publish src/SinirliCarsi.Api/SinirliCarsi.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
USER root
RUN mkdir -p /app/wwwroot/uploads/products && chown -R $APP_UID:$APP_UID /app/wwwroot

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "SinirliCarsi.Api.dll"]
