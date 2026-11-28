using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Domain;
using AgileTalent360.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Services;

public sealed record DemoSeedResult(
    bool WasAlreadySeeded,
    int EntitiesCreated,
    string Summary);

public interface IDemoDataSeeder
{
    Task EnsureReferenceCatalogsAsync(CancellationToken cancellationToken = default);
    Task<DemoSeedResult> SeedControlledDemoScenarioAsync(CancellationToken cancellationToken = default);
}

public sealed class DemoDataSeeder : IDemoDataSeeder
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;

    public DemoDataSeeder(ApplicationDbContext dbContext, IAuditService auditService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
    }

    public async Task EnsureReferenceCatalogsAsync(CancellationToken cancellationToken = default)
    {
        var createdAny = false;

        // 1. Referencia académica separada del Taller 2 BPM (4.985 min As-Is vs 3.315 min To-Be = -33,5 %)
        var hasBenchmark = await _dbContext.BpmBenchmarkReferences
            .AnyAsync(b => b.BenchmarkCode == AcademicBpmBenchmarks.ReclutamientoBenchmarkCode, cancellationToken);

        if (!hasBenchmark)
        {
            _dbContext.BpmBenchmarkReferences.Add(new BpmBenchmarkReference
            {
                BenchmarkCode = AcademicBpmBenchmarks.ReclutamientoBenchmarkCode,
                ProcessName = "Proceso de Reclutamiento y Selección (Referencia Académica Taller 2)",
                AsIsMinutes = AcademicBpmBenchmarks.AsIsMinutes,
                ToBeEstimatedMinutes = AcademicBpmBenchmarks.ToBeEstimatedMinutes,
                ExpectedReductionPercentage = AcademicBpmBenchmarks.ExpectedReductionPercentage,
                MethodologyNotes = "Referencia académica separada: As-Is 4.985 min vs. To-Be estimado 3.315 min (-33,5 %), derivada de entrevistas caso por caso y fecha límite para decisión del cliente. No se mezcla con métricas operativas.",
                IsAcademicReferenceOnly = true,
                RecordedAtUtc = DateTime.UtcNow
            });
            createdAny = true;
        }

        // 2. Catálogo base de servicios (Reclutamiento y Selección operativo; demás conservados para ampliación futura)
        var catalogDefinitions = new[]
        {
            new ServiceCatalogItem
            {
                Code = "REC-SEL",
                Name = "Reclutamiento y Selección",
                Description = "Búsqueda, evaluación y presentación de candidatos calificados por puesto.",
                IsOperationalInCurrentPhase = true,
                IsActive = true
            },
            new ServiceCatalogItem
            {
                Code = "HEADHUNT-EJEC",
                Name = "Headhunting Ejecutivo",
                Description = "Búsqueda directa de perfiles gerenciales y directivos (reservado para fases posteriores).",
                IsOperationalInCurrentPhase = false,
                IsActive = true
            },
            new ServiceCatalogItem
            {
                Code = "EVAL-PSICO",
                Name = "Evaluación Psicotécnica y Competencias",
                Description = "Aplicación de pruebas técnicas y psicométricas (reservado para fases posteriores).",
                IsOperationalInCurrentPhase = false,
                IsActive = true
            },
            new ServiceCatalogItem
            {
                Code = "CONS-BPM",
                Name = "Consultoría en Procesos de Talento (BPM)",
                Description = "Optimización de flujos de gestión humana (reservado para fases posteriores).",
                IsOperationalInCurrentPhase = false,
                IsActive = true
            }
        };

        var existingCodes = await _dbContext.ServiceCatalogItems
            .Select(s => s.Code)
            .ToListAsync(cancellationToken);

        foreach (var item in catalogDefinitions)
        {
            if (!existingCodes.Contains(item.Code, StringComparer.Ordinal))
            {
                _dbContext.ServiceCatalogItems.Add(item);
                createdAny = true;
            }
        }

        if (createdAny)
        {
            _auditService.StageEvent(
                module: "Configuración Base",
                entityName: "CatalogsAndBenchmarks",
                entityId: AcademicBpmBenchmarks.ReclutamientoBenchmarkCode,
                action: "Inicialización de Catálogo de Servicios y Referencias Académicas BPM",
                details: "Catálogo de servicios y referencia académica BPM (As-Is 4.985 min / To-Be 3.315 min / -33,5 %) verificados.",
                isSyntheticData: false,
                explicitActor: ActorDescriptor.SystemStartup());

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<DemoSeedResult> SeedControlledDemoScenarioAsync(CancellationToken cancellationToken = default)
    {
        await EnsureReferenceCatalogsAsync(cancellationToken);

        // Comprobación idempotente por código determinístico del escenario demostrativo
        var alreadySeeded = await _dbContext.Clients
            .AnyAsync(c => c.ClientCode == "CLI-DEMO-001", cancellationToken);

        if (alreadySeeded)
        {
            return new DemoSeedResult(
                WasAlreadySeeded: true,
                EntitiesCreated: 0,
                Summary: "El escenario sintético controlado ya se encuentra cargado. No se duplicaron registros.");
        }

        var seederActor = ActorDescriptor.ControlledDemoSeeder();
        var recSelCatalog = await _dbContext.ServiceCatalogItems
            .FirstAsync(s => s.Code == "REC-SEL", cancellationToken);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var baseTimeUtc = DateTime.UtcNow;
            var entitiesCreated = 0;

            // 1. Clientes demostrativos (marcados explícitamente como datos sintéticos)
            var hotelClient = new Client
            {
                ClientCode = "CLI-DEMO-001",
                Name = "Hotel Costa Sur",
                LegalName = "Inversiones Hoteleras Costa Sur S.A. (Ficticia - Demo)",
                TaxId = "3-101-990011-DEMO",
                Industry = "Hotelería y Turismo",
                Phone = "+506 2650-0100",
                Email = "talento.demo@hotelcostasur.example",
                Address = "Boulevard Costero, Bahía Culebra",
                City = "Guanacaste",
                Country = "Costa Rica",
                IsActive = true,
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-20)
            };

            var hotelContact = new ClientContact
            {
                Client = hotelClient,
                FullName = "Laura Esquivel Mora (Contacto Sintético)",
                JobTitle = "Gerente de Capital Humano",
                Email = "lesquivel.demo@hotelcostasur.example",
                Phone = "+506 8800-0101",
                IsPrimary = true,
                IsActive = true,
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-20)
            };

            var novaClient = new Client
            {
                ClientCode = "CLI-DEMO-002",
                Name = "Grupo Nova",
                LegalName = "Corporación Financiera Grupo Nova S.A. (Ficticia - Demo)",
                TaxId = "3-101-990022-DEMO",
                Industry = "Servicios Financieros",
                Phone = "+506 2201-0200",
                Email = "rrhh.demo@gruponova.example",
                Address = "Centro Corporativo Avenida Escazú",
                City = "San José",
                Country = "Costa Rica",
                IsActive = true,
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-12)
            };

            var novaContact = new ClientContact
            {
                Client = novaClient,
                FullName = "Roberto Chacón Brenes (Contacto Sintético)",
                JobTitle = "Director Financiero",
                Email = "rchacon.demo@gruponova.example",
                Phone = "+506 8800-0202",
                IsPrimary = true,
                IsActive = true,
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-12)
            };

            _dbContext.Clients.AddRange(hotelClient, novaClient);
            _dbContext.ClientContacts.AddRange(hotelContact, novaContact);
            await _dbContext.SaveChangesAsync(cancellationToken);
            entitiesCreated += 4;

            // 2. Oportunidad Comercial 1 (CRC predeterminado) que cumple todas las etapas hasta Contrato Firmado previa aceptación
            var hotelOpportunity = new CommercialOpportunity
            {
                OpportunityCode = "OPP-DEMO-2026-001",
                ClientId = hotelClient.Id,
                ServiceCatalogItemId = recSelCatalog.Id,
                Title = "Reclutamiento Recepcionista y Coordinación Huéspedes (Temporada Alta)",
                Stage = OpportunityStages.Contacto,
                Probability = 10,
                EstimatedAmount = 1650000.00m,
                Currency = CurrencyCodes.CRC,
                ExpectedCloseDateUtc = baseTimeUtc.AddDays(-10),
                ResponsibleName = "Consultoría Comercial Demo",
                Status = OpportunityStatuses.Abierta,
                Notes = "Escenario sintético demostrativo del sector hotelero.",
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-18)
            };

            // Oportunidad Comercial 2 abierta en USD (para demostrar soporte multi-moneda sin mezclar sumas)
            var novaOpportunity = new CommercialOpportunity
            {
                OpportunityCode = "OPP-DEMO-2026-002",
                ClientId = novaClient.Id,
                ServiceCatalogItemId = recSelCatalog.Id,
                Title = "Búsqueda Analista Financiero Bilingüe",
                Stage = OpportunityStages.Contacto,
                Probability = 10,
                EstimatedAmount = 3200.00m,
                Currency = CurrencyCodes.USD,
                ExpectedCloseDateUtc = baseTimeUtc.AddDays(15),
                ResponsibleName = "Consultoría Comercial Demo",
                Status = OpportunityStatuses.Abierta,
                Notes = "Oportunidad abierta en USD para validación de pronóstico separado por moneda.",
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-8)
            };

            _dbContext.CommercialOpportunities.AddRange(hotelOpportunity, novaOpportunity);
            await _dbContext.SaveChangesAsync(cancellationToken);
            entitiesCreated += 2;

            // Transiciones de etapas con historial
            DomainWorkflowRules.TransitionOpportunityStage(
                hotelOpportunity, OpportunityStages.ReunionNecesidades, seederActor.ActorIdentifier, notes: "Levantamiento de perfil hotelero.", isSynthetic: true);
            DomainWorkflowRules.TransitionOpportunityStage(
                hotelOpportunity, OpportunityStages.PropuestaEnviada, seederActor.ActorIdentifier, notes: "Envío de propuesta económica en CRC.", isSynthetic: true);
            DomainWorkflowRules.TransitionOpportunityStage(
                hotelOpportunity, OpportunityStages.Negociacion, seederActor.ActorIdentifier, notes: "Revisión de cláusulas de garantía.", isSynthetic: true);

            DomainWorkflowRules.TransitionOpportunityStage(
                novaOpportunity, OpportunityStages.ReunionNecesidades, seederActor.ActorIdentifier, notes: "Definición de competencias financieras.", isSynthetic: true);
            DomainWorkflowRules.TransitionOpportunityStage(
                novaOpportunity, OpportunityStages.PropuestaEnviada, seederActor.ActorIdentifier, notes: "Propuesta enviada en USD (60%).", isSynthetic: true);

            _dbContext.CommercialActivities.Add(new CommercialActivity
            {
                OpportunityId = novaOpportunity.Id,
                ActivityType = "Seguimiento de Propuesta",
                Summary = "Llamada de revisión de propuesta con Dirección Financiera (Demo).",
                ScheduledAtUtc = baseTimeUtc.AddDays(2),
                ResponsibleName = "Consultoría Comercial Demo",
                IsCompleted = false,
                IsSyntheticData = true
            });
            entitiesCreated += 6;

            // 3. Registro del Contrato en Borrador -> Aceptación explícita -> Transición a Contrato Firmado -> Activación del Servicio
            var hotelContract = new Contract
            {
                ContractNumber = "CTR-DEMO-2026-001",
                ClientId = hotelClient.Id,
                OpportunityId = hotelOpportunity.Id,
                ServiceCatalogItemId = recSelCatalog.Id,
                Title = "Contrato de Reclutamiento y Selección - Hotel Costa Sur",
                FeeType = "TarifaFija",
                AgreedAmount = 1650000.00m,
                Currency = CurrencyCodes.CRC,
                StartDateUtc = baseTimeUtc.AddDays(-10),
                EndDateUtc = baseTimeUtc.AddDays(50),
                Status = ContractStatuses.Borrador,
                IsAccepted = false,
                TermsSummary = "Garantía de reposición de 60 días. Importe pactado en colones costarricenses (CRC).",
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-11)
            };

            // Formalización explícita de la aceptación antes de pasar a Contrato Firmado
            hotelContract.RegisterClientAcceptance(
                acceptedByClientContact: "Laura Esquivel Mora - Gerente de Capital Humano",
                acceptedAtUtc: baseTimeUtc.AddDays(-10));

            _dbContext.Contracts.Add(hotelContract);
            await _dbContext.SaveChangesAsync(cancellationToken);
            entitiesCreated += 1;

            DomainWorkflowRules.TransitionOpportunityStage(
                hotelOpportunity,
                OpportunityStages.ContratoFirmado,
                seederActor.ActorIdentifier,
                associatedContract: hotelContract,
                notes: "Contrato CTR-DEMO-2026-001 aceptado y registrado.",
                isSynthetic: true);

            var hotelService = DomainWorkflowRules.CreateActivatedServiceFromAcceptedContract(
                hotelContract,
                serviceCode: "SRV-DEMO-2026-001",
                description: "Servicio activo de Reclutamiento y Selección para Hotel Costa Sur.",
                isSynthetic: true);

            _dbContext.Services.Add(hotelService);
            await _dbContext.SaveChangesAsync(cancellationToken);
            entitiesCreated += 2;

            // 4. Vacantes asociadas al servicio activo (una en CRC y otra en USD)
            var recepcionistaVacancy = new JobPosition
            {
                JobCode = "VAC-DEMO-2026-001",
                ServiceId = hotelService.Id,
                ClientId = hotelClient.Id,
                Title = "Recepcionista Bilingüe",
                Description = "Atención de recepción, check-in/check-out y servicio al huésped internacional.",
                Requirements = "Inglés B2+, experiencia mínima de 2 años en hotelería, manejo de sistemas PMS.",
                Location = "Guanacaste, Costa Rica",
                PlazasCount = 2,
                SalaryMin = 650000.00m,
                SalaryMax = 780000.00m,
                Currency = CurrencyCodes.CRC,
                ResponsibleName = "Equipo Reclutamiento Demo",
                Status = JobPositionStatuses.Activa,
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-9)
            };

            var vipCoordinatorVacancy = new JobPosition
            {
                JobCode = "VAC-DEMO-2026-002",
                ServiceId = hotelService.Id,
                ClientId = hotelClient.Id,
                Title = "Coordinador de Experiencia de Huéspedes",
                Description = "Coordinación de estancias ejecutivas y atención personalizada.",
                Requirements = "Inglés C1, liderazgo de equipos de hospitalidad, disponibilidad de horarios.",
                Location = "Guanacaste, Costa Rica",
                PlazasCount = 1,
                SalaryMin = 1500.00m,
                SalaryMax = 1850.00m,
                Currency = CurrencyCodes.USD,
                ResponsibleName = "Equipo Reclutamiento Demo",
                Status = JobPositionStatuses.Activa,
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-7)
            };

            _dbContext.JobPositions.AddRange(recepcionistaVacancy, vipCoordinatorVacancy);
            await _dbContext.SaveChangesAsync(cancellationToken);
            entitiesCreated += 2;

            // 5. Candidatos sintéticos (sin datos reales ni sensibles)
            var candidateSofia = new Candidate
            {
                CandidateCode = "CAN-DEMO-001",
                FullName = "Sofía Solano Méndez (Perfil Sintético)",
                Email = "sofia.solano.demo@candidatos-sinteticos.example",
                Phone = "+506 7000-0001",
                Location = "Liberia, Guanacaste",
                Headline = "Especialista en Hospitalidad y Recepción Bilingüe",
                Skills = "Atención al Huésped, Inglés C1, Opera PMS, Resolución de Conflictos",
                ExperienceSummary = "4 años en recepción hotelera y coordinación de atención a huéspedes (datos ficticios).",
                ExpectedSalary = 720000.00m,
                ExpectedSalaryCurrency = CurrencyCodes.CRC,
                IsAvailable = true,
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-8)
            };

            var candidateMarco = new Candidate
            {
                CandidateCode = "CAN-DEMO-002",
                FullName = "Marco Brenes Castro (Perfil Sintético)",
                Email = "marco.brenes.demo@candidatos-sinteticos.example",
                Phone = "+506 7000-0002",
                Location = "Santa Cruz, Guanacaste",
                Headline = "Recepcionista Hotelero Bilingüe",
                Skills = "Front Desk, Inglés B2, Servicio al Cliente",
                ExperienceSummary = "2 años en recepción turística costera (datos ficticios).",
                ExpectedSalary = 680000.00m,
                ExpectedSalaryCurrency = CurrencyCodes.CRC,
                IsAvailable = true,
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-6)
            };

            _dbContext.Candidates.AddRange(candidateSofia, candidateMarco);
            await _dbContext.SaveChangesAsync(cancellationToken);
            entitiesCreated += 2;

            // 6. Postulaciones: Sofía participa en AMBAS vacantes con historiales independientes
            var appSofiaRecepcionista = new JobApplication
            {
                JobPositionId = recepcionistaVacancy.Id,
                CandidateId = candidateSofia.Id,
                Status = JobApplicationStatuses.Postulado,
                ApplicationDateUtc = baseTimeUtc.AddDays(-7),
                ExperienceNotes = "Cumple 100% los años de experiencia en hotelería.",
                SkillsEvaluation = "Inglés verificado C1 y dominio de PMS.",
                Observations = "Candidata finalista para Recepcionista Bilingüe.",
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-7)
            };

            var appSofiaVip = new JobApplication
            {
                JobPositionId = vipCoordinatorVacancy.Id,
                CandidateId = candidateSofia.Id,
                Status = JobApplicationStatuses.Postulado,
                ApplicationDateUtc = baseTimeUtc.AddDays(-5),
                ExperienceNotes = "Evaluada adicionalmente para rol de Coordinación de Huéspedes.",
                SkillsEvaluation = "Alto perfil de servicio ejecutivo.",
                Observations = "Postulación paralela independiente.",
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-5)
            };

            var appMarcoRecepcionista = new JobApplication
            {
                JobPositionId = recepcionistaVacancy.Id,
                CandidateId = candidateMarco.Id,
                Status = JobApplicationStatuses.Postulado,
                ApplicationDateUtc = baseTimeUtc.AddDays(-5),
                ExperienceNotes = "Experiencia sólida en atención frontal.",
                SkillsEvaluation = "Inglés B2 conversacional.",
                Observations = "En etapa de entrevistas.",
                IsSyntheticData = true,
                CreatedAtUtc = baseTimeUtc.AddDays(-5)
            };

            _dbContext.JobApplications.AddRange(appSofiaRecepcionista, appSofiaVip, appMarcoRecepcionista);
            await _dbContext.SaveChangesAsync(cancellationToken);
            entitiesCreated += 3;

            // Historiales propios e independientes de cada postulación
            DomainWorkflowRules.TransitionApplicationStatus(
                appSofiaRecepcionista, JobApplicationStatuses.FiltroCurricular, seederActor.ActorIdentifier, "Supera revisión curricular.", isSynthetic: true);
            DomainWorkflowRules.TransitionApplicationStatus(
                appSofiaRecepcionista, JobApplicationStatuses.EnEntrevistas, seederActor.ActorIdentifier, "Avanza a entrevistas caso por caso.", isSynthetic: true);
            DomainWorkflowRules.TransitionApplicationStatus(
                appSofiaRecepcionista, JobApplicationStatuses.TernaFinal, seederActor.ActorIdentifier, "Presentada en terna final a Hotel Costa Sur.", isSynthetic: true);

            DomainWorkflowRules.TransitionApplicationStatus(
                appSofiaVip, JobApplicationStatuses.FiltroCurricular, seederActor.ActorIdentifier, "En revisión curricular independiente para vacante VIP.", isSynthetic: true);

            DomainWorkflowRules.TransitionApplicationStatus(
                appMarcoRecepcionista, JobApplicationStatuses.EnEntrevistas, seederActor.ActorIdentifier, "Programada entrevista inicial.", isSynthetic: true);
            entitiesCreated += 5;

            // 7. Entrevistas caso por caso y Decisión del Cliente con Fecha Límite (Mejoras BPM Taller 2)
            _dbContext.Interviews.AddRange(
                new Interview
                {
                    JobApplicationId = appSofiaRecepcionista.Id,
                    RoundNumber = 1,
                    InterviewType = "Entrevista por Competencias y Bilingüismo",
                    ScheduledAtUtc = baseTimeUtc.AddDays(-4),
                    CompletedAtUtc = baseTimeUtc.AddDays(-4).AddHours(1),
                    InterviewerName = "Consultora Reclutamiento Demo",
                    ModalityOrLocation = "Videollamada",
                    Status = InterviewStatuses.Completada,
                    ResultOutcome = "Favorable",
                    FeedbackNotes = "Excelente fluidez en inglés y vocación de servicio.",
                    IsSyntheticData = true
                },
                new Interview
                {
                    JobApplicationId = appMarcoRecepcionista.Id,
                    RoundNumber = 1,
                    InterviewType = "Entrevista Inicial Caso por Caso",
                    ScheduledAtUtc = baseTimeUtc.AddDays(1),
                    InterviewerName = "Consultora Reclutamiento Demo",
                    ModalityOrLocation = "Videollamada",
                    Status = InterviewStatuses.Programada,
                    IsSyntheticData = true
                });

            _dbContext.ClientDecisions.Add(new ClientDecision
            {
                JobApplicationId = appSofiaRecepcionista.Id,
                DecisionDeadlineUtc = baseTimeUtc.AddDays(3),
                DecisionStatus = ClientDecisionStatuses.Pendiente,
                Observations = "Pendiente resolución de Gerencia de Capital Humano dentro de la fecha límite establecida.",
                IsSyntheticData = true
            });
            entitiesCreated += 3;

            // 8. Registro transaccional de auditoría
            _auditService.StageEvent(
                module: "Datos Sintéticos",
                entityName: "DemoScenario",
                entityId: "CLI-DEMO-001",
                action: "Carga Controlada de Escenario Sintético Fase 2 (Bloque 1)",
                details: $"Se crearon {entitiesCreated} registros sintéticos interrelacionados (Hotel Costa Sur, Grupo Nova, contratos, servicio, vacantes CRC/USD, candidatos y entrevistas).",
                result: "Success",
                isSyntheticData: true,
                explicitActor: seederActor);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new DemoSeedResult(
                WasAlreadySeeded: false,
                EntitiesCreated: entitiesCreated,
                Summary: $"Escenario sintético cargado exitosamente con {entitiesCreated} registros.");
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
