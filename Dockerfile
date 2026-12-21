FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY . .
RUN dotnet publish src/StagePilot.Web --configuration Release --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir /data && chown app:app /data
ENV Storage__Directory=/data
VOLUME /data
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "StagePilot.Web.dll"]
