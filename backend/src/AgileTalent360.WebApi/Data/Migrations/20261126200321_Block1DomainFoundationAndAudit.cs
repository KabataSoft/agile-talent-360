using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AgileTalent360.WebApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Block1DomainFoundationAndAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Module = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EntityName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, defaultValue: "System"),
                    EntityId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ActorType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "UnauthenticatedLocalOperator"),
                    PerformedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Result = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Success"),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    IpAddress = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Details = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_logs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "bpm_benchmark_references",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BenchmarkCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProcessName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    AsIsMinutes = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    ToBeEstimatedMinutes = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    ExpectedReductionPercentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    MethodologyNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    IsAcademicReferenceOnly = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    RecordedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bpm_benchmark_references", x => x.Id);
                    table.CheckConstraint("CK_bpm_benchmark_references_academic_only", "\"IsAcademicReferenceOnly\" = TRUE");
                    table.CheckConstraint("CK_bpm_benchmark_references_positive_minutes", "\"AsIsMinutes\" > 0 AND \"ToBeEstimatedMinutes\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "candidates",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CandidateCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FullName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Location = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Headline = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Skills = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ExperienceSummary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ExpectedSalary = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    ExpectedSalaryCurrency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "CRC"),
                    IsAvailable = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidates", x => x.Id);
                    table.CheckConstraint("CK_candidates_currency", "\"ExpectedSalaryCurrency\" IN ('CRC', 'USD')");
                    table.CheckConstraint("CK_candidates_expected_salary", "\"ExpectedSalary\" IS NULL OR \"ExpectedSalary\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "clients",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    LegalName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    TaxId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Industry = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Address = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Country = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false, defaultValue: "Costa Rica"),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_clients", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "service_catalog_items",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsOperationalInCurrentPhase = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_catalog_items", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "client_contacts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientId = table.Column<long>(type: "bigint", nullable: false),
                    FullName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    JobTitle = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_client_contacts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_client_contacts_clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "commercial_opportunities",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OpportunityCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ClientId = table.Column<long>(type: "bigint", nullable: false),
                    ServiceCatalogItemId = table.Column<long>(type: "bigint", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Stage = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false, defaultValue: "Contacto"),
                    Probability = table.Column<int>(type: "integer", nullable: false, defaultValue: 10),
                    EstimatedAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "CRC"),
                    ExpectedCloseDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResponsibleName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Abierta"),
                    LossReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ClosedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_opportunities", x => x.Id);
                    table.CheckConstraint("CK_commercial_opportunities_amount", "\"EstimatedAmount\" >= 0");
                    table.CheckConstraint("CK_commercial_opportunities_currency", "\"Currency\" IN ('CRC', 'USD')");
                    table.CheckConstraint("CK_commercial_opportunities_loss_reason", "\"Status\" <> 'Perdida' OR (\"LossReason\" IS NOT NULL AND length(trim(\"LossReason\")) > 0)");
                    table.CheckConstraint("CK_commercial_opportunities_probability", "\"Probability\" IN (10, 30, 60, 80, 100)");
                    table.CheckConstraint("CK_commercial_opportunities_stage", "\"Stage\" IN ('Contacto', 'ReunionNecesidades', 'PropuestaEnviada', 'Negociacion', 'ContratoFirmado')");
                    table.CheckConstraint("CK_commercial_opportunities_status", "\"Status\" IN ('Abierta', 'Ganada', 'Perdida')");
                    table.ForeignKey(
                        name: "FK_commercial_opportunities_clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commercial_opportunities_service_catalog_items_ServiceCatal~",
                        column: x => x.ServiceCatalogItemId,
                        principalTable: "service_catalog_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "commercial_activities",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OpportunityId = table.Column<long>(type: "bigint", nullable: false),
                    ActivityType = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ScheduledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ResponsibleName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    IsCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_activities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_commercial_activities_commercial_opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "commercial_opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "contracts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ContractNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ClientId = table.Column<long>(type: "bigint", nullable: false),
                    OpportunityId = table.Column<long>(type: "bigint", nullable: false),
                    ServiceCatalogItemId = table.Column<long>(type: "bigint", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FeeType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AgreedAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "CRC"),
                    StartDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Borrador"),
                    IsAccepted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    AcceptedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AcceptedByClientContact = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    TermsSummary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contracts", x => x.Id);
                    table.CheckConstraint("CK_contracts_acceptance_consistency", "(\"IsAccepted\" = FALSE AND \"Status\" <> 'Aceptado') OR (\"IsAccepted\" = TRUE AND \"Status\" = 'Aceptado' AND \"AcceptedAtUtc\" IS NOT NULL AND \"AcceptedByClientContact\" IS NOT NULL AND length(trim(\"AcceptedByClientContact\")) > 0)");
                    table.CheckConstraint("CK_contracts_amount", "\"AgreedAmount\" >= 0");
                    table.CheckConstraint("CK_contracts_currency", "\"Currency\" IN ('CRC', 'USD')");
                    table.CheckConstraint("CK_contracts_status", "\"Status\" IN ('Borrador', 'PendienteAceptacion', 'Aceptado', 'Cancelado')");
                    table.ForeignKey(
                        name: "FK_contracts_clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_contracts_commercial_opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "commercial_opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_contracts_service_catalog_items_ServiceCatalogItemId",
                        column: x => x.ServiceCatalogItemId,
                        principalTable: "service_catalog_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "opportunity_stage_histories",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OpportunityId = table.Column<long>(type: "bigint", nullable: false),
                    PreviousStage = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    NewStage = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    NewProbability = table.Column<int>(type: "integer", nullable: false),
                    ChangedByActor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opportunity_stage_histories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_opportunity_stage_histories_commercial_opportunities_Opport~",
                        column: x => x.OpportunityId,
                        principalTable: "commercial_opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "services",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ServiceCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ClientId = table.Column<long>(type: "bigint", nullable: false),
                    OpportunityId = table.Column<long>(type: "bigint", nullable: false),
                    ContractId = table.Column<long>(type: "bigint", nullable: false),
                    ServiceCatalogItemId = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "PendienteActivacion"),
                    StartDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_services", x => x.Id);
                    table.CheckConstraint("CK_services_status", "\"Status\" IN ('PendienteActivacion', 'Activo', 'EnEjecucion', 'Finalizado', 'Suspendido')");
                    table.ForeignKey(
                        name: "FK_services_clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_services_commercial_opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "commercial_opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_services_contracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "contracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_services_service_catalog_items_ServiceCatalogItemId",
                        column: x => x.ServiceCatalogItemId,
                        principalTable: "service_catalog_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "job_positions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    JobCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ServiceId = table.Column<long>(type: "bigint", nullable: false),
                    ClientId = table.Column<long>(type: "bigint", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Requirements = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Location = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    PlazasCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    SalaryMin = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    SalaryMax = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "CRC"),
                    ResponsibleName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Activa"),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_job_positions", x => x.Id);
                    table.CheckConstraint("CK_job_positions_currency", "\"Currency\" IN ('CRC', 'USD')");
                    table.CheckConstraint("CK_job_positions_plazas", "\"PlazasCount\" >= 1");
                    table.CheckConstraint("CK_job_positions_salary_range", "(\"SalaryMin\" IS NULL OR \"SalaryMin\" >= 0) AND (\"SalaryMax\" IS NULL OR \"SalaryMax\" >= 0) AND (\"SalaryMin\" IS NULL OR \"SalaryMax\" IS NULL OR \"SalaryMax\" >= \"SalaryMin\")");
                    table.CheckConstraint("CK_job_positions_status", "\"Status\" IN ('Borrador', 'Activa', 'EnEvaluacion', 'Cerrada', 'Cancelada')");
                    table.ForeignKey(
                        name: "FK_job_positions_clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_job_positions_services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "job_applications",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    JobPositionId = table.Column<long>(type: "bigint", nullable: false),
                    CandidateId = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false, defaultValue: "Postulado"),
                    ApplicationDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExperienceNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    SkillsEvaluation = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Observations = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    DiscardReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_job_applications", x => x.Id);
                    table.CheckConstraint("CK_job_applications_status", "\"Status\" IN ('Postulado', 'FiltroCurricular', 'EnEntrevistas', 'Referencias', 'TernaFinal', 'OfertaPresentada', 'Contratado', 'Descartado')");
                    table.ForeignKey(
                        name: "FK_job_applications_candidates_CandidateId",
                        column: x => x.CandidateId,
                        principalTable: "candidates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_job_applications_job_positions_JobPositionId",
                        column: x => x.JobPositionId,
                        principalTable: "job_positions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "client_decisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    JobApplicationId = table.Column<long>(type: "bigint", nullable: false),
                    DecisionDeadlineUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DecisionStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Pendiente"),
                    DecisionDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DecidedByContact = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Observations = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_client_decisions", x => x.Id);
                    table.CheckConstraint("CK_client_decisions_status", "\"DecisionStatus\" IN ('Pendiente', 'Aceptado', 'Rechazado', 'EnEspera')");
                    table.ForeignKey(
                        name: "FK_client_decisions_job_applications_JobApplicationId",
                        column: x => x.JobApplicationId,
                        principalTable: "job_applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "interviews",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    JobApplicationId = table.Column<long>(type: "bigint", nullable: false),
                    RoundNumber = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    InterviewType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ScheduledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    InterviewerName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ModalityOrLocation = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Programada"),
                    ResultOutcome = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    FeedbackNotes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interviews", x => x.Id);
                    table.CheckConstraint("CK_interviews_round", "\"RoundNumber\" >= 1");
                    table.CheckConstraint("CK_interviews_status", "\"Status\" IN ('Programada', 'Completada', 'Reprogramada', 'Cancelada')");
                    table.ForeignKey(
                        name: "FK_interviews_job_applications_JobApplicationId",
                        column: x => x.JobApplicationId,
                        principalTable: "job_applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "job_application_histories",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    JobApplicationId = table.Column<long>(type: "bigint", nullable: false),
                    PreviousStatus = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    NewStatus = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ChangedByActor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_job_application_histories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_job_application_histories_job_applications_JobApplicationId",
                        column: x => x.JobApplicationId,
                        principalTable: "job_applications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_EntityName_EntityId",
                table: "audit_logs",
                columns: new[] { "EntityName", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_Module",
                table: "audit_logs",
                column: "Module");

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_Timestamp",
                table: "audit_logs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_bpm_benchmark_references_BenchmarkCode",
                table: "bpm_benchmark_references",
                column: "BenchmarkCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_candidates_CandidateCode",
                table: "candidates",
                column: "CandidateCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_candidates_Email",
                table: "candidates",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_client_contacts_ClientId_Email",
                table: "client_contacts",
                columns: new[] { "ClientId", "Email" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_client_decisions_DecisionStatus_DecisionDeadlineUtc",
                table: "client_decisions",
                columns: new[] { "DecisionStatus", "DecisionDeadlineUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_client_decisions_JobApplicationId",
                table: "client_decisions",
                column: "JobApplicationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_clients_ClientCode",
                table: "clients",
                column: "ClientCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_clients_IsActive",
                table: "clients",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_clients_Name",
                table: "clients",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_clients_TaxId",
                table: "clients",
                column: "TaxId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_commercial_activities_OpportunityId_ScheduledAtUtc",
                table: "commercial_activities",
                columns: new[] { "OpportunityId", "ScheduledAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_opportunities_ClientId",
                table: "commercial_opportunities",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_opportunities_OpportunityCode",
                table: "commercial_opportunities",
                column: "OpportunityCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_commercial_opportunities_ServiceCatalogItemId",
                table: "commercial_opportunities",
                column: "ServiceCatalogItemId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_opportunities_Status_Stage",
                table: "commercial_opportunities",
                columns: new[] { "Status", "Stage" });

            migrationBuilder.CreateIndex(
                name: "IX_contracts_ClientId",
                table: "contracts",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_contracts_ContractNumber",
                table: "contracts",
                column: "ContractNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_contracts_OpportunityId",
                table: "contracts",
                column: "OpportunityId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_contracts_ServiceCatalogItemId",
                table: "contracts",
                column: "ServiceCatalogItemId");

            migrationBuilder.CreateIndex(
                name: "IX_interviews_JobApplicationId_ScheduledAtUtc",
                table: "interviews",
                columns: new[] { "JobApplicationId", "ScheduledAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_interviews_Status",
                table: "interviews",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_job_application_histories_JobApplicationId_ChangedAtUtc",
                table: "job_application_histories",
                columns: new[] { "JobApplicationId", "ChangedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_job_applications_CandidateId",
                table: "job_applications",
                column: "CandidateId");

            migrationBuilder.CreateIndex(
                name: "IX_job_applications_JobPositionId_CandidateId",
                table: "job_applications",
                columns: new[] { "JobPositionId", "CandidateId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_job_applications_Status",
                table: "job_applications",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_job_positions_ClientId",
                table: "job_positions",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_job_positions_JobCode",
                table: "job_positions",
                column: "JobCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_job_positions_ServiceId",
                table: "job_positions",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_job_positions_Status_ClientId",
                table: "job_positions",
                columns: new[] { "Status", "ClientId" });

            migrationBuilder.CreateIndex(
                name: "IX_opportunity_stage_histories_OpportunityId_ChangedAtUtc",
                table: "opportunity_stage_histories",
                columns: new[] { "OpportunityId", "ChangedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_service_catalog_items_Code",
                table: "service_catalog_items",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_service_catalog_items_Name",
                table: "service_catalog_items",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_services_ClientId",
                table: "services",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_services_ContractId",
                table: "services",
                column: "ContractId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_services_OpportunityId",
                table: "services",
                column: "OpportunityId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_services_ServiceCatalogItemId",
                table: "services",
                column: "ServiceCatalogItemId");

            migrationBuilder.CreateIndex(
                name: "IX_services_ServiceCode",
                table: "services",
                column: "ServiceCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "bpm_benchmark_references");

            migrationBuilder.DropTable(
                name: "client_contacts");

            migrationBuilder.DropTable(
                name: "client_decisions");

            migrationBuilder.DropTable(
                name: "commercial_activities");

            migrationBuilder.DropTable(
                name: "interviews");

            migrationBuilder.DropTable(
                name: "job_application_histories");

            migrationBuilder.DropTable(
                name: "opportunity_stage_histories");

            migrationBuilder.DropTable(
                name: "job_applications");

            migrationBuilder.DropTable(
                name: "candidates");

            migrationBuilder.DropTable(
                name: "job_positions");

            migrationBuilder.DropTable(
                name: "services");

            migrationBuilder.DropTable(
                name: "contracts");

            migrationBuilder.DropTable(
                name: "commercial_opportunities");

            migrationBuilder.DropTable(
                name: "clients");

            migrationBuilder.DropTable(
                name: "service_catalog_items");
        }
    }
}
