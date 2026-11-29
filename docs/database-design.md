# SampleSense - Database Design

Status: **Approved 2026-11-24. Implemented in Step 3** (migration `InitialCreate`)
Target: Microsoft SQL Server, created through Entity Framework Core migrations.

---

## 1. Design principles

1. **Three separate kinds of status, never mixed:**
   - `Specimens.ActualSampleStatus` holds verified laboratory outcomes only. It is null until someone verifies an outcome.
   - `HemolysisResults.HemolysisBasedStatus` is derived from the thresholds and always labelled as rule-derived.
   - `Predictions.*` holds ML output, stored with the model version and a timestamp.
2. **Predictions never overwrite results.** Predictions, hemolysis results and actual outcomes live in different tables.
3. **Minimum-necessary patient data.**
   - Store a pseudonymous patient code and sex only.
   - No names, date of birth, address, race or contact details.
   - Age is stored on the specimen, because it is the age at collection time.
4. **History is preserved.**
   - Thresholds and redraw costs use effective dates.
   - Every result records the exact threshold value it was evaluated against.
5. **No cascading deletes on clinical data.** All clinical foreign keys use `ON DELETE NO ACTION`. Master data is deactivated with `IsActive` rather than deleted.
6. **Enums are stored as short strings** (`nvarchar(20)`), not integers, with `CHECK` constraints. Reports can then be read directly in SQL, and reordering a C# enum can't silently corrupt data.
7. **Timestamps:**
   - Every table has `CreatedAt` and `UpdatedAt`, stored as `datetime2(3)` in UTC.
   - EF Core sets them automatically.
   - `UpdatedAt` is null until the first update.

---

## 2. Entity-relationship diagram

```mermaid
erDiagram
    Patients ||--o{ Specimens : "has"
    Collectors |o--o{ Specimens : "collects"
    NursingUnits ||--o{ Specimens : "location"
    EncounterTypes ||--o{ Specimens : "encounter"
    MedicalServices ||--o{ Specimens : "service"
    SpecimenTypes ||--o{ Specimens : "type"
    DrawSites |o--o{ Specimens : "site"
    DatasetImports |o--o{ Specimens : "imported by"

    Specimens ||--|{ SpecimenOrders : "contains"
    Orderables ||--o{ SpecimenOrders : "ordered test"
    SpecimenOrders ||--o| HemolysisResults : "result"
    HemolysisThresholds ||--o{ HemolysisResults : "applied threshold"
    Orderables ||--o{ HemolysisThresholds : "thresholds"
    EncounterTypes ||--o{ RedrawCosts : "costs"

    Specimens ||--o{ Predictions : "predicted"
    MLModelVersions |o--o{ Predictions : "produced by"
    Predictions ||--o{ PredictionFeedback : "feedback"

    AspNetUsers ||--o{ AuditLogs : "performed"
```

---

## 3. Identity (Users and Roles)

These are the standard ASP.NET Core Identity tables (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, ...). They use a **`Guid`** key (`IdentityUser<Guid>`), extended with:

| Column | Type | Null | Notes |
|---|---|---|---|
| FullName | nvarchar(150) | No | Staff display name |
| IsActive | bit | No | Default 1 |
| CreatedAt / UpdatedAt | datetime2(3) | No / Yes | |

**Roles** (seeded):

| Role | Main permissions |
|---|---|
| `Admin` | Users and roles, thresholds, costs, master data, model versions, audit log |
| `LabManager` | Reports, collector analytics, verifying actual outcomes |
| `LabTechnician` | Entering specimens and hemolysis results, requesting predictions |
| `Viewer` | Read-only dashboard and reports |

The application tables below refer to users with a `uniqueidentifier` column, written as `...UserId` → `AspNetUsers.Id`.

---

## 4. Master-data tables

All master-data tables share this pattern:

| Column | Type | Null | Notes |
|---|---|---|---|
| Id | int IDENTITY | No | PK |
| Code or Name | nvarchar(n) | No | **UNIQUE** |
| IsActive | bit | No | Default 1 |
| CreatedAt / UpdatedAt | datetime2(3) | No / Yes | |

| Table | Natural key column | Example values | Source |
|---|---|---|---|
| `NursingUnits` | Code nvarchar(50) | UNIT_10 | 59 values |
| `EncounterTypes` | Name nvarchar(50) | Inpatient, Intensive Care, Emergency, Outpatient | 4 |
| `MedicalServices` | Name nvarchar(100) | Medical, Oncology | 25 |
| `SpecimenTypes` | Code nvarchar(20) | Blood, FLUID, UR/BLD | 3 |
| `DrawSites` | Name nvarchar(100) | antecubital, right | 29 |
| `Orderables` | Name nvarchar(100) | Basic Met Plas, Potassium Plas | 172 (from thresholds) |
| `Collectors` | Code nvarchar(50) | COLLECTOR_2732 | 2,228 |

