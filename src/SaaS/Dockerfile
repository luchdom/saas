FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY . .
RUN dotnet publish src/SaaS/SaaS.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /var/lib/saas/data-protection-keys \
    && chown -R ${APP_UID}:${APP_UID} /var/lib/saas /app
COPY --chown=${APP_UID}:${APP_UID} --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

USER ${APP_UID}
ENTRYPOINT ["dotnet", "SaaS.dll"]
