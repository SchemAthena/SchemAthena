FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/Schemathena.App -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir /data && chown $APP_UID /data
ENV Schemathena__DataDirectory=/data \
    Urls=https://+:8443
VOLUME /data
EXPOSE 8443
USER $APP_UID
ENTRYPOINT ["dotnet", "schemathena.dll"]
