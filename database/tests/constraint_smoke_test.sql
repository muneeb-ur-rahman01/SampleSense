/*
  SampleSense - database constraint smoke test.
  Tries to write invalid data and checks that SQL Server REJECTS it.
  Everything runs inside a transaction that is ROLLED BACK - no data is left behind.

  Run:  sqlcmd -S localhost -d SampleSense -E -C -i database\tests\constraint_smoke_test.sql
*/
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON; -- required for tables with filtered indexes (sqlcmd defaults it to OFF)
SET XACT_ABORT OFF;  -- a failed statement must not abort the whole test
BEGIN TRANSACTION;

DECLARE @user uniqueidentifier = NEWID();
INSERT INTO AspNetUsers (Id, FullName, IsActive, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
VALUES (@user, N'Smoke Test', 1, 0, 0, 0, 0, 0);

INSERT INTO NursingUnits (Code) VALUES (N'TEST_UNIT');
INSERT INTO EncounterTypes (Name) VALUES (N'TEST_ENC');
INSERT INTO MedicalServices (Name) VALUES (N'TEST_SVC');
INSERT INTO SpecimenTypes (Code) VALUES (N'TEST_TYPE');
INSERT INTO Orderables (Name) VALUES (N'TEST_ORDERABLE');
INSERT INTO Patients (PatientCode, Sex) VALUES (N'TEST_PATIENT', N'Female');

DECLARE @unit int = (SELECT Id FROM NursingUnits WHERE Code = N'TEST_UNIT');
DECLARE @enc int = (SELECT Id FROM EncounterTypes WHERE Name = N'TEST_ENC');
DECLARE @svc int = (SELECT Id FROM MedicalServices WHERE Name = N'TEST_SVC');
DECLARE @stype int = (SELECT Id FROM SpecimenTypes WHERE Code = N'TEST_TYPE');
DECLARE @ord int = (SELECT Id FROM Orderables WHERE Name = N'TEST_ORDERABLE');
DECLARE @pat int = (SELECT Id FROM Patients WHERE PatientCode = N'TEST_PATIENT');

INSERT INTO Specimens (SpecimenCode, PatientId, SpecimenTypeId, NursingUnitId, EncounterTypeId, MedicalServiceId,
                       PatientAgeYears, PatientAgeCategory, CollectionDayOfMonth, CollectionTime)
VALUES (N'TEST_SPEC', @pat, @stype, @unit, @enc, @svc, 44, N'Exact', 6, '23:21');
DECLARE @spec int = SCOPE_IDENTITY();

INSERT INTO SpecimenOrders (OrderCode, SpecimenId, OrderableId) VALUES (N'TEST_ORDER', @spec, @ord);
DECLARE @order int = SCOPE_IDENTITY();

INSERT INTO HemolysisThresholds (OrderableId, ThresholdValue, EffectiveFrom) VALUES (@ord, 250, NULL);

PRINT '--- Tests: each line should say PASS ---';

-- 1. A failed prediction must not carry a risk level (no fabricated predictions)
BEGIN TRY
    INSERT INTO Predictions (SpecimenId, PredictionStatus, PredictedRiskLevel, PredictedRedrawRisk, InputFeaturesJson, RequestedByUserId, RequestedAt)
    VALUES (@spec, N'Failed', N'High', N'Unknown', N'{}', @user, SYSUTCDATETIME());
    PRINT 'FAIL 1: failed prediction with risk level was accepted';
END TRY BEGIN CATCH PRINT 'PASS 1: failed prediction with a risk level rejected'; END CATCH;

-- 2. A completed prediction must reference a model version
BEGIN TRY
    INSERT INTO Predictions (SpecimenId, PredictionStatus, PredictedRiskLevel, PredictedRedrawRisk, InputFeaturesJson, RequestedByUserId, RequestedAt)
    VALUES (@spec, N'Completed', N'Low', N'False', N'{}', @user, SYSUTCDATETIME());
    PRINT 'FAIL 2: completed prediction without model version was accepted';
END TRY BEGIN CATCH PRINT 'PASS 2: completed prediction without model version rejected'; END CATCH;

-- 3. Rule-derived status must match HI >= threshold (300 >= 250 cannot be BelowThreshold)
BEGIN TRY
    INSERT INTO HemolysisResults (SpecimenOrderId, HemolysisIndex, AppliedThresholdValue, HemolysisBasedStatus, StatusRule, ResultSource)
    VALUES (@order, 300, 250, N'BelowThreshold', N'HI >= OrderableThreshold', N'Manual');
    PRINT 'FAIL 3: inconsistent hemolysis status was accepted';
END TRY BEGIN CATCH PRINT 'PASS 3: hemolysis status inconsistent with rule rejected'; END CATCH;

-- 4. A correct rule-derived status is accepted (positive control)
BEGIN TRY
    INSERT INTO HemolysisResults (SpecimenOrderId, HemolysisIndex, AppliedThresholdValue, HemolysisBasedStatus, StatusRule, ResultSource)
    VALUES (@order, 300, 250, N'ThresholdExceeded', N'HI >= OrderableThreshold', N'Manual');
    PRINT 'PASS 4: consistent hemolysis status accepted';
END TRY BEGIN CATCH PRINT 'FAIL 4: valid hemolysis result rejected - ' + ERROR_MESSAGE(); END CATCH;

-- 5. A Rejected actual outcome must record who verified it
BEGIN TRY
    UPDATE Specimens SET ActualSampleStatus = N'Rejected' WHERE Id = @spec;
    PRINT 'FAIL 5: unverified Rejected outcome was accepted';
END TRY BEGIN CATCH PRINT 'PASS 5: unverified actual outcome rejected'; END CATCH;

-- 6. Only one baseline (EffectiveFrom NULL) threshold per orderable
BEGIN TRY
    INSERT INTO HemolysisThresholds (OrderableId, ThresholdValue, EffectiveFrom) VALUES (@ord, 500, NULL);
    PRINT 'FAIL 6: second baseline threshold was accepted';
END TRY BEGIN CATCH PRINT 'PASS 6: second baseline threshold rejected'; END CATCH;

-- 7. Censored age category cannot carry an exact age
BEGIN TRY
    UPDATE Specimens SET PatientAgeCategory = N'Over89', PatientAgeYears = 92 WHERE Id = @spec;
    PRINT 'FAIL 7: Over89 with exact age was accepted';
END TRY BEGIN CATCH PRINT 'PASS 7: censored age with exact value rejected'; END CATCH;

-- 8. Unknown enum text is rejected
BEGIN TRY
    INSERT INTO Patients (PatientCode, Sex) VALUES (N'TEST_PATIENT_2', N'M');
    PRINT 'FAIL 8: invalid Sex value was accepted';
END TRY BEGIN CATCH PRINT 'PASS 8: invalid enum value rejected'; END CATCH;

ROLLBACK TRANSACTION;
PRINT '--- Rolled back: no test data remains ---';
