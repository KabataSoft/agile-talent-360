using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AgileTalent360.WebApi.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<long>, long>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<BpmBenchmarkReference> BpmBenchmarkReferences => Set<BpmBenchmarkReference>();
    public DbSet<ServiceCatalogItem> ServiceCatalogItems => Set<ServiceCatalogItem>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<ClientContact> ClientContacts => Set<ClientContact>();
    public DbSet<CommercialOpportunity> CommercialOpportunities => Set<CommercialOpportunity>();
    public DbSet<OpportunityStageHistory> OpportunityStageHistories => Set<OpportunityStageHistory>();
    public DbSet<CommercialActivity> CommercialActivities => Set<CommercialActivity>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<JobPosition> JobPositions => Set<JobPosition>();
    public DbSet<Candidate> Candidates => Set<Candidate>();
    public DbSet<JobApplication> JobApplications => Set<JobApplication>();
    public DbSet<JobApplicationHistory> JobApplicationHistories => Set<JobApplicationHistory>();
    public DbSet<Interview> Interviews => Set<Interview>();
    public DbSet<ClientDecision> ClientDecisions => Set<ClientDecision>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<SelectionStage> SelectionStages => Set<SelectionStage>();
    public DbSet<ServiceRevenueEntry> ServiceRevenueEntries => Set<ServiceRevenueEntry>();
    public DbSet<ServiceCostEntry> ServiceCostEntries => Set<ServiceCostEntry>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder
            .Properties<DateTime>()
            .HaveConversion<UtcDateTimeConverter>();

        configurationBuilder
            .Properties<DateTime?>()
            .HaveConversion<NullableUtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Auditoría inmutable (audit_logs)
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EntityName).HasDefaultValue("System");
            entity.Property(e => e.ActorType).HasDefaultValue(ActorTypes.UnauthenticatedLocalOperator);
            entity.Property(e => e.Result).HasDefaultValue("Success");
            entity.Property(e => e.Timestamp).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasIndex(e => e.Module);
            entity.HasIndex(e => new { e.EntityName, e.EntityId });
            entity.HasIndex(e => e.Timestamp);
        });

        // 2. Referencias Académicas BPM separadas (bpm_benchmark_references)
        modelBuilder.Entity<BpmBenchmarkReference>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.BenchmarkCode).IsUnique();
            entity.Property(e => e.AsIsMinutes).HasPrecision(10, 2);
            entity.Property(e => e.ToBeEstimatedMinutes).HasPrecision(10, 2);
            entity.Property(e => e.ExpectedReductionPercentage).HasPrecision(5, 2);
            entity.Property(e => e.IsAcademicReferenceOnly).HasDefaultValue(true);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_bpm_benchmark_references_academic_only",
                    "\"IsAcademicReferenceOnly\" = TRUE");
                t.HasCheckConstraint(
                    "CK_bpm_benchmark_references_positive_minutes",
                    "\"AsIsMinutes\" > 0 AND \"ToBeEstimatedMinutes\" > 0");
            });
        });

        // 3. Catálogo de Servicios (service_catalog_items)
        modelBuilder.Entity<ServiceCatalogItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Code).IsUnique();
            entity.HasIndex(e => e.Name).IsUnique();
        });

        // 4. Clientes Corporativos (clients)
        modelBuilder.Entity<Client>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ClientCode).IsUnique();
            entity.HasIndex(e => e.TaxId).IsUnique();
            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.IsActive);
            entity.Property(e => e.Country).HasDefaultValue("Costa Rica");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        // 5. Contactos de Clientes (client_contacts)
        modelBuilder.Entity<ClientContact>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.ClientId, e.Email }).IsUnique();

            entity.HasOne(e => e.Client)
                .WithMany(c => c.Contacts)
                .HasForeignKey(e => e.ClientId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 6. Oportunidades Comerciales (commercial_opportunities)
        modelBuilder.Entity<CommercialOpportunity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.OpportunityCode).IsUnique();
            entity.HasIndex(e => new { e.Status, e.Stage });
            entity.Property(e => e.EstimatedAmount).HasPrecision(18, 2);
            entity.Property(e => e.Currency).HasDefaultValue(CurrencyCodes.CRC);
            entity.Property(e => e.Stage).HasDefaultValue(OpportunityStages.Contacto);
            entity.Property(e => e.Probability).HasDefaultValue(10);
            entity.Property(e => e.Status).HasDefaultValue(OpportunityStatuses.Abierta);

            entity.HasOne(e => e.Client)
                .WithMany(c => c.Opportunities)
                .HasForeignKey(e => e.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ServiceCatalogItem)
                .WithMany(s => s.Opportunities)
                .HasForeignKey(e => e.ServiceCatalogItemId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ResponsibleTeamMember)
                .WithMany(t => t.AssignedOpportunities)
                .HasForeignKey(e => e.ResponsibleTeamMemberId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_commercial_opportunities_currency",
                    "\"Currency\" IN ('CRC', 'USD')");
                t.HasCheckConstraint(
                    "CK_commercial_opportunities_amount",
                    "\"EstimatedAmount\" >= 0");
                t.HasCheckConstraint(
                    "CK_commercial_opportunities_stage",
                    "\"Stage\" IN ('Contacto', 'ReunionNecesidades', 'PropuestaEnviada', 'Negociacion', 'ContratoFirmado')");
                t.HasCheckConstraint(
                    "CK_commercial_opportunities_probability",
                    "\"Probability\" IN (10, 30, 60, 80, 100)");
                t.HasCheckConstraint(
                    "CK_commercial_opportunities_status",
                    "\"Status\" IN ('Abierta', 'Ganada', 'Perdida')");
                t.HasCheckConstraint(
                    "CK_commercial_opportunities_loss_reason",
                    "\"Status\" <> 'Perdida' OR (\"LossReason\" IS NOT NULL AND length(trim(\"LossReason\")) > 0)");
            });
        });

        // 7. Historial de Etapas Comerciales (opportunity_stage_histories)
        modelBuilder.Entity<OpportunityStageHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.OpportunityId, e.ChangedAtUtc });

            entity.HasOne(e => e.Opportunity)
                .WithMany(o => o.StageHistories)
                .HasForeignKey(e => e.OpportunityId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 8. Actividades de Seguimiento Comercial (commercial_activities)
        modelBuilder.Entity<CommercialActivity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.OpportunityId, e.ScheduledAtUtc });

            entity.HasOne(e => e.Opportunity)
                .WithMany(o => o.Activities)
                .HasForeignKey(e => e.OpportunityId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 9. Contratos Comerciales (contracts)
        modelBuilder.Entity<Contract>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ContractNumber).IsUnique();
            entity.HasIndex(e => e.OpportunityId).IsUnique();
            entity.Property(e => e.AgreedAmount).HasPrecision(18, 2);
            entity.Property(e => e.Currency).HasDefaultValue(CurrencyCodes.CRC);
            entity.Property(e => e.Status).HasDefaultValue(ContractStatuses.Borrador);
            entity.Property(e => e.IsAccepted).HasDefaultValue(false);

            entity.HasOne(e => e.Client)
                .WithMany(c => c.Contracts)
                .HasForeignKey(e => e.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Opportunity)
                .WithOne(o => o.Contract)
                .HasForeignKey<Contract>(e => e.OpportunityId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ServiceCatalogItem)
                .WithMany(s => s.Contracts)
                .HasForeignKey(e => e.ServiceCatalogItemId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_contracts_currency",
                    "\"Currency\" IN ('CRC', 'USD')");
                t.HasCheckConstraint(
                    "CK_contracts_amount",
                    "\"AgreedAmount\" >= 0");
                t.HasCheckConstraint(
                    "CK_contracts_status",
                    "\"Status\" IN ('Borrador', 'PendienteAceptacion', 'Aceptado', 'Cancelado')");
                t.HasCheckConstraint(
                    "CK_contracts_acceptance_consistency",
                    "(\"IsAccepted\" = FALSE AND \"Status\" <> 'Aceptado') OR (\"IsAccepted\" = TRUE AND \"Status\" = 'Aceptado' AND \"AcceptedAtUtc\" IS NOT NULL AND \"AcceptedByClientContact\" IS NOT NULL AND length(trim(\"AcceptedByClientContact\")) > 0)");
            });
        });

        // 10. Servicios Contratados (services)
        modelBuilder.Entity<Service>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ServiceCode).IsUnique();
            entity.HasIndex(e => e.OpportunityId).IsUnique();
            entity.HasIndex(e => e.ContractId).IsUnique();
            entity.Property(e => e.Status).HasDefaultValue(ServiceStatuses.PendienteActivacion);

            entity.HasOne(e => e.Client)
                .WithMany(c => c.Services)
                .HasForeignKey(e => e.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Opportunity)
                .WithOne(o => o.Service)
                .HasForeignKey<Service>(e => e.OpportunityId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Contract)
                .WithOne(c => c.Service)
                .HasForeignKey<Service>(e => e.ContractId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ServiceCatalogItem)
                .WithMany(s => s.Services)
                .HasForeignKey(e => e.ServiceCatalogItemId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_services_status",
                    "\"Status\" IN ('PendienteActivacion', 'Activo', 'EnEjecucion', 'Finalizado', 'Suspendido')");
            });
        });

        // 11. Vacantes de Talento (job_positions)
        modelBuilder.Entity<JobPosition>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.JobCode).IsUnique();
            entity.HasIndex(e => new { e.Status, e.ClientId });
            entity.HasIndex(e => e.Priority);
            entity.HasIndex(e => e.OpenedAtUtc);
            entity.HasIndex(e => e.TargetFillDateUtc);
            entity.Property(e => e.SalaryMin).HasPrecision(18, 2);
            entity.Property(e => e.SalaryMax).HasPrecision(18, 2);
            entity.Property(e => e.Currency).HasDefaultValue(CurrencyCodes.CRC);
            entity.Property(e => e.PlazasCount).HasDefaultValue(1);
            entity.Property(e => e.Priority).HasDefaultValue(JobPositionPriorities.Media);
            entity.Property(e => e.Status).HasDefaultValue(JobPositionStatuses.Activa);
            entity.Property(e => e.OpenedAtUtc).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Service)
                .WithMany(s => s.JobPositions)
                .HasForeignKey(e => e.ServiceId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Client)
                .WithMany(c => c.JobPositions)
                .HasForeignKey(e => e.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ResponsibleTeamMember)
                .WithMany(t => t.AssignedJobPositions)
                .HasForeignKey(e => e.ResponsibleTeamMemberId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_job_positions_currency",
                    "\"Currency\" IN ('CRC', 'USD')");
                t.HasCheckConstraint(
                    "CK_job_positions_plazas",
                    "\"PlazasCount\" >= 1");
                t.HasCheckConstraint(
                    "CK_job_positions_salary_range",
                    "(\"SalaryMin\" IS NULL OR \"SalaryMin\" >= 0) AND (\"SalaryMax\" IS NULL OR \"SalaryMax\" >= 0) AND (\"SalaryMin\" IS NULL OR \"SalaryMax\" IS NULL OR \"SalaryMax\" >= \"SalaryMin\")");
                t.HasCheckConstraint(
                    "CK_job_positions_priority",
                    "\"Priority\" IN ('Baja', 'Media', 'Alta', 'Critica')");
                t.HasCheckConstraint(
                    "CK_job_positions_status",
                    "\"Status\" IN ('Borrador', 'Activa', 'EnEvaluacion', 'Cerrada', 'Cancelada')");
                t.HasCheckConstraint(
                    "CK_job_positions_target_dates",
                    "\"TargetFillDateUtc\" IS NULL OR \"TargetFillDateUtc\" >= \"OpenedAtUtc\"");
            });
        });

        // 12. Candidatos (candidates)
        modelBuilder.Entity<Candidate>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.CandidateCode).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.ExpectedSalary).HasPrecision(18, 2);
            entity.Property(e => e.ExpectedSalaryCurrency).HasDefaultValue(CurrencyCodes.CRC);
            entity.Property(e => e.IsAvailable).HasDefaultValue(true);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_candidates_currency",
                    "\"ExpectedSalaryCurrency\" IN ('CRC', 'USD')");
                t.HasCheckConstraint(
                    "CK_candidates_expected_salary",
                    "\"ExpectedSalary\" IS NULL OR \"ExpectedSalary\" >= 0");
            });
        });

        // 13. Postulaciones Independientes por Vacante (job_applications)
        modelBuilder.Entity<JobApplication>(entity =>
        {
            entity.HasKey(e => e.Id);
            // Impide duplicar la postulación del mismo candidato a la misma vacante, permitiendo múltiples vacantes distintas
            entity.HasIndex(e => new { e.JobPositionId, e.CandidateId }).IsUnique();
            entity.HasIndex(e => e.Status);
            entity.Property(e => e.Status).HasDefaultValue(JobApplicationStatuses.Postulado);

            entity.HasOne(e => e.JobPosition)
                .WithMany(j => j.Applications)
                .HasForeignKey(e => e.JobPositionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Candidate)
                .WithMany(c => c.Applications)
                .HasForeignKey(e => e.CandidateId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.CurrentSelectionStage)
                .WithMany(s => s.CurrentApplications)
                .HasForeignKey(e => e.CurrentSelectionStageId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_job_applications_status",
                    "\"Status\" IN ('Postulado', 'FiltroCurricular', 'EnEntrevistas', 'Referencias', 'TernaFinal', 'OfertaPresentada', 'Contratado', 'Descartado')");
            });
        });

        // 14. Historial Propio de cada Postulación (job_application_histories)
        modelBuilder.Entity<JobApplicationHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.JobApplicationId, e.ChangedAtUtc });

            entity.HasOne(e => e.JobApplication)
                .WithMany(a => a.Histories)
                .HasForeignKey(e => e.JobApplicationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.SelectionStage)
                .WithMany(s => s.ApplicationHistories)
                .HasForeignKey(e => e.SelectionStageId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // 15. Entrevistas Caso por Caso (interviews)
        modelBuilder.Entity<Interview>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.JobApplicationId, e.ScheduledAtUtc });
            entity.HasIndex(e => e.Status);
            entity.Property(e => e.RoundNumber).HasDefaultValue(1);
            entity.Property(e => e.Status).HasDefaultValue(InterviewStatuses.Programada);

            entity.HasOne(e => e.JobApplication)
                .WithMany(a => a.Interviews)
                .HasForeignKey(e => e.JobApplicationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_interviews_round",
                    "\"RoundNumber\" >= 1");
                t.HasCheckConstraint(
                    "CK_interviews_status",
                    "\"Status\" IN ('Programada', 'Completada', 'Reprogramada', 'Cancelada')");
            });
        });

        // 16. Decisión del Cliente con Fecha Límite (client_decisions)
        modelBuilder.Entity<ClientDecision>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.JobApplicationId).IsUnique();
            entity.HasIndex(e => new { e.DecisionStatus, e.DecisionDeadlineUtc });
            entity.Property(e => e.DecisionStatus).HasDefaultValue(ClientDecisionStatuses.Pendiente);

            entity.HasOne(e => e.JobApplication)
                .WithOne(a => a.ClientDecision)
                .HasForeignKey<ClientDecision>(e => e.JobApplicationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_client_decisions_status",
                    "\"DecisionStatus\" IN ('Pendiente', 'Aceptado', 'Rechazado', 'EnEspera')");
            });
        });

        // 17. Responsables Internos / Usuarios del Equipo (team_members)
        modelBuilder.Entity<TeamMember>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.MemberCode).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.IsActive);
            entity.Property(e => e.Department).HasDefaultValue("Reclutamiento y Selección");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        // 18. Catálogo Normalizado de Etapas de Selección (selection_stages)
        modelBuilder.Entity<SelectionStage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.StageCode).IsUnique();
            entity.HasIndex(e => e.StageName).IsUnique();
            entity.HasIndex(e => e.SequenceOrder).IsUnique();
            entity.Property(e => e.IsActiveFunnelStage).HasDefaultValue(true);
            entity.Property(e => e.IsTerminalClosedStage).HasDefaultValue(false);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_selection_stages_progress",
                    "\"ProgressPercentage\" >= 0 AND \"ProgressPercentage\" <= 100");
            });
        });

        // 19. Movimientos de Ingresos Operativos ERP (service_revenue_entries)
        modelBuilder.Entity<ServiceRevenueEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.RevenueCode).IsUnique();
            entity.HasIndex(e => new { e.ServiceId, e.EffectiveDateUtc });
            entity.HasIndex(e => new { e.ContractId, e.Currency });
            entity.HasIndex(e => new { e.ClientId, e.EconomicStatus });

            entity.Property(e => e.Amount).HasPrecision(18, 2);
            entity.Property(e => e.CollectedAmount).HasPrecision(18, 2).HasDefaultValue(0m);
            entity.Property(e => e.ExchangeRate).HasPrecision(18, 6);
            entity.Property(e => e.Currency).HasDefaultValue(CurrencyCodes.CRC);
            entity.Property(e => e.EntryType).HasDefaultValue(ErpEntryTypes.Registro);
            entity.Property(e => e.EconomicStatus).HasDefaultValue(RevenueEconomicStatuses.Registrado);

            entity.HasOne(e => e.Client)
                .WithMany(c => c.RevenueEntries)
                .HasForeignKey(e => e.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Contract)
                .WithMany(c => c.RevenueEntries)
                .HasForeignKey(e => e.ContractId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Service)
                .WithMany(s => s.RevenueEntries)
                .HasForeignKey(e => e.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.JobPosition)
                .WithMany(j => j.RevenueEntries)
                .HasForeignKey(e => e.JobPositionId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ResponsibleTeamMember)
                .WithMany(t => t.RecordedRevenueEntries)
                .HasForeignKey(e => e.ResponsibleTeamMemberId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.AdjustmentOfRevenueEntry)
                .WithMany(r => r.Adjustments)
                .HasForeignKey(e => e.AdjustmentOfRevenueEntryId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_service_revenue_entries_currency",
                    "\"Currency\" IN ('CRC', 'USD')");
                t.HasCheckConstraint(
                    "CK_service_revenue_entries_entry_type",
                    "\"EntryType\" IN ('Registro', 'AjusteRectificativo')");
                t.HasCheckConstraint(
                    "CK_service_revenue_entries_status",
                    "\"EconomicStatus\" IN ('Registrado', 'Facturado', 'ParcialmenteCobrado', 'Cobrado', 'Anulado')");
                t.HasCheckConstraint(
                    "CK_service_revenue_entries_amount_and_adjustment",
                    "(\"EntryType\" = 'Registro' AND \"Amount\" > 0 AND \"AdjustmentOfRevenueEntryId\" IS NULL) OR (\"EntryType\" = 'AjusteRectificativo' AND \"Amount\" <> 0 AND \"AdjustmentOfRevenueEntryId\" IS NOT NULL AND \"AdjustmentReason\" IS NOT NULL AND length(trim(\"AdjustmentReason\")) >= 10)");
                t.HasCheckConstraint(
                    "CK_service_revenue_entries_collection_consistency",
                    "(\"EntryType\" = 'AjusteRectificativo' AND \"CollectedAmount\" = 0) OR (\"EntryType\" = 'Registro' AND \"CollectedAmount\" >= 0 AND \"CollectedAmount\" <= \"Amount\" AND ((\"EconomicStatus\" IN ('Registrado', 'Facturado', 'Anulado') AND \"CollectedAmount\" = 0) OR (\"EconomicStatus\" = 'ParcialmenteCobrado' AND \"CollectedAmount\" > 0 AND \"CollectedAmount\" < \"Amount\" AND \"CollectedAtUtc\" IS NOT NULL) OR (\"EconomicStatus\" = 'Cobrado' AND \"CollectedAmount\" = \"Amount\" AND \"CollectedAtUtc\" IS NOT NULL)))");
                t.HasCheckConstraint(
                    "CK_service_revenue_entries_exchange_rate",
                    "(\"ExchangeRate\" IS NULL AND \"ExchangeRateDateUtc\" IS NULL AND \"ExchangeRateSource\" IS NULL) OR (\"ExchangeRate\" IS NOT NULL AND \"ExchangeRate\" > 0 AND \"ExchangeRateDateUtc\" IS NOT NULL AND \"ExchangeRateSource\" IS NOT NULL AND length(trim(\"ExchangeRateSource\")) > 0)");
            });
        });

        // 20. Movimientos de Costos Estimados y Reales ERP (service_cost_entries)
        modelBuilder.Entity<ServiceCostEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.CostCode).IsUnique();
            entity.HasIndex(e => new { e.ServiceId, e.EffectiveDateUtc });
            entity.HasIndex(e => new { e.ServiceId, e.CostNature, e.CostCategory });
            entity.HasIndex(e => new { e.ContractId, e.Currency });

            entity.Property(e => e.Amount).HasPrecision(18, 2);
            entity.Property(e => e.HoursWorked).HasPrecision(10, 2);
            entity.Property(e => e.HourlyRate).HasPrecision(18, 2);
            entity.Property(e => e.ExchangeRate).HasPrecision(18, 6);
            entity.Property(e => e.Currency).HasDefaultValue(CurrencyCodes.CRC);
            entity.Property(e => e.CostNature).HasDefaultValue(CostNatures.Real);
            entity.Property(e => e.EntryType).HasDefaultValue(ErpEntryTypes.Registro);
            entity.Property(e => e.CostCategory).HasDefaultValue(CostCategories.GastosOperativosServicio);

            entity.HasOne(e => e.Client)
                .WithMany(c => c.CostEntries)
                .HasForeignKey(e => e.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Contract)
                .WithMany(c => c.CostEntries)
                .HasForeignKey(e => e.ContractId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Service)
                .WithMany(s => s.CostEntries)
                .HasForeignKey(e => e.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.JobPosition)
                .WithMany(j => j.CostEntries)
                .HasForeignKey(e => e.JobPositionId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ResponsibleTeamMember)
                .WithMany(t => t.RecordedCostEntries)
                .HasForeignKey(e => e.ResponsibleTeamMemberId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.AdjustmentOfCostEntry)
                .WithMany(c => c.Adjustments)
                .HasForeignKey(e => e.AdjustmentOfCostEntryId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_service_cost_entries_currency",
                    "\"Currency\" IN ('CRC', 'USD')");
                t.HasCheckConstraint(
                    "CK_service_cost_entries_nature",
                    "\"CostNature\" IN ('Estimado', 'Real')");
                t.HasCheckConstraint(
                    "CK_service_cost_entries_entry_type",
                    "\"EntryType\" IN ('Registro', 'AjusteRectificativo')");
                t.HasCheckConstraint(
                    "CK_service_cost_entries_category",
                    "\"CostCategory\" IN ('HorasReclutamiento', 'EvaluacionesEntrevistas', 'ServiciosTerceros', 'PublicacionesCaptacion', 'HerramientasTecnologicas', 'GastosOperativosServicio')");
                t.HasCheckConstraint(
                    "CK_service_cost_entries_amount_and_adjustment",
                    "(\"EntryType\" = 'Registro' AND \"Amount\" > 0 AND \"AdjustmentOfCostEntryId\" IS NULL) OR (\"EntryType\" = 'AjusteRectificativo' AND \"Amount\" <> 0 AND \"AdjustmentOfCostEntryId\" IS NOT NULL AND \"AdjustmentReason\" IS NOT NULL AND length(trim(\"AdjustmentReason\")) >= 10)");
                t.HasCheckConstraint(
                    "CK_service_cost_entries_hours_rate",
                    "(\"HoursWorked\" IS NULL AND \"HourlyRate\" IS NULL) OR (\"HoursWorked\" IS NOT NULL AND \"HoursWorked\" > 0 AND \"HourlyRate\" IS NOT NULL AND \"HourlyRate\" > 0)");
                t.HasCheckConstraint(
                    "CK_service_cost_entries_exchange_rate",
                    "(\"ExchangeRate\" IS NULL AND \"ExchangeRateDateUtc\" IS NULL AND \"ExchangeRateSource\" IS NULL) OR (\"ExchangeRate\" IS NOT NULL AND \"ExchangeRate\" > 0 AND \"ExchangeRateDateUtc\" IS NOT NULL AND \"ExchangeRateSource\" IS NOT NULL AND length(trim(\"ExchangeRateSource\")) > 0)");
            });
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnforceAuditImmutabilityAndUtc();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnforceAuditImmutabilityAndUtc();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void EnforceAuditImmutabilityAndUtc()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is AuditLog && (entry.State == EntityState.Deleted || entry.State == EntityState.Modified))
            {
                throw new InvalidOperationException(
                    "Los registros de auditoría (audit_logs) son inmutables y no pueden ser modificados ni eliminados.");
            }

            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                foreach (var prop in entry.Properties)
                {
                    if (prop.CurrentValue is DateTime dt)
                    {
                        prop.CurrentValue = CostaRicaTimeHelper.EnsureUtc(dt);
                    }
                }
            }
        }
    }

    private sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter()
            : base(
                v => CostaRicaTimeHelper.EnsureUtc(v),
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
        {
        }
    }

    private sealed class NullableUtcDateTimeConverter : ValueConverter<DateTime?, DateTime?>
    {
        public NullableUtcDateTimeConverter()
            : base(
                v => CostaRicaTimeHelper.EnsureUtc(v),
                v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : null)
        {
        }
    }
}
