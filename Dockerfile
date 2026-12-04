FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY TicketEngine.slnx ./
COPY TicketEngine.Domain/TicketEngine.Domain.csproj TicketEngine.Domain/
COPY TicketEngine.Application/TicketEngine.Application.csproj TicketEngine.Application/
COPY TicketEngine.Infrastructure/TicketEngine.Infrastructure.csproj TicketEngine.Infrastructure/
COPY TicketEngine.API/TicketEngine.API.csproj TicketEngine.API/
RUN dotnet restore

COPY . .
RUN dotnet publish TicketEngine.API/TicketEngine.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "TicketEngine.API.dll"]
