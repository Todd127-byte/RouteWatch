# RouteWatch Test Case Suite

Implement all eight automated cases with xUnit. Each case must arrange independent data, exercise the application, and assert observable outcomes. Use fake HTTP responses and a fresh temporary SQLite database; no live HubLink server is required. Fixture names below are examples; add equivalent valid inputs to test general behavior. The starter contains test helpers and skipped placeholders, not completed tests. Remove a placeholder's skip only when you have implemented meaningful assertions.

## TC-01 - Valid API Response Processing

**Preconditions:** An empty temporary database and a fake successful HTTP response.  
**Input:** `branch-001.json` for `BR-001`.  
**Expected:** A real application refresh requests the selected branch and stores both shipments with their identifiers, branch, locations, statuses, and UTC timestamps intact.  
**Verification:** Assert the requested branch and each stored field. Also verify that a response for a different branch is rejected without modifying existing data.

## TC-02 - HTTP Failure Preservation

**Preconditions:** Save known valid branch records.  
**Input:** A fake unsuccessful HTTP response for a subsequent refresh; its response body may contain a valid empty shipment payload.  
**Expected:** Refresh reports failure and the previously saved records remain unchanged.  
**Verification:** Assert the failure and compare persisted identifiers and values before and after.

## TC-03 - Invalid JSON Recovery

**Preconditions:** Save known valid branch records.  
**Input:** A successful HTTP response containing `invalid.json`.  
**Expected:** Refresh reports invalid data and does not change stored records.  
**Verification:** Assert the failure and compare persisted records before and after.

## TC-04 - Idempotent Synchronization

**Preconditions:** An empty temporary database and fake successful responses.  
**Input:** Refresh `branch-001.json` twice, then `branch-001-update.json`; also try `empty-001.json`.  
**Expected:** Repetition creates no duplicates. The updated `TRACK-01` replaces its previous values, a new `TRACK-03` is inserted, and an omitted `TRACK-02` remains. The empty response deletes nothing.  
**Verification:** Assert counts, unique branch/tracking identities, updated fields and timestamp, and retained records after each step.

## TC-05 - Branch Isolation

**Preconditions:** A temporary database with saved records from two branches.  
**Input:** `branch-001.json` and `branch-002.json`, which both contain `TRACK-01`.  
**Expected:** Each query returns only its selected branch, including its own `TRACK-01`; filters and summaries also use only that branch's records.  
**Verification:** Assert branch-specific identifiers, fields, counts, and summary values.

## TC-06 - Filtering and Summary Accuracy

**Preconditions:** Persist a known branch collection with multiple statuses.  
**Input:** The two BR-001 records and an `InTransit` filter.  
**Expected:** Only the matching shipment is displayed; the summary still represents the complete branch collection. `All` restores the complete list.  
**Verification:** Assert displayed identifiers and total and per-status counts before and after changing the filter.

## TC-07 - CSV Export Correctness

**Preconditions:** Create a displayed subset containing fields with commas and quotation marks; include a newline in a field as an additional check.  
**Input:** Export that subset using application behavior.  
**Expected:** Exactly the selected rows appear with columns `TrackingNumber,Origin,Destination,Status,LastUpdatedUtc` in that order; values and UTC timestamps are preserved, and CSV special characters are correctly escaped.  
**Verification:** Parse the CSV as CSV and assert its header and values, rather than splitting a row at every comma.

## TC-08 - Persistence Across Application Sessions

**Preconditions:** Use a temporary file-backed SQLite database.  
**Input:** Save a valid response, dispose the original database context or service, and open the same database again.  
**Expected:** The saved branch records and fields remain available.  
**Verification:** Query through a new context or service and assert the persisted values.

## Manual acceptance

**MA-01 - Responsive External Operations:** Start the included local HubLink service and use the optional **Use delay test (MA-01)** control to start a controlled delayed refresh, then interact with the interface while waiting. Confirm a loading indication, responsive interaction, and appropriate completion or failure feedback. Clear the control afterward. Repeat with an unavailable service; previously saved information must not be presented as newly retrieved. The setup guide contains the steps; the control itself is not an additional graded feature.

**MA-02 - Self-Contained Application Release:** Publish for Windows x64 as self-contained. Launch the published executable outside Visual Studio and verify configuration, local browsing, and other essential functionality. Confirm required assets and runtime files are included. Where possible, also run it on a Windows x64 machine without a separately installed .NET runtime.

Record the method, outcome, and any incomplete checks in your verification record. Do not change expected outcomes to hide a defect.
