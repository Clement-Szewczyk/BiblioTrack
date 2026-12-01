FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY BiblioTrack.ApiService/*.csproj BiblioTrack.ApiService/
COPY BiblioTrack.ServiceDefaults/*.csproj BiblioTrack.ServiceDefaults/
COPY BiblioTrack.Contracts/*.csproj BiblioTrack.Contracts/
RUN dotnet restore BiblioTrack.ApiService/BiblioTrack.ApiService.csproj
COPY . .
RUN dotnet publish BiblioTrack.ApiService/BiblioTrack.ApiService.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BiblioTrack.ApiService.dll"]
