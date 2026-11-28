using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AgileTalent360.WebApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bti29PrioritizationAndTeamConsolidation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<long>(
                name: "ServiceId",
                table: "job_positions",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<DateTime>(
                name: "ClosedAtUtc",
                table: "job_positions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OpenedAtUtc",
                table: "job_positions",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP");

            migrationBuilder.AddColumn<string>(
                name: "Priority",
                table: "job_positions",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Media");

            migrationBuilder.AddColumn<long>(
                name: "ResponsibleTeamMemberId",
                table: "job_positions",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TargetFillDateUtc",
                table: "job_positions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CurrentSelectionStageId",
                table: "job_applications",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SelectionStageId",
                table: "job_application_histories",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ResponsibleTeamMemberId",
                table: "commercial_opportunities",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "selection_stages",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StageCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    StageName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SequenceOrder = table.Column<int>(type: "integer", nullable: false),
                    ProgressPercentage = table.Column<int>(type: "integer", nullable: false),
                    IsActiveFunnelStage = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsTerminalClosedStage = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_selection_stages", x => x.Id);
                    table.CheckConstraint("CK_selection_stages_progress", "\"ProgressPercentage\" >= 0 AND \"ProgressPercentage\" <= 100");
                });

            migrationBuilder.CreateTable(
                name: "team_members",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MemberCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FullName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    RoleTitle = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Department = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, defaultValue: "Reclutamiento y Selección"),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsSyntheticData = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_team_members", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_job_positions_OpenedAtUtc",
                table: "job_positions",
                column: "OpenedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_job_positions_Priority",
                table: "job_positions",
                column: "Priority");

            migrationBuilder.CreateIndex(
                name: "IX_job_positions_ResponsibleTeamMemberId",
                table: "job_positions",
                column: "ResponsibleTeamMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_job_positions_TargetFillDateUtc",
                table: "job_positions",
                column: "TargetFillDateUtc");

            migrationBuilder.AddCheckConstraint(
                name: "CK_job_positions_priority",
                table: "job_positions",
                sql: "\"Priority\" IN ('Baja', 'Media', 'Alta', 'Critica')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_job_positions_target_dates",
                table: "job_positions",
                sql: "\"TargetFillDateUtc\" IS NULL OR \"TargetFillDateUtc\" >= \"OpenedAtUtc\"");

            migrationBuilder.CreateIndex(
                name: "IX_job_applications_CurrentSelectionStageId",
                table: "job_applications",
                column: "CurrentSelectionStageId");

            migrationBuilder.CreateIndex(
                name: "IX_job_application_histories_SelectionStageId",
                table: "job_application_histories",
                column: "SelectionStageId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_opportunities_ResponsibleTeamMemberId",
                table: "commercial_opportunities",
                column: "ResponsibleTeamMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_selection_stages_SequenceOrder",
                table: "selection_stages",
                column: "SequenceOrder",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_selection_stages_StageCode",
                table: "selection_stages",
                column: "StageCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_selection_stages_StageName",
                table: "selection_stages",
                column: "StageName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_team_members_Email",
                table: "team_members",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_team_members_IsActive",
                table: "team_members",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_team_members_MemberCode",
                table: "team_members",
                column: "MemberCode",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_commercial_opportunities_team_members_ResponsibleTeamMember~",
                table: "commercial_opportunities",
                column: "ResponsibleTeamMemberId",
                principalTable: "team_members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_job_application_histories_selection_stages_SelectionStageId",
                table: "job_application_histories",
                column: "SelectionStageId",
                principalTable: "selection_stages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_job_applications_selection_stages_CurrentSelectionStageId",
                table: "job_applications",
                column: "CurrentSelectionStageId",
                principalTable: "selection_stages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_job_positions_team_members_ResponsibleTeamMemberId",
                table: "job_positions",
                column: "ResponsibleTeamMemberId",
                principalTable: "team_members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_commercial_opportunities_team_members_ResponsibleTeamMember~",
                table: "commercial_opportunities");

            migrationBuilder.DropForeignKey(
                name: "FK_job_application_histories_selection_stages_SelectionStageId",
                table: "job_application_histories");

            migrationBuilder.DropForeignKey(
                name: "FK_job_applications_selection_stages_CurrentSelectionStageId",
                table: "job_applications");

            migrationBuilder.DropForeignKey(
                name: "FK_job_positions_team_members_ResponsibleTeamMemberId",
                table: "job_positions");

            migrationBuilder.DropTable(
                name: "selection_stages");

            migrationBuilder.DropTable(
                name: "team_members");

            migrationBuilder.DropIndex(
                name: "IX_job_positions_OpenedAtUtc",
                table: "job_positions");

            migrationBuilder.DropIndex(
                name: "IX_job_positions_Priority",
                table: "job_positions");

            migrationBuilder.DropIndex(
                name: "IX_job_positions_ResponsibleTeamMemberId",
                table: "job_positions");

            migrationBuilder.DropIndex(
                name: "IX_job_positions_TargetFillDateUtc",
                table: "job_positions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_job_positions_priority",
                table: "job_positions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_job_positions_target_dates",
                table: "job_positions");

            migrationBuilder.DropIndex(
                name: "IX_job_applications_CurrentSelectionStageId",
                table: "job_applications");

            migrationBuilder.DropIndex(
                name: "IX_job_application_histories_SelectionStageId",
                table: "job_application_histories");

            migrationBuilder.DropIndex(
                name: "IX_commercial_opportunities_ResponsibleTeamMemberId",
                table: "commercial_opportunities");

            migrationBuilder.DropColumn(
                name: "ClosedAtUtc",
                table: "job_positions");

            migrationBuilder.DropColumn(
                name: "OpenedAtUtc",
                table: "job_positions");

            migrationBuilder.DropColumn(
                name: "Priority",
                table: "job_positions");

            migrationBuilder.DropColumn(
                name: "ResponsibleTeamMemberId",
                table: "job_positions");

            migrationBuilder.DropColumn(
                name: "TargetFillDateUtc",
                table: "job_positions");

            migrationBuilder.DropColumn(
                name: "CurrentSelectionStageId",
                table: "job_applications");

            migrationBuilder.DropColumn(
                name: "SelectionStageId",
                table: "job_application_histories");

            migrationBuilder.DropColumn(
                name: "ResponsibleTeamMemberId",
                table: "commercial_opportunities");

            migrationBuilder.AlterColumn<long>(
                name: "ServiceId",
                table: "job_positions",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);
        }
    }
}