`Collectors` also has a `DisplayName nvarchar(150) NULL` column. Imported collectors have only a code.

---

## 5. Patients

| Column | Type | Null | Constraint / notes |
|---|---|---|---|
| Id | int IDENTITY | No | PK |
| PatientCode | nvarchar(50) | No | **UNIQUE**. Pseudonymous ID (e.g. PATIENT_131440) |
| Sex | nvarchar(20) | No | CHECK IN ('Male','Female','Unknown') |
| CreatedAt / UpdatedAt | datetime2(3) | No / Yes | |

---

## 6. Specimens (one collection event)

| Column | Type | Null | Constraint / notes |
|---|---|---|---|
| Id | int IDENTITY | No | PK |
| SpecimenCode | nvarchar(50) | No | **UNIQUE** |
| PatientId | int | No | FK → Patients |
| CollectorId | int | Yes | FK → Collectors. Missing in some source rows |
| SpecimenTypeId | int | No | FK → SpecimenTypes |
| DrawSiteId | int | Yes | FK → DrawSites (96.7% missing in source) |
| NursingUnitId | int | No | FK → NursingUnits |
| EncounterTypeId | int | No | FK → EncounterTypes |
| MedicalServiceId | int | No | FK → MedicalServices |
| PatientAgeYears | tinyint | Yes | Exact age at collection. Null when censored |
| PatientAgeCategory | nvarchar(20) | No | CHECK IN ('Exact','Under18','Over89','Unknown') |
| CollectionDate | date | Yes | Full date. Unknown for imported rows (no month/year in the source) |
| CollectionDayOfMonth | tinyint | No | CHECK 1-31 |
| CollectionTime | time(0) | No | |
| ActualSampleStatus | nvarchar(20) | **Yes** | CHECK IN ('Accepted','Rejected','Pending','NotApplicable'). **Verified laboratory outcome only.** |
| ActualStatusReason | nvarchar(250) | Yes | e.g. rejection reason given by the lab |
| ActualStatusVerifiedByUserId | uniqueidentifier | Yes | FK → AspNetUsers |
| ActualStatusVerifiedAt | datetime2(3) | Yes | |
| HasSourceDataConflict | bit | No | Default 0. Set when source duplicates disagreed |
| DatasetImportId | int | Yes | FK → DatasetImports. Null for records entered in the app |
| CreatedAt / UpdatedAt | datetime2(3) | No / Yes | |

**Check constraints:**
- `PatientAgeYears` must be NOT NULL when `PatientAgeCategory = 'Exact'`, and NULL otherwise.
- If `ActualSampleStatus` is 'Accepted' or 'Rejected', then `ActualStatusVerifiedByUserId` and `ActualStatusVerifiedAt` must be NOT NULL.
- If `CollectionDate` is NOT NULL, `CollectionDayOfMonth` must equal `DAY(CollectionDate)`.

---

## 7. SpecimenOrders (one specimen → many orders)

| Column | Type | Null | Constraint / notes |
|---|---|---|---|
| Id | int IDENTITY | No | PK |
| OrderCode | nvarchar(50) | No | **UNIQUE** (source ORDER_ID, after de-duplication) |
| SpecimenId | int | No | FK → Specimens |
| OrderableId | int | No | FK → Orderables |
| HasSourceDataConflict | bit | No | Default 0 |
| CreatedAt / UpdatedAt | datetime2(3) | No / Yes | |

---

## 8. HemolysisResults (one per order, measured after collection)

| Column | Type | Null | Constraint / notes |
|---|---|---|---|
| Id | int IDENTITY | No | PK |
| SpecimenOrderId | int | No | FK → SpecimenOrders, **UNIQUE** |
| HemolysisIndex | decimal(8,2) | Yes | CHECK >= 0. Null means not measured |
| HemolysisThresholdId | int | Yes | FK → HemolysisThresholds (the threshold actually applied) |
| AppliedThresholdValue | decimal(8,2) | Yes | Copy of the threshold value at evaluation time |
| HemolysisBasedStatus | nvarchar(20) | No | CHECK IN ('BelowThreshold','ThresholdExceeded','Unknown'). **Rule-derived.** |
| StatusRule | nvarchar(50) | No | e.g. `HI >= OrderableThreshold` (records how the status was derived) |
| ResultSource | nvarchar(20) | No | CHECK IN ('Imported','Manual','Instrument') |
| EnteredByUserId | uniqueidentifier | Yes | FK → AspNetUsers |
| CreatedAt / UpdatedAt | datetime2(3) | No / Yes | |

