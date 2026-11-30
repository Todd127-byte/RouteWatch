# RouteWatch Student Setup and Verification Guide

## Requirements

Use Windows x64, a .NET 10 SDK, and Visual Studio with .NET desktop development support or the .NET CLI. Restore packages from the configured NuGet source. The supplied application is an existing starter; do not rebuild it from scratch. The package also includes a self-contained local HubLink service for manual refresh and MA-01; it is not required for the automated tests.

Open `RouteWatch-Starter/RouteWatch.sln`, or in PowerShell:

```powershell
Set-Location '<folder-containing-this-guide>\RouteWatch-Starter'
dotnet restore RouteWatch.sln
dotnet build RouteWatch.sln
dotnet test RouteWatch.sln
dotnet run --project RouteWatch.Desktop
```

Replace the placeholder with your actual folder path. Eight skipped placeholders initially indicate incomplete tests, not passing verification. The `RouteWatch.Tests` project provides `FakeHttpHandler`, `TestEnvironment`, fixture files, and temporary SQLite options as optional aids. `ExampleHttpHandlerTest.cs` is a small, non-assessed Arrange-Act-Assert example that shows a fake response without solving a published test case. Its passing result does not count as completion of TC-01 through TC-08. Use the separate Test Case Suite for preconditions and expected behavior. Tests must run without a live API, use independent temporary data, and assert real behavior.

## Application configuration

The desktop app reads `appsettings.json` next to the executable at startup. `ApiBaseAddress` is the service base URL and `DefaultBranch` is the starting branch. The address and branch may also be edited in the window for the current session. Select **Load saved** to browse local data, or **Refresh from service** to retrieve and synchronize it. Changing a textbox alone does not reload records.

## Start the included HubLink service

1. Extract the complete student package to a normal folder. Open `HubLink-Local-Server` and double-click `Start-HubLink.cmd`. Keep that window open.
2. Open `http://127.0.0.1:5080/api/shipments?branchCode=BR-001` in a browser. A JSON response with five shipments confirms the local service is responding.
3. In RouteWatch, use `http://127.0.0.1:5080` as **Service address** and `BR-001` as **Branch code**, then select **Refresh from service**.
4. Close the HubLink window or press Ctrl+C in it when finished. Each computer that uses `127.0.0.1` must run its own copy; the service does not depend on the university LAN.

If port 5080 is occupied, use `Start-HubLink-5081.cmd` instead and replace `5080` with `5081` in the browser and RouteWatch addresses. See `HubLink-Local-Server/START-HERE.txt` and `HubLink-Student-API-Reference.md` in that folder for details. The included server needs no separately installed .NET runtime, but building RouteWatch still needs the SDK and package restore. Once downloaded and extracted, the server itself works offline.

Local data is stored under `%LOCALAPPDATA%\RouteWatch-Student\shipments.db`. Test databases created by the supplied helpers use separate temporary directories. Configure a clean copy or back up local records before deliberately resetting data; do not remove another person's data.

## MA-01: using the supplied delay test

This diagnostic control supports the existing manual acceptance check; it is not an additional graded feature. Start the included local HubLink service as described above, set **Service address** to `http://127.0.0.1:5080` (or port 5081 if you used the alternative launcher), and enter a valid branch. Students do not need to build or modify the API.

1. Select **Use delay test (MA-01)** and click **Refresh from service**. The app sends the selected branch to `/api/test/shipments` with `mode=delay`; HubLink waits about 10 seconds before responding. The app's HTTP timeout is 15 seconds by default.
2. While the status indicates a delay test is in progress, open the status filter or otherwise interact with the window. Observe that the app remains responsive and prevents overlapping refreshes. Check the completion or failure message and saved records afterward.
3. Clear **Use delay test (MA-01)** to return to the normal `/api/shipments` endpoint for later refreshes. The control starts unchecked each time the application opens.

If the service is not running or the port is incorrect, the delay cannot be demonstrated; check its window and the address. For the separate unavailable-service check, stop your own local HubLink service or use an unused local port, then verify the failure message and previously saved data. Restart the service afterward. The starter contains defects that can affect data during repeated refreshes; test on disposable data and identify any failures in your record.

## Publish for Windows x64

After repairs and testing, from the starter solution directory:

```powershell
dotnet publish .\RouteWatch.Desktop\RouteWatch.Desktop.csproj `
    -c Release -r win-x64 --self-contained true -o .\publish\win-x64
```

Copy or move the **entire** published directory as needed, not just the executable. Run `RouteWatch.Desktop.exe` outside Visual Studio. Check that `appsettings.json`, runtime/native dependencies, and required assets are present, and verify the essential workflows. A Windows x64 machine without a separately installed .NET runtime is the strongest check. The command may require a package restore and network access to obtain runtime packs.

## Verification record

Record the test command, results for TC-01 through TC-08, and how MA-01 and MA-02 were checked. Identify incomplete work honestly. A successful build or skipped tests alone do not demonstrate correct application behavior.
