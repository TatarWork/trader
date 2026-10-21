# ───────────── ЭТАП 1: СБОРКА ─────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/TraderBot.Web/TraderBot.Web.csproj", "src/TraderBot.Web/"]
COPY ["src/TraderBot.Infrastructure/TraderBot.Infrastructure.csproj", "src/TraderBot.Infrastructure/"]
COPY ["src/TraderBot.Application/TraderBot.Application.csproj", "src/TraderBot.Application/"]
COPY ["src/TraderBot.Domain/TraderBot.Domain.csproj", "src/TraderBot.Domain/"]

RUN dotnet restore "src/TraderBot.Web/TraderBot.Web.csproj"

COPY . .
WORKDIR "/src/src/TraderBot.Web"
RUN dotnet publish "TraderBot.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ───────────── ЭТАП 2: RUNTIME ─────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build --chown=app:app /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

USER app

ENTRYPOINT ["dotnet", "TraderBot.Web.dll"]