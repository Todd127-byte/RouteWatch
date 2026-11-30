# RouteWatch source solution

Open `RouteWatch.sln` in Visual Studio. It includes the Core, Desktop, and Tests projects; the xUnit project and fixtures are stored in the adjacent `../Tests` folder to keep the submission organized without duplicating them.

From the submission root, restore, build, and run tests with:

```powershell
dotnet restore .\Source\RouteWatch.sln
dotnet build .\Source\RouteWatch.sln
dotnet test .\Source\RouteWatch.sln
```

See the top-level `README.md` for application configuration, HubLink setup, and publishing instructions.
