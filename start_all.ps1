Start-Process dotnet -ArgumentList "run --project .\ParkingApp.Api\ParkingApp.Api.csproj"
Start-Process dotnet -ArgumentList "run --project .\ParkingApp.Web\ParkingApp.Web.csproj"
Start-Process dotnet -ArgumentList "run --project .\ParkingApp.Client\ParkingApp.Client.csproj"
