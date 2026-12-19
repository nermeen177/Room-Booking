# Build context is the backend/ folder (see docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so this layer is cached until the project file changes.
COPY RoomBooking.Api/RoomBooking.Api.csproj RoomBooking.Api/
RUN dotnet restore RoomBooking.Api/RoomBooking.Api.csproj

COPY RoomBooking.Api/ RoomBooking.Api/
RUN dotnet publish RoomBooking.Api/RoomBooking.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .

# The SQLite file lives on a volume so bookings survive container restarts.
ENV ConnectionStrings__Default="Data Source=/data/roombooking.db"
VOLUME /data

EXPOSE 8080
ENTRYPOINT ["dotnet", "RoomBooking.Api.dll"]
