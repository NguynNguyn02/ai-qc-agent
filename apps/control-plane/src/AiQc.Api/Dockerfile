FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
ENV ASPNETCORE_HTTP_PORTS=80
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/AiQc.Api/AiQc.Api.csproj", "src/AiQc.Api/"]
COPY ["src/AiQc.Application/AiQc.Application.csproj", "src/AiQc.Application/"]
COPY ["src/AiQc.Domain/AiQc.Domain.csproj", "src/AiQc.Domain/"]
COPY ["src/AiQc.Infrastructure/AiQc.Infrastructure.csproj", "src/AiQc.Infrastructure/"]
COPY ["src/AiQc.Core/AiQc.Core.csproj", "src/AiQc.Core/"]
RUN dotnet restore "src/AiQc.Api/AiQc.Api.csproj"
COPY . .
WORKDIR "/src/src/AiQc.Api"
RUN dotnet build "AiQc.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "AiQc.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "AiQc.Api.dll"]
