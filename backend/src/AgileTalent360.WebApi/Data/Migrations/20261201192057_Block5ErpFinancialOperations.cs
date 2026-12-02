using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AgileTalent360.WebApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Block5ErpFinancialOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "service_cost_entries",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CostCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ClientId = table.Column<long>(type: "bigint", nullable: false),
                    ContractId = table.Column<long>(type: "bigint", nullable: false),
                    ServiceId = table.Column<long>(type: "bigint", nullable: false),
                    JobPositionId = table.Column<long>(type: "bigint", nullable: true),
                    ResponsibleTeamMemberId = table.Column<long>(type: "bigint", nullable: true),
                    RecordedByName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CostNature = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Real"),
                    EntryType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Registro"),
                    AdjustmentOfCostEntryId = table.Column<long>(type: "bigint", nullable: true),
                    AdjustmentReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CostCategory = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false, defaultValue: "GastosOperativosServicio"),
                    Concept = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    HoursWorked = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    HourlyRate = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "CRC"),
                    EffectiveDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DocumentReference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ExchangeRate = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    ExchangeRateDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExchangeRateSource = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Observations = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_cost_entries", x => x.Id);
                    table.CheckConstraint("CK_service_cost_entries_amount_and_adjustment", "(\"EntryType\" = 'Registro' AND \"Amount\" > 0 AND \"AdjustmentOfCostEntryId\" IS NULL) OR (\"EntryType\" = 'AjusteRectificativo' AND \"Amount\" <> 0 AND \"AdjustmentOfCostEntryId\" IS NOT NULL AND \"AdjustmentReason\" IS NOT NULL AND length(trim(\"AdjustmentReason\")) >= 10)");
                    table.CheckConstraint("CK_service_cost_entries_category", "\"CostCategory\" IN ('HorasReclutamiento', 'EvaluacionesEntrevistas', 'ServiciosTerceros', 'PublicacionesCaptacion', 'HerramientasTecnologicas', 'GastosOperativosServicio')");
                    table.CheckConstraint("CK_service_cost_entries_currency", "\"Currency\" IN ('CRC', 'USD')");
                    table.CheckConstraint("CK_service_cost_entries_entry_type", "\"EntryType\" IN ('Registro', 'AjusteRectificativo')");
                    table.CheckConstraint("CK_service_cost_entries_exchange_rate", "(\"ExchangeRate\" IS NULL AND \"ExchangeRateDateUtc\" IS NULL AND \"ExchangeRateSource\" IS NULL) OR (\"ExchangeRate\" IS NOT NULL AND \"ExchangeRate\" > 0 AND \"ExchangeRateDateUtc\" IS NOT NULL AND \"ExchangeRateSource\" IS NOT NULL AND length(trim(\"ExchangeRateSource\")) > 0)");
                    table.CheckConstraint("CK_service_cost_entries_hours_rate", "(\"HoursWorked\" IS NULL AND \"HourlyRate\" IS NULL) OR (\"HoursWorked\" IS NOT NULL AND \"HoursWorked\" > 0 AND \"HourlyRate\" IS NOT NULL AND \"HourlyRate\" > 0)");
                    table.CheckConstraint("CK_service_cost_entries_nature", "\"CostNature\" IN ('Estimado', 'Real')");
                    table.ForeignKey(
                        name: "FK_service_cost_entries_clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_cost_entries_contracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "contracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_cost_entries_job_positions_JobPositionId",
                        column: x => x.JobPositionId,
                        principalTable: "job_positions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_cost_entries_service_cost_entries_AdjustmentOfCostE~",
                        column: x => x.AdjustmentOfCostEntryId,
                        principalTable: "service_cost_entries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_cost_entries_services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_cost_entries_team_members_ResponsibleTeamMemberId",
                        column: x => x.ResponsibleTeamMemberId,
                        principalTable: "team_members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "service_revenue_entries",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RevenueCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ClientId = table.Column<long>(type: "bigint", nullable: false),
                    ContractId = table.Column<long>(type: "bigint", nullable: false),
                    ServiceId = table.Column<long>(type: "bigint", nullable: false),
                    JobPositionId = table.Column<long>(type: "bigint", nullable: true),
                    ResponsibleTeamMemberId = table.Column<long>(type: "bigint", nullable: true),
                    RecordedByName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    EntryType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Registro"),
                    AdjustmentOfRevenueEntryId = table.Column<long>(type: "bigint", nullable: true),
                    AdjustmentReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Concept = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "CRC"),
                    EconomicStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Registrado"),
                    EffectiveDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DocumentReference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    BilledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CollectedAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    CollectedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PaymentReference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ExchangeRate = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    ExchangeRateDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExchangeRateSource = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Observations = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_revenue_entries", x => x.Id);
                    table.CheckConstraint("CK_service_revenue_entries_amount_and_adjustment", "(\"EntryType\" = 'Registro' AND \"Amount\" > 0 AND \"AdjustmentOfRevenueEntryId\" IS NULL) OR (\"EntryType\" = 'AjusteRectificativo' AND \"Amount\" <> 0 AND \"AdjustmentOfRevenueEntryId\" IS NOT NULL AND \"AdjustmentReason\" IS NOT NULL AND length(trim(\"AdjustmentReason\")) >= 10)");
                    table.CheckConstraint("CK_service_revenue_entries_collection_consistency", "(\"EntryType\" = 'AjusteRectificativo' AND \"CollectedAmount\" = 0) OR (\"EntryType\" = 'Registro' AND \"CollectedAmount\" >= 0 AND \"CollectedAmount\" <= \"Amount\" AND ((\"EconomicStatus\" IN ('Registrado', 'Facturado', 'Anulado') AND \"CollectedAmount\" = 0) OR (\"EconomicStatus\" = 'ParcialmenteCobrado' AND \"CollectedAmount\" > 0 AND \"CollectedAmount\" < \"Amount\" AND \"CollectedAtUtc\" IS NOT NULL) OR (\"EconomicStatus\" = 'Cobrado' AND \"CollectedAmount\" = \"Amount\" AND \"CollectedAtUtc\" IS NOT NULL)))");
                    table.CheckConstraint("CK_service_revenue_entries_currency", "\"Currency\" IN ('CRC', 'USD')");
                    table.CheckConstraint("CK_service_revenue_entries_entry_type", "\"EntryType\" IN ('Registro', 'AjusteRectificativo')");
                    table.CheckConstraint("CK_service_revenue_entries_exchange_rate", "(\"ExchangeRate\" IS NULL AND \"ExchangeRateDateUtc\" IS NULL AND \"ExchangeRateSource\" IS NULL) OR (\"ExchangeRate\" IS NOT NULL AND \"ExchangeRate\" > 0 AND \"ExchangeRateDateUtc\" IS NOT NULL AND \"ExchangeRateSource\" IS NOT NULL AND length(trim(\"ExchangeRateSource\")) > 0)");
                    table.CheckConstraint("CK_service_revenue_entries_status", "\"EconomicStatus\" IN ('Registrado', 'Facturado', 'ParcialmenteCobrado', 'Cobrado', 'Anulado')");
                    table.ForeignKey(
                        name: "FK_service_revenue_entries_clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_revenue_entries_contracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "contracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_revenue_entries_job_positions_JobPositionId",
                        column: x => x.JobPositionId,
                        principalTable: "job_positions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_revenue_entries_service_revenue_entries_AdjustmentO~",
                        column: x => x.AdjustmentOfRevenueEntryId,
                        principalTable: "service_revenue_entries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_revenue_entries_services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_revenue_entries_team_members_ResponsibleTeamMemberId",
                        column: x => x.ResponsibleTeamMemberId,
                        principalTable: "team_members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_service_cost_entries_AdjustmentOfCostEntryId",
                table: "service_cost_entries",
                column: "AdjustmentOfCostEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_service_cost_entries_ClientId",
                table: "service_cost_entries",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_service_cost_entries_ContractId_Currency",
                table: "service_cost_entries",
                columns: new[] { "ContractId", "Currency" });

            migrationBuilder.CreateIndex(
                name: "IX_service_cost_entries_CostCode",
                table: "service_cost_entries",
                column: "CostCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_service_cost_entries_JobPositionId",
                table: "service_cost_entries",
                column: "JobPositionId");

            migrationBuilder.CreateIndex(
                name: "IX_service_cost_entries_ResponsibleTeamMemberId",
                table: "service_cost_entries",
                column: "ResponsibleTeamMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_service_cost_entries_ServiceId_CostNature_CostCategory",
                table: "service_cost_entries",
                columns: new[] { "ServiceId", "CostNature", "CostCategory" });

            migrationBuilder.CreateIndex(
                name: "IX_service_cost_entries_ServiceId_EffectiveDateUtc",
                table: "service_cost_entries",
                columns: new[] { "ServiceId", "EffectiveDateUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_service_revenue_entries_AdjustmentOfRevenueEntryId",
                table: "service_revenue_entries",
                column: "AdjustmentOfRevenueEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_service_revenue_entries_ClientId_EconomicStatus",
                table: "service_revenue_entries",
                columns: new[] { "ClientId", "EconomicStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_service_revenue_entries_ContractId_Currency",
                table: "service_revenue_entries",
                columns: new[] { "ContractId", "Currency" });

            migrationBuilder.CreateIndex(
                name: "IX_service_revenue_entries_JobPositionId",
                table: "service_revenue_entries",
                column: "JobPositionId");

            migrationBuilder.CreateIndex(
                name: "IX_service_revenue_entries_ResponsibleTeamMemberId",
                table: "service_revenue_entries",
                column: "ResponsibleTeamMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_service_revenue_entries_RevenueCode",
                table: "service_revenue_entries",
                column: "RevenueCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_service_revenue_entries_ServiceId_EffectiveDateUtc",
                table: "service_revenue_entries",
                columns: new[] { "ServiceId", "EffectiveDateUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "service_cost_entries");

            migrationBuilder.DropTable(
                name: "service_revenue_entries");
        }
    }
}
