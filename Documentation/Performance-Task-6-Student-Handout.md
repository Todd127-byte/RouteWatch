# ITSD81 — Desktop Application Development
## Performance Task 6: RouteWatch — Software Verification, Stabilization & Deployment

**Course Component:** Lecture  
**Unit:** VI — Testing, Deployment & Capstone Mini-System  
**Duration:** Two Weeks  
**Collaboration:** Pair Activity  
**Output:** Repaired Desktop Application, Automated Test Suite, and Self-Contained Release

---

### I. Performance Task Overview

A logistics software company has developed RouteWatch, a desktop application for monitoring shipment information.

RouteWatch retrieves shipment data from an external service, maintains local shipment records, displays operational information, and exports shipment reports.

The application's first development version is functional, but it has not yet passed formal quality assurance.

Several operations produce incorrect results under particular conditions. Some issues affect data integrity, while others involve failure handling, application responsiveness, or deployment.

Your pair has been assigned to prepare the application for release.

You will receive an existing Visual Studio solution and an instructor-defined Test Case Suite.

Your responsibility is to:

1. Examine the existing application and understand its intended behavior.
2. Implement automated tests based on the published test specifications.
3. Identify and correct defects revealed through testing.
4. Verify that previously correct functionality remains operational.
5. Produce a self-contained desktop release.

**The objective is not to rebuild RouteWatch. It is to demonstrate that you can verify, stabilize, and prepare an existing application for reliable use.**

### II. Intended Learning Outcomes

Upon completing this Performance Task, students should be able to:

1. Translate published test specifications into automated xUnit tests.
2. Apply appropriate unit and integration testing techniques.
3. Diagnose and correct functional defects in an existing application.
4. Verify data integrity and persistence across application operations.
5. Handle external service failures without corrupting existing information.
6. Refine user-facing error handling and responsiveness.
7. Verify that modifications do not introduce regressions.
8. Publish and validate a self-contained .NET desktop application.

### III. Existing Application

The supplied RouteWatch solution contains components for:

- Avalonia UI and MVVM.
- Application services and dependency injection.
- Shipment retrieval using HTTP and JSON.
- SQLite persistence through Entity Framework Core.
- Branch-based shipment retrieval.
- Shipment filtering and status summaries.
- CSV report generation.
- Application configuration.
- An xUnit test project.
- Desktop application publishing.

Some components work correctly. Others contain incomplete or defective behavior.

The solution is expected to build and launch before repairs begin.

Students must preserve its general architecture and existing functionality while correcting the identified problems.

Unnecessary rewrites are discouraged.

### IV. Required Correct Application Behavior

**A. Shipment Retrieval**

The application must retrieve shipment information through the provided external service interface.

Valid responses must be interpreted correctly, preserving shipment identifiers, branch information, statuses, and timestamps.

**B. Local Shipment Persistence**

Retrieved shipments must be stored locally.

A shipment is identified within its branch by its tracking number.

Repeated retrieval of the same shipment must not create duplicate records.

When an existing shipment is received with updated information, the stored record must reflect the new information.

Synchronization must not delete previously stored shipments merely because they are absent from a later response.

**C. Data Integrity During Failed Operations**

An unsuccessful HTTP response or invalid JSON response must not corrupt, erase, or incorrectly replace existing valid shipment information.

Failed retrieval must not be reported as successful.

**D. Branch Isolation**

Shipment information must remain associated with the correct branch.

Retrieval, filtering, and summaries for one branch must not include records belonging to another branch.

**E. Filtering and Summaries**

The application must allow users to filter shipments by status.

Status summaries must reflect the complete stored shipment collection for the selected branch, independently of the active display filter.

**F. CSV Export**

The application must export the currently displayed shipments into a valid CSV file.

The file must contain the required shipment information with correctly escaped values.

**G. User Interface and Failure Handling**

The application must remain responsive during external operations.

It must communicate loading states, retrieval failures, and relevant configuration problems appropriately.

Previously stored information may remain visible after a failed refresh but must not be misrepresented as newly retrieved information.

**H. Persistence Across Sessions**

Stored shipment information must remain available after the application closes and reopens.

**I. Application Publishing**

The completed application must be published as a self-contained Windows x64 desktop application.

The published package must include the files, native dependencies, configuration, and assets necessary for its expected operation.

It must launch outside Visual Studio without requiring a separately installed .NET runtime.

### V. Mandatory Testing Requirements

Students must implement the automated tests described in the accompanying **RouteWatch Test Case Suite**.

The required automated cases are:

| ID | Test Case |
|---|---|
| TC-01 | Valid API Response Processing |
| TC-02 | HTTP Failure Preservation |
| TC-03 | Invalid JSON Recovery |
| TC-04 | Idempotent Synchronization |
| TC-05 | Branch Isolation |
| TC-06 | Filtering and Summary Accuracy |
| TC-07 | CSV Export Correctness |
| TC-08 | Persistence Across Application Sessions |