The specimen-level threshold status is computed when queried: a specimen is `ThresholdExceeded` if any of its orders is. It is not stored, so it can't drift out of sync.

---

## 9. HemolysisThresholds (history by effective date)

| Column | Type | Null | Constraint / notes |
|---|---|---|---|
| Id | int IDENTITY | No | PK |
| OrderableId | int | No | FK → Orderables |
| ThresholdValue | decimal(8,2) | No | CHECK > 0 |
| EffectiveFrom | date | **Yes** | Null = baseline with no known start date (the Kaggle values) |
| EffectiveTo | date | Yes | Null = still in effect |
| Notes | nvarchar(250) | Yes | |
| CreatedByUserId | uniqueidentifier | Yes | FK → AspNetUsers |
| CreatedAt / UpdatedAt | datetime2(3) | No / Yes | |

- **UNIQUE** (`OrderableId`, `EffectiveFrom`). SQL Server allows only one NULL per orderable here, so each orderable can have exactly one baseline row.
- CHECK `EffectiveTo IS NULL OR EffectiveFrom IS NULL OR EffectiveTo > EffectiveFrom`.
- The application service rejects date ranges that overlap.

## 10. RedrawCosts (history by effective date)

Same pattern as thresholds: `Id`, `EncounterTypeId` FK, `Cost decimal(10,2)` (CHECK >= 0), `EffectiveFrom` (nullable), `EffectiveTo`, and timestamps.
- **UNIQUE** (`EncounterTypeId`, `EffectiveFrom`).
- There is no currency column, because the source doesn't state one.

---

## 11. MLModelVersions

| Column | Type | Null | Constraint / notes |
|---|---|---|---|
| Id | int IDENTITY | No | PK |
| VersionLabel | nvarchar(50) | No | **UNIQUE**, e.g. `hemo-risk-1.0.0` |
| Algorithm | nvarchar(100) | No | e.g. LogisticRegression |
| TargetDefinition | nvarchar(500) | No | e.g. "Rule-derived specimen ThresholdExceeded (HI >= threshold)" |
| FeatureSetVersion | nvarchar(50) | No | |
| IsCalibrated | bit | No | A probability is shown only when this is 1 |
| MetricsJson | nvarchar(max) | No | PR-AUC, ROC-AUC, F1, baseline, etc. CHECK ISJSON = 1 |
| ArtifactSha256 | char(64) | No | Hash of `model.joblib` |
| TrainedAt | datetime2(3) | No | |
| IsActive | bit | No | **Filtered UNIQUE index**: only one row can have `IsActive = 1` |
| Notes | nvarchar(1000) | Yes | Known limitations |
| CreatedAt / UpdatedAt | datetime2(3) | No / Yes | |

## 12. Predictions (append-only history)

| Column | Type | Null | Constraint / notes |
|---|---|---|---|
| Id | bigint IDENTITY | No | PK |
| SpecimenId | int | No | FK → Specimens |
| MLModelVersionId | int | Yes | FK → MLModelVersions. Null if the service failed before answering |
| PredictionStatus | nvarchar(20) | No | CHECK IN ('Completed','Pending','Failed','ServiceUnavailable') |
| PredictedRiskLevel | nvarchar(10) | Yes | CHECK IN ('Low','Medium','High') |
| RiskProbability | decimal(5,4) | Yes | CHECK 0-1. Only when the model is calibrated |
| PredictedRedrawRisk | nvarchar(10) | No | CHECK IN ('True','False','Unknown'), default 'Unknown' |
| InputFeaturesJson | nvarchar(max) | No | The exact features sent, kept for reproducibility |
| ErrorMessage | nvarchar(500) | Yes | |
| RequestedByUserId | uniqueidentifier | No | FK → AspNetUsers |
| RequestedAt | datetime2(3) | No | |
| CompletedAt | datetime2(3) | Yes | |
| CreatedAt / UpdatedAt | datetime2(3) | No / Yes | |

- CHECK: when `PredictionStatus = 'Completed'`, both `MLModelVersionId` and `PredictedRiskLevel` must be NOT NULL.
- CHECK: when the status is not 'Completed', `PredictedRiskLevel` and `RiskProbability` must be NULL. This stops a failed call from ever showing a prediction.

## 13. PredictionFeedback

| Column | Type | Null | Notes |
|---|---|---|---|
| Id | int IDENTITY | No | PK |
| PredictionId | bigint | No | FK → Predictions |
| SubmittedByUserId | uniqueidentifier | No | FK → AspNetUsers |
| WasUseful | bit | Yes | |
| Comment | nvarchar(1000) | Yes | |
| CreatedAt / UpdatedAt | datetime2(3) | No / Yes | |

