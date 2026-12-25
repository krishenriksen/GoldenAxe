FROM mcr.microsoft.com/dotnet/sdk:8.0-bookworm-slim AS build
RUN apt-get update && apt-get install -y --no-install-recommends python3-pil nodejs \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /src
COPY Browser/Browser.csproj Browser/
COPY GoldenAxe/GameSources.props GoldenAxe/
RUN dotnet restore Browser/Browser.csproj
COPY BrowserServer/ BrowserServer/
RUN dotnet publish BrowserServer -c Release -o /server
COPY GoldenAxe/ GoldenAxe/
COPY Browser/ Browser/
RUN python3 Browser/pack.py && dotnet publish Browser/Browser.csproj --no-restore -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:8.0-bookworm-slim
WORKDIR /app
COPY --from=build /server/ ./
COPY --from=build /out/wwwroot/ ./wwwroot/
USER $APP_UID
ENTRYPOINT ["dotnet", "BrowserServer.dll"]