Each test must establish appropriate conditions, execute relevant application behavior, and verify the expected outcome through meaningful assertions.

Tests must be repeatable and independent of execution order.

The supplied deterministic fixtures and testing infrastructure may be used for unit and integration tests.

Automated tests must not depend on the instructor's live API being continuously available.

Students may organize the test code as appropriate. Test-method names and internal arrangements are not prescribed, provided all published cases are adequately covered.

A test that passes without checking the required behavior does not satisfy the corresponding test case.

Students must not modify expected outcomes or fixture data merely to make defective behavior appear correct.

### VI. Manual Acceptance Requirements

The following scenarios must also be verified:

**MA-01 — Responsive External Operations**

Demonstrate that delayed or unsuccessful external requests do not make the desktop interface unresponsive and that operation results are communicated correctly.

**MA-02 — Self-Contained Application Release**

Demonstrate that the published Windows application launches outside Visual Studio, contains its required dependencies, and supports essential local functionality.

A sophisticated UI automation framework is not required.

### VII. Verification and Release Criteria

The application is considered ready for release when:

- All published automated test cases have appropriate passing implementations.
- Both manual acceptance scenarios have been verified.
- The solution builds without compilation errors.
- The repaired functionality satisfies the published requirements.
- Existing correct operations continue working.
- No known release-blocking defect remains unresolved.
- The self-contained application has been published and checked.

Passing tests must correspond to genuine application correctness.

Removing meaningful assertions, disabling tests, bypassing required operations, or changing test expectations to conceal defects does not constitute a valid repair.

A technically incomplete submission may still receive proportional credit for correctly completed work.

### VIII. Technical Requirements

The application must retain its C#/.NET, Avalonia, MVVM, Entity Framework Core, and SQLite foundations.

Students must use xUnit for the published automated cases.

Testing may use appropriate test doubles, temporary databases, and deterministic fixtures supplied with the starter solution.

Students may refactor implementation details where necessary, but must maintain appropriate separation between presentation, application logic, and infrastructure.

Solutions must not rely on hard-coded results that work only for the published sample records.

Correctness must generalize to equivalent valid inputs.

### IX. Scope and Limitations

The following are not required:

- Creating a new application from scratch.
- Developing the instructor-owned HubLink API.
- Introducing a different database provider.
- Implementing authentication or staff accounts.
- Adding new business modules.
- Developing a sophisticated UI automation framework.
- Implementing production monitoring infrastructure.
- Deploying the application to the cloud.
- Producing installation packages or digital signatures.
- Supporting additional operating systems.
- Preparing a lengthy technical report or formal presentation.

Optional enhancements do not substitute for incomplete required testing or functional repairs.

### X. Required Deliverables

Each pair must provide:

1. **Repaired Source Solution** — The complete corrected application and its projects.
2. **Implemented xUnit Test Suite** — Automated tests corresponding to TC-01 through TC-08.
3. **Test and Verification Record** — A concise record of test execution results and the two manual acceptance checks.
4. **Published Application** — The self-contained Windows x64 release and its required files.
5. **README** — Brief instructions for building, testing, configuring, and launching the application.

Extensive defect reports, formal presentations, and separate architecture-defense documents are not required.

### XI. Assessment Rubric

| Criterion | Weight |
|---|---:|
| Correct implementation and meaningful assertions of the published xUnit tests | 30% |
| Diagnosis and correction of defective application behavior | 30% |
| Data integrity, integration correctness, and regression verification | 15% |
| User-facing reliability, configuration, and responsiveness | 10% |
| Self-contained publishing and release verification | 10% |
| Essential documentation and verification evidence | 5% |
| **TOTAL** | **100%** |

Assessment shall distinguish the quality of test implementations from the correctness of the repaired application.

Test implementations may receive appropriate credit even when a corresponding application defect remains unresolved.

Application correctness must be assessed through independent verification, rather than relying exclusively on the submitted tests.

A single underlying defect must not be repeatedly penalized under unrelated criteria.

**Late Submission Policy:** A valid late submission incurs a deduction of **20 points** from the earned technical score, with a minimum resulting score of zero.

### XII. Collaboration and Academic Integrity

Students shall work in pairs. Both members must be identified, and one submission per pair is sufficient.

Students may consult documentation, development references, third-party libraries, and AI-assisted tools, subject to institutional policy.

Substantive external or AI-assisted contributions must be acknowledged briefly in the project documentation.

Students remain responsible for understanding, verifying, and correcting their submitted implementation.

Code similarity alone does not establish academic misconduct.

---

**End of Performance Task 6**
