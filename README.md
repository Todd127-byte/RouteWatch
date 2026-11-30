# RouteWatch — Performance Task 6

This submission contains the repaired RouteWatch desktop application, its xUnit verification suite, a Windows x64 self-contained publish, and the supplied HubLink local service.

## Features

- Retrieves shipment data from HubLink and validates the response before saving it.
- Stores shipments in SQLite under the composite identity `BranchCode + TrackingNumber`.
- Updates matching records without deleting records omitted by a later response.
- Keeps branch queries, filters, and summaries scoped to the selected branch.
- Filters the shipment table while keeping the summary counts based on all saved records for that branch.
- Exports the currently displayed records to escaped CSV.
- Keeps saved records available when HubLink is offline and after application restarts.
- Runs external refreshes asynchronously and prevents overlapping operations.

## Technology stack and prerequisites

- C# and .NET 10
- Avalonia UI and MVVM
- Entity Framework Core and SQLite
- xUnit
- A .NET 10 SDK to build or test the source solution
- Windows x64 to run the published desktop application

HubLink is optional for automated tests. The included HubLink Local Server is self-contained and can be used for manual refresh checks.

## Folder structure

- `Source/` — Visual Studio solution, RouteWatch.Core, and RouteWatch.Desktop.
- `Tests/` — xUnit project, the eight required test cases, shared test infrastructure, and fixtures. The solution references this project.
- `Published/win-x64/` — complete self-contained Windows x64 publish output.
- `HubLink-Local-Server/` — supplied server, launchers, and API reference.
- `Documentation/` — handout, test-case suite, setup guide, verification record, and AI assistance disclosure.

## Build and test

Run these commands from the `RouteWatch-Submission` directory:

```powershell
dotnet restore .\Source\RouteWatch.sln
dotnet build .\Source\RouteWatch.sln -c Release
dotnet test .\Source\RouteWatch.sln
```

The automated tests use fake HTTP responses and temporary SQLite databases. They do not require HubLink to be running.

## Run the desktop application from source

```powershell
dotnet run --project .\Source\RouteWatch.Desktop\RouteWatch.Desktop.csproj
```

The app loads `appsettings.json` from the application output folder. The supplied default is `http://127.0.0.1:5080` with branch `BR-001`. You can change the service address and branch in the window for the current session, or edit `Source/RouteWatch.Desktop/appsettings.json` before building. Branch codes use the format `BR-` followed by three digits.

Local shipment data is stored at `%LOCALAPPDATA%\RouteWatch-Student\shipments.db` and remains available after restart.

## Start the supplied HubLink server

1. Keep the complete `HubLink-Local-Server` folder beside this README.
2. Double-click `HubLink-Local-Server\Start-HubLink.cmd` and leave its window open.
3. Set the RouteWatch service address to `http://127.0.0.1:5080`, select branch `BR-001`, and choose **Refresh from service**.
4. Close the HubLink window when finished. If port 5080 is occupied, use `Start-HubLink-5081.cmd` and set the address to `http://127.0.0.1:5081`.

The API endpoints and test modes are documented in `HubLink-Local-Server/HubLink-Student-API-Reference.md`. Select **Use delay test (MA-01)** to exercise the controlled 10-second response.

## Publish the Windows x64 release

From the submission directory, run:

```powershell
dotnet publish .\Source\RouteWatch.Desktop\RouteWatch.Desktop.csproj -c Release -r win-x64 --self-contained true -o .\Published\win-x64
```

The published executable is `Published\win-x64\RouteWatch.Desktop.exe`. Keep the entire `Published\win-x64` folder together when distributing it; it contains the executable, runtime/native dependencies, configuration, and Avalonia assets.

For actual test results and manual acceptance details, see `Documentation/TEST-AND-VERIFICATION-RECORD.md`.
