@echo off
cd /d "%~dp0EventHallBooking"
set ASPNETCORE_ENVIRONMENT=Development
set DOTNET_ENVIRONMENT=Development
echo Venuora - starts the local website using your existing database.
echo Stop the previous server first. Press Ctrl+C to stop this one.
dotnet run --no-launch-profile -- --urls http://localhost:5195 --OpenVenuora true
pause
