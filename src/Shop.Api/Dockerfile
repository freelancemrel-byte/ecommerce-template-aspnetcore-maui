FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ../Shop.Core/Shop.Core.csproj Shop.Core/
COPY Shop.Api.csproj Shop.Api/
RUN dotnet restore Shop.Api/Shop.Api.csproj
COPY ../Shop.Core/ Shop.Core/
COPY . Shop.Api/
RUN dotnet publish Shop.Api/Shop.Api.csproj -c Release -o /app
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir -p /app/data
ENV ConnectionStrings__Default="Data Source=/app/data/shop.db"
EXPOSE 8080
ENTRYPOINT ["dotnet", "Shop.Api.dll"]
