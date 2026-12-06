
# =====================================
# Stage 1: Build
# =====================================

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copy project file
COPY ["SchoolManagementSystem.Api.csproj", "./"]

# Restore dependencies
RUN dotnet restore "SchoolManagementSystem.Api.csproj"

# Copy the remaining project files
COPY . .

# Publish the application
RUN dotnet publish "SchoolManagementSystem.Api.csproj" \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false


# =====================================
# Stage 2: Runtime
# =====================================

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

# Copy published application
COPY --from=build /app/publish .

# Configure HTTP port
ENV ASPNETCORE_URLS=http://+:10000

EXPOSE 10000

# Start application
ENTRYPOINT ["dotnet", "SchoolManagementSystem.Api.dll"]
