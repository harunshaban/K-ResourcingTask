FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

# Copy project files and restore dependencies
COPY Claims/Claims.csproj Claims/
RUN --mount=type=cache,target=/root/.nuget/packages dotnet restore Claims/Claims.csproj

# Copy everything else and build
COPY Claims/ Claims/
RUN --mount=type=cache,target=/root/.nuget/packages dotnet publish Claims/Claims.csproj -c Release -o /app/publish

# Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
RUN apk add --no-cache icu-libs
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Claims.dll"]
