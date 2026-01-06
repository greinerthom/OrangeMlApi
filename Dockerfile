# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# restore
COPY ["OrangeMlApi.csproj", "./"]
RUN dotnet restore "./OrangeMlApi.csproj"

# build & publish
COPY . .
RUN dotnet publish "./OrangeMlApi.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .

# MUST MATCH FILE NAME EXACTLY (case-sensitive)
ENTRYPOINT ["dotnet", "OrangeMlApi.dll"]
