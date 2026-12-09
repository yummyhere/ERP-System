FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 10000

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["BeamTextileERP.Web/BeamTextileERP.Web.csproj", "BeamTextileERP.Web/"]
COPY ["BeamTextileERP.Application/BeamTextileERP.Application.csproj", "BeamTextileERP.Application/"]
COPY ["BeamTextileERP.Domain/BeamTextileERP.Domain.csproj", "BeamTextileERP.Domain/"]
COPY ["BeamTextileERP.Infrastructure/BeamTextileERP.Infrastructure.csproj", "BeamTextileERP.Infrastructure/"]
RUN dotnet restore "BeamTextileERP.Web/BeamTextileERP.Web.csproj"
COPY . .
RUN dotnet publish "BeamTextileERP.Web/BeamTextileERP.Web.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:10000
ENV BeamTextileERP__DataDirectory=/app/Data
RUN mkdir -p /app/Data
ENTRYPOINT ["dotnet", "BeamTextileERP.Web.dll"]
