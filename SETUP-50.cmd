@echo off
cd /d "%~dp0EventHallBooking"
set ASPNETCORE_ENVIRONMENT=Development
set DOTNET_ENVIRONMENT=Development
echo Venuora - checks your existing EventHallBookingDB and adds demo halls up to 50.
echo Stop the previous server first. Press Ctrl+C to stop this one.
dotnet run --no-launch-profile -- --urls http://localhost:5195 --VenuoraSetup true
pause
