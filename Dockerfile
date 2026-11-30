# https://hub.docker.com/_/microsoft-dotnet
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source

# restore first so the layer is cached while only source files change
COPY global.json BooksApi.csproj ./
RUN dotnet restore BooksApi.csproj

COPY . .
RUN dotnet publish BooksApi.csproj -c Release --no-restore -o /publish_output

# final stage/image
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT="Production"
EXPOSE 4000
COPY --from=build /publish_output/ /app

# non-root user shipped with the official .NET images (uid/gid 1654)
USER $APP_UID

ENTRYPOINT ["dotnet", "BooksApi.dll"]