Prediction accuracy is measured by comparing predictions with `ActualSampleStatus` and `HemolysisBasedStatus` in queries. It isn't duplicated here.

## 14. AuditLogs (append-only)

| Column | Type | Null | Notes |
|---|---|---|---|
| Id | bigint IDENTITY | No | PK |
| UserId | uniqueidentifier | Yes | FK → AspNetUsers. Null for system actions |
| Action | nvarchar(50) | No | Create / Update / Delete / Login / Predict / VerifyOutcome ... |
| EntityName | nvarchar(100) | No | |
| EntityId | nvarchar(64) | Yes | |
| OldValuesJson / NewValuesJson | nvarchar(max) | Yes | |
| CorrelationId | nvarchar(64) | Yes | Request trace ID |
| OccurredAt | datetime2(3) | No | |

## 15. DatasetImports (data lineage)

| Column | Type | Null | Notes |
|---|---|---|---|
| Id | int IDENTITY | No | PK |
| SourceName | nvarchar(100) | No | e.g. "Kaggle hemolysis dataset" |
| FileName | nvarchar(260) | No | |
| FileSha256 | char(64) | No | Proves which raw file was imported |
| RowsRead / RowsImported / ExactDuplicatesRemoved / OrderDuplicatesResolved / ConflictsFlagged | int | No | |
| Status | nvarchar(20) | No | CHECK IN ('Running','Completed','Failed') |
| ImportedByUserId | uniqueidentifier | Yes | FK → AspNetUsers |
| StartedAt / CompletedAt | datetime2(3) | No / Yes | |
| Notes | nvarchar(1000) | Yes | |

---

## 16. Indexes (in addition to PK, UNIQUE and FK indexes)

| Table | Index | Purpose |
|---|---|---|
| Specimens | (CollectorId) | Collector analytics |
| Specimens | (PatientId) | Patient history |
| Specimens | (EncounterTypeId, CollectionDayOfMonth) | Dashboard and report filters |
| Specimens | (ActualSampleStatus) filtered `WHERE ActualSampleStatus IS NOT NULL` | Verified-outcome reports |
| SpecimenOrders | (SpecimenId) INCLUDE (OrderableId) | Loading a specimen's orders |
| HemolysisResults | (HemolysisBasedStatus) | Exceedance reports |
| HemolysisThresholds | (OrderableId, EffectiveFrom, EffectiveTo) | Finding the threshold in effect |
| Predictions | (SpecimenId, RequestedAt DESC) | Prediction history |
| Predictions | (MLModelVersionId) | Per-model evaluation |
| AuditLogs | (OccurredAt), (EntityName, EntityId) | Audit search |

---

## 17. Deliberately NOT stored

| Item | Reason |
|---|---|
| Patient name, DOB, address, contacts | Minimum-necessary principle. Not needed for the purpose |
| PATIENT_RACE | Excluded by agreement (fairness and minimum necessary) |
| Specimen-level threshold status | Computed from order results, so it can't go out of sync |
| `RELEVANCE` from train.csv | Collector-level score from an external source. It can be added later as an optional `CollectorBenchmarkScores` table if collector ranking is built |
| Currency of redraw cost | Not stated in the source, so not invented |

---

## 18. How the database will be created

**Source of truth: EF Core code-first migrations** (in `SampleSense.Infrastructure/Persistence/Migrations`).

- The `database/*.sql` files are **generated** from the migrations with `dotnet ef migrations script --idempotent`. They are kept for DBA review and deployment, and are not hand-maintained separately.
- Master data and baseline thresholds and costs are loaded by a repeatable import process (Step 5/6), not with hand-typed INSERTs.

## 19. Implementation notes (Step 3)

These were added during implementation and are stricter than the draft:
- **`CK_HemolysisResults_StatusMatchesRule`:**
  - `HemolysisBasedStatus` must equal the result of `HI >= AppliedThresholdValue`, or be `Unknown` when either value is missing.
  - Changing the rule later requires a new migration.
- **`CK_Predictions_NotCompletedHasNoResult`** also requires `PredictedRedrawRisk = 'Unknown'` when a prediction is not completed.
- **`CK_Predictions_InputFeaturesJson`** requires `ISJSON = 1`.
- **Threshold and cost lookup indexes:** the unique (`OrderableId`, `EffectiveFrom`) and (`EncounterTypeId`, `EffectiveFrom`) indexes `INCLUDE` `EffectiveTo` and the value. They replace the separate lookup index planned in section 16.
- **`QUOTED_IDENTIFIER ON` is required** when writing to tables with filtered indexes. EF Core and ADO.NET set it automatically; legacy `sqlcmd` does not.
- **Constraint smoke test:** `database/tests/constraint_smoke_test.sql`.
