# Test and Verification Record

**Verification date:** 2026-11-30 (Asia/Manila)  
**Environment:** Windows x64, OS build 10.0.26300  
**.NET SDK:** 10.0.401; MSBuild 18.9.11  
**Installed .NET runtime:** 10.0.12

## Build, test, and publish commands

The restore/build/test/publish commands below were run from the original `RouteWatch-Starter/` solution directory. The reorganized submission solution was then restored, built, and tested from the submission root after packaging.

| Command | Result |
|---|---|
| `dotnet restore RouteWatch.sln` | PASS — all projects restored; the final restore reported no package vulnerability warnings. |
| `dotnet build RouteWatch.sln` | PASS — Debug build, 0 warnings and 0 errors. |
| `dotnet test RouteWatch.sln` | PASS — 10 passed, 0 failed, 0 skipped (the eight required tests, a legacy database upgrade regression test, and the supplied example). |
| `dotnet build RouteWatch.sln -c Release` | PASS — Release build, 0 warnings and 0 errors. |
| `dotnet test RouteWatch.sln -c Release` | PASS — 10 passed, 0 failed, 0 skipped. |
| `dotnet publish .\RouteWatch.Desktop\RouteWatch.Desktop.csproj -c Release -r win-x64 --self-contained true -o .\publish\win-x64` | PASS — 243 files published, 114,408,084 bytes. |
| `dotnet build .\Source\RouteWatch.sln -c Release` from submission root | PASS — restructured solution build, 0 warnings and 0 errors. |
| `dotnet test .\Source\RouteWatch.sln` from submission root | PASS — all 10 tests passed, no skips. |
| `dotnet test .\Source\RouteWatch.sln -c Release` from submission root | PASS — final strengthened suite, 10 passed, 0 failed, 0 skipped. |

The starter's first restore reported a high severity advisory for transitive `Tmds.DBus.Protocol` 0.20.0. The desktop project now pins the patched 0.21.3 release; subsequent restore/build/test runs completed without that warning. See the [GitHub advisory](https://github.com/advisories/GHSA-xrw6-gwf8-vvr9).

## Automated cases

| Case | Test method | Result | Evidence checked |
|---|---|---|---|
| TC-01 | `TC01_ValidApiResponseIsSavedAndUnexpectedBranchIsRejected` | PASS | Requested branch and endpoint, both fixture records and fields, UTC offsets, and unchanged records after a BR-002 payload was returned for BR-001. |
| TC-02 | `TC02_HttpFailureReportsFailureAndPreservesSavedRecords` | PASS | HTTP 503 raised a failure rather than being interpreted as an empty success; IDs and all shipment values were unchanged. |
| TC-03 | `TC03_InvalidJsonReportsFailureAndPreservesExistingInformation` | PASS | `invalid.json` raised a malformed-data failure; existing saved values remained queryable and unchanged. |
| TC-04 | `TC04_RefreshIsIdempotentAndRetainsOmittedShipments` | PASS | Repeated refresh stayed at two records; update changed TRACK-01, inserted TRACK-03, retained TRACK-02; empty response removed nothing; in-memory identities and the SQLite unique composite constraint were verified. |
| TC-05 | `TC05_BranchesKeepSeparateTrackingRecordsAndBranchScopedSummaries` | PASS | BR-001 and BR-002 each retained their own TRACK-01; branch queries, filters, and summary counts remained scoped. |
| TC-06 | `TC06_FilterChangesDisplayButSummaryCountsWholeBranch` | PASS | InTransit displayed only TRACK-02; total and all status counts stayed at the complete branch values; All restored both rows. |
| TC-07 | `TC07_CsvExportPreservesSubsetOrderValuesAndEscapesSpecialFields` | PASS | TextFieldParser validated exact header and order, rows selected by the InTransit filter, UTC timestamps, commas, quotes, CR/LF preservation, and CSV quoting. |
| TC-08 | `TC08_ShipmentsPersistAcrossSeparateDatabaseContexts` | PASS | A new context on the same file-backed SQLite database read both saved records and their branch/field values. |
| Additional migration regression | `LegacyDatabaseUpgradeKeepsLatestDuplicateAndEnforcesIdentityIndex` | PASS | Started from an older non-unique SQLite index containing duplicate identities; initialization retained the last inserted values and installed the unique composite index. |
| Example | `FakeHandlerReturnsTheConfiguredReply` | PASS | Separate non-assessed supplied example. |

**Totals:** 10 passed, 0 failed, 0 skipped. All eight mandatory cases were discovered and executed.

## Manual acceptance

| Check | Method and actual result | Status |
|---|---|---|
| MA-01 — Responsive external operations | Started the supplied `HubLink.Api.exe` on `http://127.0.0.1:5080`. The published app loaded five BR-001 shipments and showed Pending 1, InTransit 2, Delivered 1, Exception 1. During the controlled delay, the UI showed the loading message; the status dropdown remained interactive while Load, Refresh, Export, and the delay checkbox were disabled. Clicking the disabled Refresh control did not start an overlapping request. HubLink logs showed two completed 10-second delay requests corresponding to two deliberate attempts. With the service address changed to unused port 5099, refresh displayed a connection-refused error while keeping all five saved rows and counts visible. | PASS — performed on Windows x64. |
| MA-02 — Self-contained release | Launched `RouteWatch.Desktop.exe` directly from the published directory, outside Visual Studio. The app loaded its adjacent `appsettings.json`, refreshed five records from HubLink, displayed them, then was closed and relaunched; all five records loaded from SQLite after restart. The package contained 243 files, including the executable, `appsettings.json`, runtime configuration, dependencies, `coreclr.dll`, `hostfxr.dll`, `e_sqlite3.dll`, Avalonia assemblies, and native assets. | PASS on this Windows x64 host. |
| MA-02 — No separately installed runtime | This computer has .NET Runtime 10.0.12 installed. A clean Windows x64 machine without a .NET runtime was not available for an independent launch check. | NOT VERIFIED. |

## Limitations and remaining work

- The published application ran on Windows x64, but runtime independence has not been independently checked on a machine without .NET installed. Do not treat that clean-machine check as completed.
- When upgrading an older database whose branch/tracking index is non-unique, duplicate identity rows are collapsed to the last inserted row (highest `Id`) before the unique index is applied. The migration regression test verifies this behavior.
- No other known implementation or test failures remain from the verification performed here.
- Enter both student names in `AI-ASSISTANCE-DISCLOSURE.md` before submission.
