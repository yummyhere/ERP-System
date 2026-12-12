FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends libfontconfig1 && rm -rf /var/lib/apt/lists/*
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["BeamTextileERP.Web/BeamTextileERP.Web.csproj", "BeamTextileERP.Web/"]
COPY ["BeamTextileERP.Shared/BeamTextileERP.Shared.csproj", "BeamTextileERP.Shared/"]
COPY ["BeamTextileERP.Application/BeamTextileERP.Application.csproj", "BeamTextileERP.Application/"]
COPY ["BeamTextileERP.Domain/BeamTextileERP.Domain.csproj", "BeamTextileERP.Domain/"]
COPY ["BeamTextileERP.Infrastructure/BeamTextileERP.Infrastructure.csproj", "BeamTextileERP.Infrastructure/"]
RUN dotnet restore "BeamTextileERP.Web/BeamTextileERP.Web.csproj"
COPY . .
RUN dotnet publish "BeamTextileERP.Web/BeamTextileERP.Web.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:80
ENV BeamTextileERP__DataDirectory=/tmp
ENTRYPOINT ["dotnet", "BeamTextileERP.Web.dll"]
