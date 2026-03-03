# Build Stage (Uses the SDK image to compile code)
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["SyncWorker.csproj", "./"]
RUN dotnet restore "SyncWorker.csproj"
COPY . .
RUN dotnet publish "SyncWorker.csproj" -c Release -o /app/publish

# Runtime Stage (Uses a lighter image just to run the app)
FROM mcr.microsoft.com/dotnet/runtime:9.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SyncWorker.dll"]