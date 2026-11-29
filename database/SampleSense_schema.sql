IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [Collectors] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(50) NOT NULL,
        [DisplayName] nvarchar(150) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_Collectors] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [DrawSites] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_DrawSites] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [EncounterTypes] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(50) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_EncounterTypes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [MedicalServices] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_MedicalServices] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [MLModelVersions] (
        [Id] int NOT NULL IDENTITY,
        [VersionLabel] nvarchar(50) NOT NULL,
        [Algorithm] nvarchar(100) NOT NULL,
        [TargetDefinition] nvarchar(500) NOT NULL,
        [FeatureSetVersion] nvarchar(50) NOT NULL,
        [IsCalibrated] bit NOT NULL,
        [MetricsJson] nvarchar(max) NOT NULL,
        [ArtifactSha256] char(64) NOT NULL,
        [TrainedAt] datetime2(3) NOT NULL,
        [IsActive] bit NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_MLModelVersions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_MLModelVersions_MetricsJson] CHECK (ISJSON([MetricsJson]) = 1)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [NursingUnits] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(50) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_NursingUnits] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [Orderables] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_Orderables] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [Patients] (
        [Id] int NOT NULL IDENTITY,
        [PatientCode] nvarchar(50) NOT NULL,
        [Sex] nvarchar(20) NOT NULL,
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_Patients] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Patients_Sex] CHECK ([Sex] IN ('Male', 'Female', 'Unknown'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [SpecimenTypes] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(20) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_SpecimenTypes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] uniqueidentifier NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] uniqueidentifier NULL,
        [Action] nvarchar(50) NOT NULL,
        [EntityName] nvarchar(100) NOT NULL,
        [EntityId] nvarchar(64) NULL,
        [OldValuesJson] nvarchar(max) NULL,
        [NewValuesJson] nvarchar(max) NULL,
        [CorrelationId] nvarchar(64) NULL,
        [OccurredAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AuditLogs_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [DatasetImports] (
        [Id] int NOT NULL IDENTITY,
        [SourceName] nvarchar(100) NOT NULL,
        [FileName] nvarchar(260) NOT NULL,
        [FileSha256] char(64) NOT NULL,
        [RowsRead] int NOT NULL,
        [RowsImported] int NOT NULL,
        [ExactDuplicatesRemoved] int NOT NULL,
        [OrderDuplicatesResolved] int NOT NULL,
        [ConflictsFlagged] int NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [ImportedByUserId] uniqueidentifier NULL,
        [StartedAt] datetime2(3) NOT NULL,
        [CompletedAt] datetime2(3) NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_DatasetImports] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DatasetImports_Status] CHECK ([Status] IN ('Running', 'Completed', 'Failed')),
        CONSTRAINT [FK_DatasetImports_AspNetUsers_ImportedByUserId] FOREIGN KEY ([ImportedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [RedrawCosts] (
        [Id] int NOT NULL IDENTITY,
        [EncounterTypeId] int NOT NULL,
        [Cost] decimal(10,2) NOT NULL,
        [EffectiveFrom] date NULL,
        [EffectiveTo] date NULL,
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_RedrawCosts] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_RedrawCosts_Cost] CHECK ([Cost] >= 0),
        CONSTRAINT [CK_RedrawCosts_EffectiveRange] CHECK ([EffectiveTo] IS NULL OR [EffectiveFrom] IS NULL OR [EffectiveTo] > [EffectiveFrom]),
        CONSTRAINT [FK_RedrawCosts_EncounterTypes_EncounterTypeId] FOREIGN KEY ([EncounterTypeId]) REFERENCES [EncounterTypes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [HemolysisThresholds] (
        [Id] int NOT NULL IDENTITY,
        [OrderableId] int NOT NULL,
        [ThresholdValue] decimal(8,2) NOT NULL,
        [EffectiveFrom] date NULL,
        [EffectiveTo] date NULL,
        [Notes] nvarchar(250) NULL,
        [CreatedByUserId] uniqueidentifier NULL,
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_HemolysisThresholds] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_HemolysisThresholds_EffectiveRange] CHECK ([EffectiveTo] IS NULL OR [EffectiveFrom] IS NULL OR [EffectiveTo] > [EffectiveFrom]),
        CONSTRAINT [CK_HemolysisThresholds_ThresholdValue] CHECK ([ThresholdValue] > 0),
        CONSTRAINT [FK_HemolysisThresholds_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HemolysisThresholds_Orderables_OrderableId] FOREIGN KEY ([OrderableId]) REFERENCES [Orderables] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [Specimens] (
        [Id] int NOT NULL IDENTITY,
        [SpecimenCode] nvarchar(50) NOT NULL,
        [PatientId] int NOT NULL,
        [CollectorId] int NULL,
        [SpecimenTypeId] int NOT NULL,
        [DrawSiteId] int NULL,
        [NursingUnitId] int NOT NULL,
        [EncounterTypeId] int NOT NULL,
        [MedicalServiceId] int NOT NULL,
        [PatientAgeYears] tinyint NULL,
        [PatientAgeCategory] nvarchar(20) NOT NULL,
        [CollectionDate] date NULL,
        [CollectionDayOfMonth] tinyint NOT NULL,
        [CollectionTime] time(0) NOT NULL,
        [ActualSampleStatus] nvarchar(20) NULL,
        [ActualStatusReason] nvarchar(250) NULL,
        [ActualStatusVerifiedByUserId] uniqueidentifier NULL,
        [ActualStatusVerifiedAt] datetime2(3) NULL,
        [HasSourceDataConflict] bit NOT NULL DEFAULT CAST(0 AS bit),
        [DatasetImportId] int NULL,
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_Specimens] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Specimens_ActualSampleStatus] CHECK ([ActualSampleStatus] IS NULL OR [ActualSampleStatus] IN ('Accepted', 'Rejected', 'Pending', 'NotApplicable')),
        CONSTRAINT [CK_Specimens_ActualStatusVerified] CHECK ([ActualSampleStatus] IS NULL OR [ActualSampleStatus] NOT IN ('Accepted', 'Rejected') OR ([ActualStatusVerifiedByUserId] IS NOT NULL AND [ActualStatusVerifiedAt] IS NOT NULL)),
        CONSTRAINT [CK_Specimens_AgeConsistency] CHECK (([PatientAgeCategory] = 'Exact' AND [PatientAgeYears] IS NOT NULL AND [PatientAgeYears] <= 120) OR ([PatientAgeCategory] <> 'Exact' AND [PatientAgeYears] IS NULL)),
        CONSTRAINT [CK_Specimens_CollectionDateMatchesDay] CHECK ([CollectionDate] IS NULL OR [CollectionDayOfMonth] = DAY([CollectionDate])),
        CONSTRAINT [CK_Specimens_CollectionDayOfMonth] CHECK ([CollectionDayOfMonth] BETWEEN 1 AND 31),
        CONSTRAINT [CK_Specimens_PatientAgeCategory] CHECK ([PatientAgeCategory] IN ('Exact', 'Under18', 'Over89', 'Unknown')),
        CONSTRAINT [FK_Specimens_AspNetUsers_ActualStatusVerifiedByUserId] FOREIGN KEY ([ActualStatusVerifiedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Specimens_Collectors_CollectorId] FOREIGN KEY ([CollectorId]) REFERENCES [Collectors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Specimens_DatasetImports_DatasetImportId] FOREIGN KEY ([DatasetImportId]) REFERENCES [DatasetImports] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Specimens_DrawSites_DrawSiteId] FOREIGN KEY ([DrawSiteId]) REFERENCES [DrawSites] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Specimens_EncounterTypes_EncounterTypeId] FOREIGN KEY ([EncounterTypeId]) REFERENCES [EncounterTypes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Specimens_MedicalServices_MedicalServiceId] FOREIGN KEY ([MedicalServiceId]) REFERENCES [MedicalServices] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Specimens_NursingUnits_NursingUnitId] FOREIGN KEY ([NursingUnitId]) REFERENCES [NursingUnits] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Specimens_Patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [Patients] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Specimens_SpecimenTypes_SpecimenTypeId] FOREIGN KEY ([SpecimenTypeId]) REFERENCES [SpecimenTypes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [Predictions] (
        [Id] bigint NOT NULL IDENTITY,
        [SpecimenId] int NOT NULL,
        [MLModelVersionId] int NULL,
        [PredictionStatus] nvarchar(20) NOT NULL,
        [PredictedRiskLevel] nvarchar(10) NULL,
        [RiskProbability] decimal(5,4) NULL,
        [PredictedRedrawRisk] nvarchar(10) NOT NULL DEFAULT N'Unknown',
        [InputFeaturesJson] nvarchar(max) NOT NULL,
        [ErrorMessage] nvarchar(500) NULL,
        [RequestedByUserId] uniqueidentifier NOT NULL,
        [RequestedAt] datetime2(3) NOT NULL,
        [CompletedAt] datetime2(3) NULL,
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_Predictions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Predictions_CompletedHasResult] CHECK ([PredictionStatus] <> 'Completed' OR ([MLModelVersionId] IS NOT NULL AND [PredictedRiskLevel] IS NOT NULL)),
        CONSTRAINT [CK_Predictions_InputFeaturesJson] CHECK (ISJSON([InputFeaturesJson]) = 1),
        CONSTRAINT [CK_Predictions_NotCompletedHasNoResult] CHECK ([PredictionStatus] = 'Completed' OR ([PredictedRiskLevel] IS NULL AND [RiskProbability] IS NULL AND [PredictedRedrawRisk] = 'Unknown')),
        CONSTRAINT [CK_Predictions_PredictedRedrawRisk] CHECK ([PredictedRedrawRisk] IN ('True', 'False', 'Unknown')),
        CONSTRAINT [CK_Predictions_PredictedRiskLevel] CHECK ([PredictedRiskLevel] IS NULL OR [PredictedRiskLevel] IN ('Low', 'Medium', 'High')),
        CONSTRAINT [CK_Predictions_PredictionStatus] CHECK ([PredictionStatus] IN ('Completed', 'Pending', 'Failed', 'ServiceUnavailable')),
        CONSTRAINT [CK_Predictions_RiskProbability] CHECK ([RiskProbability] IS NULL OR [RiskProbability] BETWEEN 0 AND 1),
        CONSTRAINT [FK_Predictions_AspNetUsers_RequestedByUserId] FOREIGN KEY ([RequestedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Predictions_MLModelVersions_MLModelVersionId] FOREIGN KEY ([MLModelVersionId]) REFERENCES [MLModelVersions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Predictions_Specimens_SpecimenId] FOREIGN KEY ([SpecimenId]) REFERENCES [Specimens] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [SpecimenOrders] (
        [Id] int NOT NULL IDENTITY,
        [OrderCode] nvarchar(50) NOT NULL,
        [SpecimenId] int NOT NULL,
        [OrderableId] int NOT NULL,
        [HasSourceDataConflict] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_SpecimenOrders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SpecimenOrders_Orderables_OrderableId] FOREIGN KEY ([OrderableId]) REFERENCES [Orderables] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SpecimenOrders_Specimens_SpecimenId] FOREIGN KEY ([SpecimenId]) REFERENCES [Specimens] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [PredictionFeedback] (
        [Id] int NOT NULL IDENTITY,
        [PredictionId] bigint NOT NULL,
        [SubmittedByUserId] uniqueidentifier NOT NULL,
        [WasUseful] bit NULL,
        [Comment] nvarchar(1000) NULL,
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_PredictionFeedback] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PredictionFeedback_AspNetUsers_SubmittedByUserId] FOREIGN KEY ([SubmittedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PredictionFeedback_Predictions_PredictionId] FOREIGN KEY ([PredictionId]) REFERENCES [Predictions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE TABLE [HemolysisResults] (
        [Id] int NOT NULL IDENTITY,
        [SpecimenOrderId] int NOT NULL,
        [HemolysisIndex] decimal(8,2) NULL,
        [HemolysisThresholdId] int NULL,
        [AppliedThresholdValue] decimal(8,2) NULL,
        [HemolysisBasedStatus] nvarchar(20) NOT NULL,
        [StatusRule] nvarchar(50) NOT NULL,
        [ResultSource] nvarchar(20) NOT NULL,
        [EnteredByUserId] uniqueidentifier NULL,
        [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] datetime2(3) NULL,
        CONSTRAINT [PK_HemolysisResults] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_HemolysisResults_HemolysisBasedStatus] CHECK ([HemolysisBasedStatus] IN ('BelowThreshold', 'ThresholdExceeded', 'Unknown')),
        CONSTRAINT [CK_HemolysisResults_HemolysisIndex] CHECK ([HemolysisIndex] IS NULL OR [HemolysisIndex] >= 0),
        CONSTRAINT [CK_HemolysisResults_ResultSource] CHECK ([ResultSource] IN ('Imported', 'Manual', 'Instrument')),
        CONSTRAINT [CK_HemolysisResults_StatusMatchesRule] CHECK ((([HemolysisIndex] IS NULL OR [AppliedThresholdValue] IS NULL) AND [HemolysisBasedStatus] = 'Unknown') OR ([HemolysisIndex] IS NOT NULL AND [AppliedThresholdValue] IS NOT NULL AND [HemolysisBasedStatus] = CASE WHEN [HemolysisIndex] >= [AppliedThresholdValue] THEN 'ThresholdExceeded' ELSE 'BelowThreshold' END)),
        CONSTRAINT [FK_HemolysisResults_AspNetUsers_EnteredByUserId] FOREIGN KEY ([EnteredByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HemolysisResults_HemolysisThresholds_HemolysisThresholdId] FOREIGN KEY ([HemolysisThresholdId]) REFERENCES [HemolysisThresholds] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_HemolysisResults_SpecimenOrders_SpecimenOrderId] FOREIGN KEY ([SpecimenOrderId]) REFERENCES [SpecimenOrders] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_EntityName_EntityId] ON [AuditLogs] ([EntityName], [EntityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_OccurredAt] ON [AuditLogs] ([OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_UserId] ON [AuditLogs] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Collectors_Code] ON [Collectors] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_DatasetImports_ImportedByUserId] ON [DatasetImports] ([ImportedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DrawSites_Name] ON [DrawSites] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EncounterTypes_Name] ON [EncounterTypes] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_HemolysisResults_EnteredByUserId] ON [HemolysisResults] ([EnteredByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_HemolysisResults_HemolysisBasedStatus] ON [HemolysisResults] ([HemolysisBasedStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_HemolysisResults_HemolysisThresholdId] ON [HemolysisResults] ([HemolysisThresholdId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HemolysisResults_SpecimenOrderId] ON [HemolysisResults] ([SpecimenOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_HemolysisThresholds_CreatedByUserId] ON [HemolysisThresholds] ([CreatedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HemolysisThresholds_OrderableId_EffectiveFrom] ON [HemolysisThresholds] ([OrderableId], [EffectiveFrom]) INCLUDE ([EffectiveTo], [ThresholdValue]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MedicalServices_Name] ON [MedicalServices] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_MLModelVersions_IsActive] ON [MLModelVersions] ([IsActive]) WHERE [IsActive] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MLModelVersions_VersionLabel] ON [MLModelVersions] ([VersionLabel]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_NursingUnits_Code] ON [NursingUnits] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Orderables_Name] ON [Orderables] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Patients_PatientCode] ON [Patients] ([PatientCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PredictionFeedback_PredictionId] ON [PredictionFeedback] ([PredictionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PredictionFeedback_SubmittedByUserId] ON [PredictionFeedback] ([SubmittedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Predictions_MLModelVersionId] ON [Predictions] ([MLModelVersionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Predictions_RequestedByUserId] ON [Predictions] ([RequestedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Predictions_SpecimenId_RequestedAt] ON [Predictions] ([SpecimenId], [RequestedAt] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RedrawCosts_EncounterTypeId_EffectiveFrom] ON [RedrawCosts] ([EncounterTypeId], [EffectiveFrom]) INCLUDE ([EffectiveTo], [Cost]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SpecimenOrders_OrderableId] ON [SpecimenOrders] ([OrderableId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SpecimenOrders_OrderCode] ON [SpecimenOrders] ([OrderCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SpecimenOrders_SpecimenId] ON [SpecimenOrders] ([SpecimenId]) INCLUDE ([OrderableId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Specimens_ActualSampleStatus] ON [Specimens] ([ActualSampleStatus]) WHERE [ActualSampleStatus] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Specimens_ActualStatusVerifiedByUserId] ON [Specimens] ([ActualStatusVerifiedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Specimens_CollectorId] ON [Specimens] ([CollectorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Specimens_DatasetImportId] ON [Specimens] ([DatasetImportId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Specimens_DrawSiteId] ON [Specimens] ([DrawSiteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Specimens_EncounterTypeId_CollectionDayOfMonth] ON [Specimens] ([EncounterTypeId], [CollectionDayOfMonth]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Specimens_MedicalServiceId] ON [Specimens] ([MedicalServiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Specimens_NursingUnitId] ON [Specimens] ([NursingUnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Specimens_PatientId] ON [Specimens] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Specimens_SpecimenCode] ON [Specimens] ([SpecimenCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Specimens_SpecimenTypeId] ON [Specimens] ([SpecimenTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SpecimenTypes_Code] ON [SpecimenTypes] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123220319_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123220319_InitialCreate', N'9.0.4');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123230833_AddSpecimenHemolysisStatusView'
)
BEGIN
    CREATE VIEW dbo.vw_SpecimenHemolysisStatus AS
    SELECT s.Id AS SpecimenId,
           CAST(CASE WHEN EXISTS (
                    SELECT 1 FROM dbo.SpecimenOrders o
                    JOIN dbo.HemolysisResults r ON r.SpecimenOrderId = o.Id
                    WHERE o.SpecimenId = s.Id AND r.HemolysisBasedStatus = 'ThresholdExceeded')
                THEN 1 ELSE 0 END AS bit) AS AnyExceeded,
           CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.SpecimenOrders o WHERE o.SpecimenId = s.Id)
                     AND NOT EXISTS (
                        SELECT 1 FROM dbo.SpecimenOrders o
                        LEFT JOIN dbo.HemolysisResults r ON r.SpecimenOrderId = o.Id
                        WHERE o.SpecimenId = s.Id AND (r.Id IS NULL OR r.HemolysisBasedStatus <> 'BelowThreshold'))
                THEN 1 ELSE 0 END AS bit) AS AllBelow
    FROM dbo.Specimens s;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123230833_AddSpecimenHemolysisStatusView'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123230833_AddSpecimenHemolysisStatusView', N'9.0.4');
END;

COMMIT;
GO

