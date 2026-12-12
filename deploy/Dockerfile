FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY publish/ ./
USER $APP_UID
EXPOSE 8080 7777/udp
ENTRYPOINT ["dotnet", "game_vs_backend.dll"]
