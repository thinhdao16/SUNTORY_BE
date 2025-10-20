# Stage 1: Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copy solution file and restore dependencies
COPY CoreV2.sln ./
COPY CoreV2.Application/*.csproj ./CoreV2.Application/
COPY CoreV2.Domain/*.csproj ./CoreV2.Domain/
COPY CoreV2.Infrastructure/*.csproj ./CoreV2.Infrastructure/
COPY CoreV2.MVC/*.csproj ./CoreV2.MVC/
COPY CoreV2.Persistence/*.csproj ./CoreV2.Persistence/

RUN dotnet restore

# Copy all source code and build the application
COPY . ./

RUN if [ -f real-config.json ]; then \
  cp real-config.json ./CoreV2.MVC/appsettings.json; \
fi

RUN dotnet publish CoreV2.MVC/CoreV2.MVC.csproj -c Release -o /out

# Copy image and Template Email
COPY CoreV2.MVC/Files /out/Files
COPY https/https-dev-cert.pfx /out/https-dev-cert.pfx

# Stage 2: Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Copy compiled app from build stage
COPY --from=build /out ./

# Copy HTTPS developer certificate
RUN mkdir /https
COPY --from=build /out/https-dev-cert.pfx /https/https-dev-cert.pfx

# Expose necessary ports
EXPOSE 5209 5985 7005

# Set environment variables (values will come from .env file via docker-compose)
ENV ASPNETCORE_ENVIRONMENT=${ASPNETCORE_ENVIRONMENT}
ENV ASPNETCORE_Kestrel__Certificates__Default__Path=${ASPNETCORE_Kestrel__Certificates__Default__Path}
ENV ASPNETCORE_Kestrel__Certificates__Default__Password=${ASPNETCORE_Kestrel__Certificates__Default__Password}

# Set the entry point for the container
ENTRYPOINT ["dotnet", "CoreV2.MVC.dll"]
