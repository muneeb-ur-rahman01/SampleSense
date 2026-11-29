using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SampleSense.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Collectors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Collectors", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DrawSites",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DrawSites", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EncounterTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EncounterTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MedicalServices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicalServices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MLModelVersions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VersionLabel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Algorithm = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TargetDefinition = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FeatureSetVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsCalibrated = table.Column<bool>(type: "bit", nullable: false),
                    MetricsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ArtifactSha256 = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                    TrainedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MLModelVersions", x => x.Id);
                    table.CheckConstraint("CK_MLModelVersions_MetricsJson", "ISJSON([MetricsJson]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "NursingUnits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NursingUnits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Orderables",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orderables", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Patients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PatientCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Sex = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Patients", x => x.Id);
                    table.CheckConstraint("CK_Patients_Sex", "[Sex] IN ('Male', 'Female', 'Unknown')");
                });

            migrationBuilder.CreateTable(
                name: "SpecimenTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecimenTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Action = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EntityName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    OldValuesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewValuesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CorrelationId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditLogs_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DatasetImports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    FileSha256 = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                    RowsRead = table.Column<int>(type: "int", nullable: false),
                    RowsImported = table.Column<int>(type: "int", nullable: false),
                    ExactDuplicatesRemoved = table.Column<int>(type: "int", nullable: false),
                    OrderDuplicatesResolved = table.Column<int>(type: "int", nullable: false),
                    ConflictsFlagged = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ImportedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StartedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatasetImports", x => x.Id);
                    table.CheckConstraint("CK_DatasetImports_Status", "[Status] IN ('Running', 'Completed', 'Failed')");
                    table.ForeignKey(
                        name: "FK_DatasetImports_AspNetUsers_ImportedByUserId",
                        column: x => x.ImportedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RedrawCosts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EncounterTypeId = table.Column<int>(type: "int", nullable: false),
                    Cost = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RedrawCosts", x => x.Id);
                    table.CheckConstraint("CK_RedrawCosts_Cost", "[Cost] >= 0");
                    table.CheckConstraint("CK_RedrawCosts_EffectiveRange", "[EffectiveTo] IS NULL OR [EffectiveFrom] IS NULL OR [EffectiveTo] > [EffectiveFrom]");
                    table.ForeignKey(
                        name: "FK_RedrawCosts_EncounterTypes_EncounterTypeId",
                        column: x => x.EncounterTypeId,
                        principalTable: "EncounterTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HemolysisThresholds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderableId = table.Column<int>(type: "int", nullable: false),
                    ThresholdValue = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HemolysisThresholds", x => x.Id);
                    table.CheckConstraint("CK_HemolysisThresholds_EffectiveRange", "[EffectiveTo] IS NULL OR [EffectiveFrom] IS NULL OR [EffectiveTo] > [EffectiveFrom]");
                    table.CheckConstraint("CK_HemolysisThresholds_ThresholdValue", "[ThresholdValue] > 0");
                    table.ForeignKey(
                        name: "FK_HemolysisThresholds_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HemolysisThresholds_Orderables_OrderableId",
                        column: x => x.OrderableId,
                        principalTable: "Orderables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Specimens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SpecimenCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PatientId = table.Column<int>(type: "int", nullable: false),
                    CollectorId = table.Column<int>(type: "int", nullable: true),
                    SpecimenTypeId = table.Column<int>(type: "int", nullable: false),
                    DrawSiteId = table.Column<int>(type: "int", nullable: true),
                    NursingUnitId = table.Column<int>(type: "int", nullable: false),
                    EncounterTypeId = table.Column<int>(type: "int", nullable: false),
                    MedicalServiceId = table.Column<int>(type: "int", nullable: false),
                    PatientAgeYears = table.Column<byte>(type: "tinyint", nullable: true),
                    PatientAgeCategory = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CollectionDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CollectionDayOfMonth = table.Column<byte>(type: "tinyint", nullable: false),
                    CollectionTime = table.Column<TimeOnly>(type: "time(0)", precision: 0, nullable: false),
                    ActualSampleStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ActualStatusReason = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    ActualStatusVerifiedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ActualStatusVerifiedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    HasSourceDataConflict = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DatasetImportId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Specimens", x => x.Id);
                    table.CheckConstraint("CK_Specimens_ActualSampleStatus", "[ActualSampleStatus] IS NULL OR [ActualSampleStatus] IN ('Accepted', 'Rejected', 'Pending', 'NotApplicable')");
                    table.CheckConstraint("CK_Specimens_ActualStatusVerified", "[ActualSampleStatus] IS NULL OR [ActualSampleStatus] NOT IN ('Accepted', 'Rejected') OR ([ActualStatusVerifiedByUserId] IS NOT NULL AND [ActualStatusVerifiedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_Specimens_AgeConsistency", "([PatientAgeCategory] = 'Exact' AND [PatientAgeYears] IS NOT NULL AND [PatientAgeYears] <= 120) OR ([PatientAgeCategory] <> 'Exact' AND [PatientAgeYears] IS NULL)");
                    table.CheckConstraint("CK_Specimens_CollectionDateMatchesDay", "[CollectionDate] IS NULL OR [CollectionDayOfMonth] = DAY([CollectionDate])");
                    table.CheckConstraint("CK_Specimens_CollectionDayOfMonth", "[CollectionDayOfMonth] BETWEEN 1 AND 31");
                    table.CheckConstraint("CK_Specimens_PatientAgeCategory", "[PatientAgeCategory] IN ('Exact', 'Under18', 'Over89', 'Unknown')");
                    table.ForeignKey(
                        name: "FK_Specimens_AspNetUsers_ActualStatusVerifiedByUserId",
                        column: x => x.ActualStatusVerifiedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Specimens_Collectors_CollectorId",
                        column: x => x.CollectorId,
                        principalTable: "Collectors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Specimens_DatasetImports_DatasetImportId",
                        column: x => x.DatasetImportId,
                        principalTable: "DatasetImports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Specimens_DrawSites_DrawSiteId",
                        column: x => x.DrawSiteId,
                        principalTable: "DrawSites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Specimens_EncounterTypes_EncounterTypeId",
                        column: x => x.EncounterTypeId,
                        principalTable: "EncounterTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Specimens_MedicalServices_MedicalServiceId",
                        column: x => x.MedicalServiceId,
                        principalTable: "MedicalServices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Specimens_NursingUnits_NursingUnitId",
                        column: x => x.NursingUnitId,
                        principalTable: "NursingUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Specimens_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Specimens_SpecimenTypes_SpecimenTypeId",
                        column: x => x.SpecimenTypeId,
                        principalTable: "SpecimenTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Predictions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SpecimenId = table.Column<int>(type: "int", nullable: false),
                    MLModelVersionId = table.Column<int>(type: "int", nullable: true),
                    PredictionStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PredictedRiskLevel = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    RiskProbability = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: true),
                    PredictedRedrawRisk = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "Unknown"),
                    InputFeaturesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequestedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Predictions", x => x.Id);
                    table.CheckConstraint("CK_Predictions_CompletedHasResult", "[PredictionStatus] <> 'Completed' OR ([MLModelVersionId] IS NOT NULL AND [PredictedRiskLevel] IS NOT NULL)");
                    table.CheckConstraint("CK_Predictions_InputFeaturesJson", "ISJSON([InputFeaturesJson]) = 1");
                    table.CheckConstraint("CK_Predictions_NotCompletedHasNoResult", "[PredictionStatus] = 'Completed' OR ([PredictedRiskLevel] IS NULL AND [RiskProbability] IS NULL AND [PredictedRedrawRisk] = 'Unknown')");
                    table.CheckConstraint("CK_Predictions_PredictedRedrawRisk", "[PredictedRedrawRisk] IN ('True', 'False', 'Unknown')");
                    table.CheckConstraint("CK_Predictions_PredictedRiskLevel", "[PredictedRiskLevel] IS NULL OR [PredictedRiskLevel] IN ('Low', 'Medium', 'High')");
                    table.CheckConstraint("CK_Predictions_PredictionStatus", "[PredictionStatus] IN ('Completed', 'Pending', 'Failed', 'ServiceUnavailable')");
                    table.CheckConstraint("CK_Predictions_RiskProbability", "[RiskProbability] IS NULL OR [RiskProbability] BETWEEN 0 AND 1");
                    table.ForeignKey(
                        name: "FK_Predictions_AspNetUsers_RequestedByUserId",
                        column: x => x.RequestedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Predictions_MLModelVersions_MLModelVersionId",
                        column: x => x.MLModelVersionId,
                        principalTable: "MLModelVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Predictions_Specimens_SpecimenId",
                        column: x => x.SpecimenId,
                        principalTable: "Specimens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SpecimenOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SpecimenId = table.Column<int>(type: "int", nullable: false),
                    OrderableId = table.Column<int>(type: "int", nullable: false),
                    HasSourceDataConflict = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecimenOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SpecimenOrders_Orderables_OrderableId",
                        column: x => x.OrderableId,
                        principalTable: "Orderables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SpecimenOrders_Specimens_SpecimenId",
                        column: x => x.SpecimenId,
                        principalTable: "Specimens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PredictionFeedback",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PredictionId = table.Column<long>(type: "bigint", nullable: false),
                    SubmittedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WasUseful = table.Column<bool>(type: "bit", nullable: true),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PredictionFeedback", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PredictionFeedback_AspNetUsers_SubmittedByUserId",
                        column: x => x.SubmittedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PredictionFeedback_Predictions_PredictionId",
                        column: x => x.PredictionId,
                        principalTable: "Predictions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HemolysisResults",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SpecimenOrderId = table.Column<int>(type: "int", nullable: false),
                    HemolysisIndex = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: true),
                    HemolysisThresholdId = table.Column<int>(type: "int", nullable: true),
                    AppliedThresholdValue = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: true),
                    HemolysisBasedStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StatusRule = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ResultSource = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EnteredByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HemolysisResults", x => x.Id);
                    table.CheckConstraint("CK_HemolysisResults_HemolysisBasedStatus", "[HemolysisBasedStatus] IN ('BelowThreshold', 'ThresholdExceeded', 'Unknown')");
                    table.CheckConstraint("CK_HemolysisResults_HemolysisIndex", "[HemolysisIndex] IS NULL OR [HemolysisIndex] >= 0");
                    table.CheckConstraint("CK_HemolysisResults_ResultSource", "[ResultSource] IN ('Imported', 'Manual', 'Instrument')");
                    table.CheckConstraint("CK_HemolysisResults_StatusMatchesRule", "(([HemolysisIndex] IS NULL OR [AppliedThresholdValue] IS NULL) AND [HemolysisBasedStatus] = 'Unknown') OR ([HemolysisIndex] IS NOT NULL AND [AppliedThresholdValue] IS NOT NULL AND [HemolysisBasedStatus] = CASE WHEN [HemolysisIndex] >= [AppliedThresholdValue] THEN 'ThresholdExceeded' ELSE 'BelowThreshold' END)");
                    table.ForeignKey(
                        name: "FK_HemolysisResults_AspNetUsers_EnteredByUserId",
                        column: x => x.EnteredByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HemolysisResults_HemolysisThresholds_HemolysisThresholdId",
                        column: x => x.HemolysisThresholdId,
                        principalTable: "HemolysisThresholds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HemolysisResults_SpecimenOrders_SpecimenOrderId",
                        column: x => x.SpecimenOrderId,
                        principalTable: "SpecimenOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EntityName_EntityId",
                table: "AuditLogs",
                columns: new[] { "EntityName", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_OccurredAt",
                table: "AuditLogs",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId",
                table: "AuditLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Collectors_Code",
                table: "Collectors",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DatasetImports_ImportedByUserId",
                table: "DatasetImports",
                column: "ImportedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DrawSites_Name",
                table: "DrawSites",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EncounterTypes_Name",
                table: "EncounterTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HemolysisResults_EnteredByUserId",
                table: "HemolysisResults",
                column: "EnteredByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_HemolysisResults_HemolysisBasedStatus",
                table: "HemolysisResults",
                column: "HemolysisBasedStatus");

            migrationBuilder.CreateIndex(
                name: "IX_HemolysisResults_HemolysisThresholdId",
                table: "HemolysisResults",
                column: "HemolysisThresholdId");

            migrationBuilder.CreateIndex(
                name: "IX_HemolysisResults_SpecimenOrderId",
                table: "HemolysisResults",
                column: "SpecimenOrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HemolysisThresholds_CreatedByUserId",
                table: "HemolysisThresholds",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_HemolysisThresholds_OrderableId_EffectiveFrom",
                table: "HemolysisThresholds",
                columns: new[] { "OrderableId", "EffectiveFrom" },
                unique: true)
                .Annotation("SqlServer:Include", new[] { "EffectiveTo", "ThresholdValue" });

            migrationBuilder.CreateIndex(
                name: "IX_MedicalServices_Name",
                table: "MedicalServices",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MLModelVersions_IsActive",
                table: "MLModelVersions",
                column: "IsActive",
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_MLModelVersions_VersionLabel",
                table: "MLModelVersions",
                column: "VersionLabel",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NursingUnits_Code",
                table: "NursingUnits",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orderables_Name",
                table: "Orderables",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Patients_PatientCode",
                table: "Patients",
                column: "PatientCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PredictionFeedback_PredictionId",
                table: "PredictionFeedback",
                column: "PredictionId");

            migrationBuilder.CreateIndex(
                name: "IX_PredictionFeedback_SubmittedByUserId",
                table: "PredictionFeedback",
                column: "SubmittedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Predictions_MLModelVersionId",
                table: "Predictions",
                column: "MLModelVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_Predictions_RequestedByUserId",
                table: "Predictions",
                column: "RequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Predictions_SpecimenId_RequestedAt",
                table: "Predictions",
                columns: new[] { "SpecimenId", "RequestedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_RedrawCosts_EncounterTypeId_EffectiveFrom",
                table: "RedrawCosts",
                columns: new[] { "EncounterTypeId", "EffectiveFrom" },
                unique: true)
                .Annotation("SqlServer:Include", new[] { "EffectiveTo", "Cost" });

            migrationBuilder.CreateIndex(
                name: "IX_SpecimenOrders_OrderableId",
                table: "SpecimenOrders",
                column: "OrderableId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecimenOrders_OrderCode",
                table: "SpecimenOrders",
                column: "OrderCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SpecimenOrders_SpecimenId",
                table: "SpecimenOrders",
                column: "SpecimenId")
                .Annotation("SqlServer:Include", new[] { "OrderableId" });

            migrationBuilder.CreateIndex(
                name: "IX_Specimens_ActualSampleStatus",
                table: "Specimens",
                column: "ActualSampleStatus",
                filter: "[ActualSampleStatus] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Specimens_ActualStatusVerifiedByUserId",
                table: "Specimens",
                column: "ActualStatusVerifiedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Specimens_CollectorId",
                table: "Specimens",
                column: "CollectorId");

            migrationBuilder.CreateIndex(
                name: "IX_Specimens_DatasetImportId",
                table: "Specimens",
                column: "DatasetImportId");

            migrationBuilder.CreateIndex(
                name: "IX_Specimens_DrawSiteId",
                table: "Specimens",
                column: "DrawSiteId");

            migrationBuilder.CreateIndex(
                name: "IX_Specimens_EncounterTypeId_CollectionDayOfMonth",
                table: "Specimens",
                columns: new[] { "EncounterTypeId", "CollectionDayOfMonth" });

            migrationBuilder.CreateIndex(
                name: "IX_Specimens_MedicalServiceId",
                table: "Specimens",
                column: "MedicalServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Specimens_NursingUnitId",
                table: "Specimens",
                column: "NursingUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_Specimens_PatientId",
                table: "Specimens",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Specimens_SpecimenCode",
                table: "Specimens",
                column: "SpecimenCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Specimens_SpecimenTypeId",
                table: "Specimens",
                column: "SpecimenTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecimenTypes_Code",
                table: "SpecimenTypes",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "HemolysisResults");

            migrationBuilder.DropTable(
                name: "PredictionFeedback");

            migrationBuilder.DropTable(
                name: "RedrawCosts");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "HemolysisThresholds");

            migrationBuilder.DropTable(
                name: "SpecimenOrders");

            migrationBuilder.DropTable(
                name: "Predictions");

            migrationBuilder.DropTable(
                name: "Orderables");

            migrationBuilder.DropTable(
                name: "MLModelVersions");

            migrationBuilder.DropTable(
                name: "Specimens");

            migrationBuilder.DropTable(
                name: "Collectors");

            migrationBuilder.DropTable(
                name: "DatasetImports");

            migrationBuilder.DropTable(
                name: "DrawSites");

            migrationBuilder.DropTable(
                name: "EncounterTypes");

            migrationBuilder.DropTable(
                name: "MedicalServices");

            migrationBuilder.DropTable(
                name: "NursingUnits");

            migrationBuilder.DropTable(
                name: "Patients");

            migrationBuilder.DropTable(
                name: "SpecimenTypes");

            migrationBuilder.DropTable(
                name: "AspNetUsers");
        }
    }
}
