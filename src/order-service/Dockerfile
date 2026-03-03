# Build Stage (Uses the SDK image to compile code)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["ProductionOrderService.csproj", "./"]
RUN dotnet restore "ProductionOrderService.csproj"
COPY . .
RUN dotnet publish "ProductionOrderService.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ASPNet Stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_ENVIRONMENT=Production
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ProductionOrderService.dll"]