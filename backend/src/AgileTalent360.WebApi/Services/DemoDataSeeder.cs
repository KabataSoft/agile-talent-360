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

        // 2. Catálogo base de servicios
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
            },
            new ServiceCatalogItem
            {
                Code = "STAFFING",
                Name = "Staffing Especializado",
                Description = "Asignación temporal o por proyecto de talento calificado según modalidad contractual.",
                IsOperationalInCurrentPhase = false,
                IsActive = true
            },
            new ServiceCatalogItem
            {
                Code = "OUTSOURCING",
                Name = "Outsourcing de Personal",
                Description = "Administración integral de personal tercerizado bajo condiciones pactadas en contrato.",
                IsOperationalInCurrentPhase = false,
                IsActive = true
            },
            new ServiceCatalogItem
            {
                Code = "NOMINA",
                Name = "Servicios de Nómina",
                Description = "Procesamiento, cálculo y gestión administrativa de planillas corporativas.",
                IsOperationalInCurrentPhase = false,
                IsActive = true
            },
            new ServiceCatalogItem
            {
                Code = "CONS-RRHH",
                Name = "Consultoría de Recursos Humanos",
                Description = "Asesoría organizacional, compensaciones, clima laboral y desarrollo de talento.",
                IsOperationalInCurrentPhase = false,
                IsActive = true
            }
        };

        var existingCatalogCodes = await _dbContext.ServiceCatalogItems
            .Select(s => s.Code)
            .ToListAsync(cancellationToken);

        foreach (var item in catalogDefinitions)
        {
            if (!existingCatalogCodes.Contains(item.Code, StringComparer.Ordinal))
            {
                _dbContext.ServiceCatalogItems.Add(item);
                createdAny = true;
            }
        }

        // 3. Catálogo normalizado de Etapas de Selección (selection_stages)
        var stageDefinitions = new[]
        {
            new SelectionStage
            {
                StageCode = JobApplicationStatuses.Postulado,
                StageName = "1. Postulación Recibida",
                SequenceOrder = 1,
                ProgressPercentage = 15,
                IsActiveFunnelStage = true,
                IsTerminalClosedStage = false
            },
            new SelectionStage
            {
                StageCode = JobApplicationStatuses.FiltroCurricular,
                StageName = "2. Evaluación Curricular",
                SequenceOrder = 2,
                ProgressPercentage = 30,
                IsActiveFunnelStage = true,
                IsTerminalClosedStage = false
            },
            new SelectionStage
            {
                StageCode = JobApplicationStatuses.EnEntrevistas,
                StageName = "3. Entrevistas",
                SequenceOrder = 3,
                ProgressPercentage = 50,
                IsActiveFunnelStage = true,
                IsTerminalClosedStage = false
            },
            new SelectionStage
            {
                StageCode = JobApplicationStatuses.Referencias,
                StageName = "4. Verificación de Referencias",
                SequenceOrder = 4,
                ProgressPercentage = 65,
                IsActiveFunnelStage = true,
                IsTerminalClosedStage = false
            },
            new SelectionStage
            {
                StageCode = JobApplicationStatuses.TernaFinal,
                StageName = "5. Terna Finalista",
                SequenceOrder = 5,
                ProgressPercentage = 80,
                IsActiveFunnelStage = true,
                IsTerminalClosedStage = false
            },
            new SelectionStage
            {
                StageCode = JobApplicationStatuses.OfertaPresentada,
                StageName = "6. Oferta y Decisión Cliente",
                SequenceOrder = 6,
                ProgressPercentage = 90,
                IsActiveFunnelStage = true,
                IsTerminalClosedStage = false
            },
            new SelectionStage
            {
                StageCode = JobApplicationStatuses.Contratado,
                StageName = "7. Contratado",
                SequenceOrder = 7,
                ProgressPercentage = 100,
                IsActiveFunnelStage = false,
                IsTerminalClosedStage = true
            },
            new SelectionStage
            {
                StageCode = JobApplicationStatuses.Descartado,
                StageName = "Descartado",
                SequenceOrder = 0,
                ProgressPercentage = 0,
                IsActiveFunnelStage = false,
                IsTerminalClosedStage = true
            }
        };

        var existingStageCodes = await _dbContext.SelectionStages
            .Select(s => s.StageCode)
            .ToListAsync(cancellationToken);

        foreach (var stage in stageDefinitions)
        {
            if (!existingStageCodes.Contains(stage.StageCode, StringComparer.Ordinal))
            {
                _dbContext.SelectionStages.Add(stage);
                createdAny = true;
            }
        }

        if (createdAny)
        {
            _auditService.StageEvent(
                module: "Configuración Base",
                entityName: "CatalogsAndStages",
                entityId: AcademicBpmBenchmarks.ReclutamientoBenchmarkCode,
                action: "Sincronización de Catálogos Base, Etapas de Selección y Referencias BPM",
                details: "Catálogo de servicios, etapas normalizadas de selección (selection_stages) y referencias académicas BPM verificados.",
                isSyntheticData: false,
                explicitActor: ActorDescriptor.SystemStartup());

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<DemoSeedResult> SeedControlledDemoScenarioAsync(CancellationToken cancellationToken = default)
    {
        await EnsureReferenceCatalogsAsync(cancellationToken);

        // Si el escenario completo consolidado (incluyendo VAC-DEMO-2026-008) ya está presente, no duplicar nada
        var fullDatasetPresent = await _dbContext.JobPositions
            .AnyAsync(j => j.JobCode == "VAC-DEMO-2026-008", cancellationToken);

        if (fullDatasetPresent)
        {
            return new DemoSeedResult(
                WasAlreadySeeded: true,
                EntitiesCreated: 0,
                Summary: "El conjunto controlado de datos simulados (BTI29 / BTI33) ya se encuentra cargado. No se duplicaron registros.");
        }

        var seederActor = ActorDescriptor.ControlledDemoSeeder();
        var recSelCatalog = await _dbContext.ServiceCatalogItems
            .FirstAsync(s => s.Code == "REC-SEL", cancellationToken);

        var stagesByCode = await _dbContext.SelectionStages
            .ToDictionaryAsync(s => s.StageCode, StringComparer.Ordinal, cancellationToken);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var baseTimeUtc = new DateTime(2026, 11, 27, 18, 0, 0, DateTimeKind.Utc);
            var entitiesCreated = 0;

            // =========================================================================
            // 1. RESPONSABLES INTERNOS SIMULADOS (team_members)
            // =========================================================================
            var teamDefinitions = new[]
            {
                new TeamMember
                {
                    MemberCode = "RESP-DEMO-001",
                    FullName = "Valeria Mora Jiménez (Simulado)",
                    Email = "vmora.demo@agiletalent.example",
                    RoleTitle = "Líder de Reclutamiento Corporativo",
                    Department = "Reclutamiento y Selección",
                    IsActive = true,
                    IsSyntheticData = true
                },
                new TeamMember
                {
                    MemberCode = "RESP-DEMO-002",
                    FullName = "Daniel Vargas Solís (Simulado)",
                    Email = "dvargas.demo@agiletalent.example",
                    RoleTitle = "Consultor Senior Finanzas y TI",
                    Department = "Reclutamiento y Selección",
                    IsActive = true,
                    IsSyntheticData = true
                },
                new TeamMember
                {
                    MemberCode = "RESP-DEMO-003",
                    FullName = "Carolina Méndez Rojas (Simulado)",
                    Email = "cmendez.demo@agiletalent.example",
                    RoleTitle = "Especialista en Hospitalidad y Servicios",
                    Department = "Reclutamiento y Selección",
                    IsActive = true,
                    IsSyntheticData = true
                },
                new TeamMember
                {
                    MemberCode = "RESP-DEMO-004",
                    FullName = "Andrés Quirós Castro (Simulado)",
                    Email = "aquiros.demo@agiletalent.example",
                    RoleTitle = "Coordinador de Selección Operativa",
                    Department = "Reclutamiento y Selección",
                    IsActive = true,
                    IsSyntheticData = true
                }
            };

            foreach (var tm in teamDefinitions)
            {
                if (!await _dbContext.TeamMembers.AnyAsync(x => x.MemberCode == tm.MemberCode, cancellationToken))
                {
                    _dbContext.TeamMembers.Add(tm);
                    entitiesCreated++;
                }
            }
            await _dbContext.SaveChangesAsync(cancellationToken);

            var membersByCode = await _dbContext.TeamMembers
                .Where(m => m.IsSyntheticData)
                .ToDictionaryAsync(m => m.MemberCode, StringComparer.Ordinal, cancellationToken);

            var respValeria = membersByCode["RESP-DEMO-001"];
            var respDaniel = membersByCode["RESP-DEMO-002"];
            var respCarolina = membersByCode["RESP-DEMO-003"];
            var respAndres = membersByCode["RESP-DEMO-004"];

            // =========================================================================
            // 2. CLIENTES SIMULADOS (clients) — Reutiliza existentes o crea si faltan
            // =========================================================================
            var hotelClient = await _dbContext.Clients.FirstOrDefaultAsync(c => c.ClientCode == "CLI-DEMO-001", cancellationToken);
            if (hotelClient is null)
            {
                hotelClient = new Client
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
                    CreatedAtUtc = baseTimeUtc.AddDays(-40)
                };
                _dbContext.Clients.Add(hotelClient);
                _dbContext.ClientContacts.Add(new ClientContact
                {
                    Client = hotelClient,
                    FullName = "Laura Esquivel Mora (Contacto Sintético)",
                    JobTitle = "Gerente de Capital Humano",
                    Email = "lesquivel.demo@hotelcostasur.example",
                    Phone = "+506 8800-0101",
                    IsPrimary = true,
                    IsActive = true,
                    IsSyntheticData = true,
                    CreatedAtUtc = baseTimeUtc.AddDays(-40)
                });
                entitiesCreated += 2;
            }

            var novaClient = await _dbContext.Clients.FirstOrDefaultAsync(c => c.ClientCode == "CLI-DEMO-002", cancellationToken);
            if (novaClient is null)
            {
                novaClient = new Client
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
                    CreatedAtUtc = baseTimeUtc.AddDays(-30)
                };
                _dbContext.Clients.Add(novaClient);
                _dbContext.ClientContacts.Add(new ClientContact
                {
                    Client = novaClient,
                    FullName = "Roberto Chacón Brenes (Contacto Sintético)",
                    JobTitle = "Director Financiero",
                    Email = "rchacon.demo@gruponova.example",
                    Phone = "+506 8800-0202",
                    IsPrimary = true,
                    IsActive = true,
                    IsSyntheticData = true,
                    CreatedAtUtc = baseTimeUtc.AddDays(-30)
                });
                entitiesCreated += 2;
            }

            var biomedClient = await _dbContext.Clients.FirstOrDefaultAsync(c => c.ClientCode == "CLI-DEMO-003", cancellationToken);
            if (biomedClient is null)
            {
                biomedClient = new Client
                {
                    ClientCode = "CLI-DEMO-003",
                    Name = "BioMed Dispositivos CR",
                    LegalName = "BioMed Manufactura Avanzada S.A. (Ficticia - Demo)",
                    TaxId = "3-101-990033-DEMO",
                    Industry = "Dispositivos Médicos",
                    Phone = "+506 2430-0300",
                    Email = "talento.demo@biomedcr.example",
                    Address = "Zona Franca El Coyol",
                    City = "Alajuela",
                    Country = "Costa Rica",
                    IsActive = true,
                    IsSyntheticData = true,
                    CreatedAtUtc = baseTimeUtc.AddDays(-50)
                };
                _dbContext.Clients.Add(biomedClient);
                _dbContext.ClientContacts.Add(new ClientContact
                {
                    Client = biomedClient,
                    FullName = "Mónica Villalobos Araya (Contacto Sintético)",
                    JobTitle = "Gerente de Planta y Talento",
                    Email = "mvillalobos.demo@biomedcr.example",
                    Phone = "+506 8800-0303",
                    IsPrimary = true,
                    IsActive = true,
                    IsSyntheticData = true,
                    CreatedAtUtc = baseTimeUtc.AddDays(-50)
                });
                entitiesCreated += 2;
            }

            var logisticaClient = await _dbContext.Clients.FirstOrDefaultAsync(c => c.ClientCode == "CLI-DEMO-004", cancellationToken);
            if (logisticaClient is null)
            {
                logisticaClient = new Client
                {
                    ClientCode = "CLI-DEMO-004",
                    Name = "Logística Pacífico S.A.",
                    LegalName = "Operadora Logística del Pacífico S.A. (Ficticia - Demo)",
                    TaxId = "3-101-990044-DEMO",
                    Industry = "Logística y Comercio Exterior",
                    Phone = "+506 2630-0400",
                    Email = "capitalhumano.demo@logisticapacifico.example",
                    Address = "Parque Logístico Caldera - Belén",
                    City = "Heredia",
                    Country = "Costa Rica",
                    IsActive = true,
                    IsSyntheticData = true,
                    CreatedAtUtc = baseTimeUtc.AddDays(-35)
                };
                _dbContext.Clients.Add(logisticaClient);
                _dbContext.ClientContacts.Add(new ClientContact
                {
                    Client = logisticaClient,
                    FullName = "Esteban Coto Jiménez (Contacto Sintético)",
                    JobTitle = "Gerente de Operaciones",
                    Email = "ecoto.demo@logisticapacifico.example",
                    Phone = "+506 8800-0404",
                    IsPrimary = true,
                    IsActive = true,
                    IsSyntheticData = true,
                    CreatedAtUtc = baseTimeUtc.AddDays(-35)
                });
                entitiesCreated += 2;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            // =========================================================================
            // 3. OPORTUNIDADES, CONTRATO Y SERVICIO BASE (si aún no existían)
            // =========================================================================
            var hotelOpportunity = await _dbContext.CommercialOpportunities
                .FirstOrDefaultAsync(o => o.OpportunityCode == "OPP-DEMO-2026-001", cancellationToken);

            Service? hotelService = await _dbContext.Services
                .FirstOrDefaultAsync(s => s.ServiceCode == "SRV-DEMO-2026-001", cancellationToken);

            if (hotelOpportunity is null)
            {
                hotelOpportunity = new CommercialOpportunity
                {
                    OpportunityCode = "OPP-DEMO-2026-001",
                    ClientId = hotelClient.Id,
                    ServiceCatalogItemId = recSelCatalog.Id,
                    ResponsibleTeamMemberId = respCarolina.Id,
                    Title = "Reclutamiento Recepcionista y Coordinación Huéspedes (Temporada Alta)",
                    Stage = OpportunityStages.Contacto,
                    Probability = 10,
                    EstimatedAmount = 1650000.00m,
                    Currency = CurrencyCodes.CRC,
                    ExpectedCloseDateUtc = baseTimeUtc.AddDays(-10),
                    ResponsibleName = respCarolina.FullName,
                    Status = OpportunityStatuses.Abierta,
                    Notes = "Escenario sintético demostrativo del sector hotelero.",
                    IsSyntheticData = true,
                    CreatedAtUtc = baseTimeUtc.AddDays(-36)
                };
                _dbContext.CommercialOpportunities.Add(hotelOpportunity);
                await _dbContext.SaveChangesAsync(cancellationToken);
                entitiesCreated++;

                DomainWorkflowRules.TransitionOpportunityStage(hotelOpportunity, OpportunityStages.ReunionNecesidades, seederActor.ActorIdentifier, isSynthetic: true);
                DomainWorkflowRules.TransitionOpportunityStage(hotelOpportunity, OpportunityStages.PropuestaEnviada, seederActor.ActorIdentifier, isSynthetic: true);
                DomainWorkflowRules.TransitionOpportunityStage(hotelOpportunity, OpportunityStages.Negociacion, seederActor.ActorIdentifier, isSynthetic: true);
                entitiesCreated += 3;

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
                    StartDateUtc = baseTimeUtc.AddDays(-35),
                    EndDateUtc = baseTimeUtc.AddDays(50),
                    Status = ContractStatuses.Borrador,
                    IsAccepted = false,
                    TermsSummary = "Garantía de reposición de 60 días (CRC).",
                    IsSyntheticData = true,
                    CreatedAtUtc = baseTimeUtc.AddDays(-35)
                };
                hotelContract.RegisterClientAcceptance("Laura Esquivel Mora - Gerente de Capital Humano", baseTimeUtc.AddDays(-35));
                _dbContext.Contracts.Add(hotelContract);
                await _dbContext.SaveChangesAsync(cancellationToken);
                entitiesCreated++;

                DomainWorkflowRules.TransitionOpportunityStage(hotelOpportunity, OpportunityStages.ContratoFirmado, seederActor.ActorIdentifier, hotelContract, isSynthetic: true);
                hotelService = DomainWorkflowRules.CreateActivatedServiceFromAcceptedContract(
                    hotelContract, "SRV-DEMO-2026-001", "Servicio activo de Reclutamiento y Selección para Hotel Costa Sur.", isSynthetic: true);
                _dbContext.Services.Add(hotelService);
                await _dbContext.SaveChangesAsync(cancellationToken);
                entitiesCreated += 2;
            }
            else if (!hotelOpportunity.ResponsibleTeamMemberId.HasValue)
            {
                hotelOpportunity.ResponsibleTeamMemberId = respCarolina.Id;
                hotelOpportunity.ResponsibleName = respCarolina.FullName;
            }

            var novaOpportunity = await _dbContext.CommercialOpportunities
                .FirstOrDefaultAsync(o => o.OpportunityCode == "OPP-DEMO-2026-002", cancellationToken);
            if (novaOpportunity is null)
            {
                novaOpportunity = new CommercialOpportunity
                {
                    OpportunityCode = "OPP-DEMO-2026-002",
                    ClientId = novaClient.Id,
                    ServiceCatalogItemId = recSelCatalog.Id,
                    ResponsibleTeamMemberId = respDaniel.Id,
                    Title = "Búsqueda Analista Financiero Bilingüe",
                    Stage = OpportunityStages.Contacto,
                    Probability = 10,
                    EstimatedAmount = 3200.00m,
                    Currency = CurrencyCodes.USD,
                    ExpectedCloseDateUtc = baseTimeUtc.AddDays(15),
                    ResponsibleName = respDaniel.FullName,
                    Status = OpportunityStatuses.Abierta,
                    Notes = "Oportunidad abierta en USD.",
                    IsSyntheticData = true,
                    CreatedAtUtc = baseTimeUtc.AddDays(-18)
                };
                _dbContext.CommercialOpportunities.Add(novaOpportunity);
                await _dbContext.SaveChangesAsync(cancellationToken);
                DomainWorkflowRules.TransitionOpportunityStage(novaOpportunity, OpportunityStages.ReunionNecesidades, seederActor.ActorIdentifier, isSynthetic: true);
                DomainWorkflowRules.TransitionOpportunityStage(novaOpportunity, OpportunityStages.PropuestaEnviada, seederActor.ActorIdentifier, isSynthetic: true);
                entitiesCreated += 3;
            }
            else if (!novaOpportunity.ResponsibleTeamMemberId.HasValue)
            {
                novaOpportunity.ResponsibleTeamMemberId = respDaniel.Id;
                novaOpportunity.ResponsibleName = respDaniel.FullName;
            }

            // =========================================================================
            // 4. VACANTES EN MÚLTIPLES ESTADOS, PRIORIDADES Y FECHAS (BTI29 Taller 4)
            // =========================================================================
            // Actualizar no-destructivamente VAC-DEMO-2026-001 y VAC-DEMO-2026-002 si ya existían de la migración anterior
            var vac1 = await _dbContext.JobPositions.FirstOrDefaultAsync(j => j.JobCode == "VAC-DEMO-2026-001", cancellationToken);
            if (vac1 is null)
            {
                vac1 = new JobPosition
                {
                    JobCode = "VAC-DEMO-2026-001",
                    ServiceId = hotelService?.Id,
                    ClientId = hotelClient.Id,
                    ResponsibleTeamMemberId = respCarolina.Id,
                    Title = "Recepcionista Bilingüe",
                    Description = "Atención de recepción, check-in/check-out y servicio al huésped internacional.",
                    Requirements = "Inglés B2+, experiencia mínima de 2 años en hotelería, manejo de sistemas PMS.",
                    Location = "Guanacaste, Costa Rica",
                    PlazasCount = 2,
                    SalaryMin = 650000.00m,
                    SalaryMax = 780000.00m,
                    Currency = CurrencyCodes.CRC,
                    ResponsibleName = respCarolina.FullName,
                    Priority = JobPositionPriorities.Alta,
                    Status = JobPositionStatuses.EnEvaluacion,
                    OpenedAtUtc = new DateTime(2026, 11, 5, 14, 0, 0, DateTimeKind.Utc),
                    TargetFillDateUtc = new DateTime(2026, 12, 4, 23, 59, 59, DateTimeKind.Utc),
                    IsSyntheticData = true,
                    CreatedAtUtc = new DateTime(2026, 11, 5, 14, 0, 0, DateTimeKind.Utc)
                };
                _dbContext.JobPositions.Add(vac1);
                entitiesCreated++;
            }
            else
            {
                vac1.ResponsibleTeamMemberId = respCarolina.Id;
                vac1.ResponsibleName = respCarolina.FullName;
                vac1.Priority = JobPositionPriorities.Alta;
                vac1.Status = JobPositionStatuses.EnEvaluacion;
                vac1.OpenedAtUtc = new DateTime(2026, 11, 5, 14, 0, 0, DateTimeKind.Utc);
                vac1.TargetFillDateUtc = new DateTime(2026, 12, 4, 23, 59, 59, DateTimeKind.Utc);
            }

            var vac2 = await _dbContext.JobPositions.FirstOrDefaultAsync(j => j.JobCode == "VAC-DEMO-2026-002", cancellationToken);
            if (vac2 is null)
            {
                vac2 = new JobPosition
                {
                    JobCode = "VAC-DEMO-2026-002",
                    ServiceId = hotelService?.Id,
                    ClientId = hotelClient.Id,
                    ResponsibleTeamMemberId = respCarolina.Id,
                    Title = "Coordinador de Experiencia de Huéspedes",
                    Description = "Coordinación de estancias ejecutivas y atención personalizada.",
                    Requirements = "Inglés C1, liderazgo de equipos de hospitalidad, disponibilidad de horarios.",
                    Location = "Guanacaste, Costa Rica",
                    PlazasCount = 1,
                    SalaryMin = 1500.00m,
                    SalaryMax = 1850.00m,
                    Currency = CurrencyCodes.USD,
                    ResponsibleName = respCarolina.FullName,
                    Priority = JobPositionPriorities.Critica,
                    Status = JobPositionStatuses.Activa,
                    OpenedAtUtc = new DateTime(2026, 10, 24, 14, 0, 0, DateTimeKind.Utc),
                    TargetFillDateUtc = new DateTime(2026, 11, 20, 23, 59, 59, DateTimeKind.Utc), // En atraso para pruebas
                    IsSyntheticData = true,
                    CreatedAtUtc = new DateTime(2026, 10, 24, 14, 0, 0, DateTimeKind.Utc)
                };
                _dbContext.JobPositions.Add(vac2);
                entitiesCreated++;
            }
            else
            {
                vac2.ResponsibleTeamMemberId = respCarolina.Id;
                vac2.ResponsibleName = respCarolina.FullName;
                vac2.Priority = JobPositionPriorities.Critica;
                vac2.Status = JobPositionStatuses.Activa;
                vac2.OpenedAtUtc = new DateTime(2026, 10, 24, 14, 0, 0, DateTimeKind.Utc);
                vac2.TargetFillDateUtc = new DateTime(2026, 11, 20, 23, 59, 59, DateTimeKind.Utc);
            }

            var additionalVacancies = new[]
            {
                new JobPosition
                {
                    JobCode = "VAC-DEMO-2026-003",
                    ClientId = novaClient.Id,
                    ResponsibleTeamMemberId = respDaniel.Id,
                    Title = "Analista Financiero Senior FP&A",
                    Description = "Modelado financiero, presupuestos corporativos y reportes directivos.",
                    Requirements = "CPA o Finanzas, inglés B2+, Excel avanzado y SQL/BI.",
                    Location = "Escazú, San José",
                    PlazasCount = 1,
                    SalaryMin = 1450000.00m,
                    SalaryMax = 1750000.00m,
                    Currency = CurrencyCodes.CRC,
                    ResponsibleName = respDaniel.FullName,
                    Priority = JobPositionPriorities.Alta,
                    Status = JobPositionStatuses.EnEvaluacion,
                    OpenedAtUtc = new DateTime(2026, 11, 10, 15, 0, 0, DateTimeKind.Utc),
                    TargetFillDateUtc = new DateTime(2026, 12, 8, 23, 59, 59, DateTimeKind.Utc),
                    IsSyntheticData = true,
                    CreatedAtUtc = new DateTime(2026, 11, 10, 15, 0, 0, DateTimeKind.Utc)
                },
                new JobPosition
                {
                    JobCode = "VAC-DEMO-2026-004",
                    ClientId = novaClient.Id,
                    ResponsibleTeamMemberId = respDaniel.Id,
                    Title = "Especialista de Cumplimiento y Riesgo",
                    Description = "Monitoreo normativo SUGEF y matrices de riesgo operativo.",
                    Requirements = "3 años en banca o cumplimiento regulatorio.",
                    Location = "San José, Costa Rica",
                    PlazasCount = 1,
                    SalaryMin = 1300000.00m,
                    SalaryMax = 1550000.00m,
                    Currency = CurrencyCodes.CRC,
                    ResponsibleName = respDaniel.FullName,
                    Priority = JobPositionPriorities.Media,
                    Status = JobPositionStatuses.Activa,
                    OpenedAtUtc = new DateTime(2026, 11, 21, 15, 0, 0, DateTimeKind.Utc),
                    TargetFillDateUtc = new DateTime(2026, 12, 20, 23, 59, 59, DateTimeKind.Utc),
                    IsSyntheticData = true,
                    CreatedAtUtc = new DateTime(2026, 11, 21, 15, 0, 0, DateTimeKind.Utc)
                },
                new JobPosition
                {
                    JobCode = "VAC-DEMO-2026-005",
                    ClientId = biomedClient.Id,
                    ResponsibleTeamMemberId = respValeria.Id,
                    Title = "Ingeniero de Calidad de Manufactura",
                    Description = "Aseguramiento de calidad en líneas de dispositivos médicos ISO 13485.",
                    Requirements = "Ingeniería Industrial o Electromecánica, inglés C1, Six Sigma.",
                    Location = "El Coyol, Alajuela",
                    PlazasCount = 2,
                    SalaryMin = 2400.00m,
                    SalaryMax = 2900.00m,
                    Currency = CurrencyCodes.USD,
                    ResponsibleName = respValeria.FullName,
                    Priority = JobPositionPriorities.Critica,
                    Status = JobPositionStatuses.EnEvaluacion,
                    OpenedAtUtc = new DateTime(2026, 10, 18, 14, 0, 0, DateTimeKind.Utc),
                    TargetFillDateUtc = new DateTime(2026, 11, 17, 23, 59, 59, DateTimeKind.Utc), // En atraso (vencida)
                    IsSyntheticData = true,
                    CreatedAtUtc = new DateTime(2026, 10, 18, 14, 0, 0, DateTimeKind.Utc)
                },
                new JobPosition
                {
                    JobCode = "VAC-DEMO-2026-006",
                    ClientId = biomedClient.Id,
                    ResponsibleTeamMemberId = respValeria.Id,
                    Title = "Técnico de Validación de Equipos",
                    Description = "Ejecución de protocolos IQ/OQ/PQ en cuarto limpio.",
                    Requirements = "Técnico en Electromecánica o Metrología, 2 años en industria médica.",
                    Location = "El Coyol, Alajuela",
                    PlazasCount = 1,
                    SalaryMin = 850000.00m,
                    SalaryMax = 980000.00m,
                    Currency = CurrencyCodes.CRC,
                    ResponsibleName = respValeria.FullName,
                    Priority = JobPositionPriorities.Media,
                    Status = JobPositionStatuses.Cerrada,
                    OpenedAtUtc = new DateTime(2026, 10, 8, 14, 0, 0, DateTimeKind.Utc),
                    TargetFillDateUtc = new DateTime(2026, 11, 10, 23, 59, 59, DateTimeKind.Utc),
                    ClosedAtUtc = new DateTime(2026, 11, 6, 20, 0, 0, DateTimeKind.Utc),
                    IsSyntheticData = true,
                    CreatedAtUtc = new DateTime(2026, 10, 8, 14, 0, 0, DateTimeKind.Utc)
                },
                new JobPosition
                {
                    JobCode = "VAC-DEMO-2026-007",
                    ClientId = logisticaClient.Id,
                    ResponsibleTeamMemberId = respAndres.Id,
                    Title = "Jefe de Operaciones Portuarias y Aduanas",
                    Description = "Coordinación de despachos marítimos, tránsito aduanero y flotilla.",
                    Requirements = "Licenciatura en Administración Aduanera o Logística, 4 años de experiencia.",
                    Location = "Belén, Heredia",
                    PlazasCount = 1,
                    SalaryMin = 1600000.00m,
                    SalaryMax = 1900000.00m,
                    Currency = CurrencyCodes.CRC,
                    ResponsibleName = respAndres.FullName,
                    Priority = JobPositionPriorities.Alta,
                    Status = JobPositionStatuses.Activa,
                    OpenedAtUtc = new DateTime(2026, 11, 14, 14, 0, 0, DateTimeKind.Utc),
                    TargetFillDateUtc = new DateTime(2026, 12, 5, 23, 59, 59, DateTimeKind.Utc),
                    IsSyntheticData = true,
                    CreatedAtUtc = new DateTime(2026, 11, 14, 14, 0, 0, DateTimeKind.Utc)
                },
                new JobPosition
                {
                    JobCode = "VAC-DEMO-2026-008",
                    ClientId = logisticaClient.Id,
                    ResponsibleTeamMemberId = respAndres.Id,
                    Title = "Coordinador de Tráfico Internacional",
                    Description = "Seguimiento de embarques consolidados e importaciones.",
                    Requirements = "Inglés intermedio, manejo de Incoterms 2020.",
                    Location = "Puntarenas, Costa Rica",
                    PlazasCount = 1,
                    SalaryMin = 950000.00m,
                    SalaryMax = 1150000.00m,
                    Currency = CurrencyCodes.CRC,
                    ResponsibleName = respAndres.FullName,
                    Priority = JobPositionPriorities.Baja,
                    Status = JobPositionStatuses.Cancelada,
                    OpenedAtUtc = new DateTime(2026, 10, 28, 14, 0, 0, DateTimeKind.Utc),
                    TargetFillDateUtc = new DateTime(2026, 11, 25, 23, 59, 59, DateTimeKind.Utc),
                    ClosedAtUtc = new DateTime(2026, 11, 15, 18, 0, 0, DateTimeKind.Utc),
                    IsSyntheticData = true,
                    CreatedAtUtc = new DateTime(2026, 10, 28, 14, 0, 0, DateTimeKind.Utc)
                }
            };

            foreach (var vac in additionalVacancies)
            {
                if (!await _dbContext.JobPositions.AnyAsync(x => x.JobCode == vac.JobCode, cancellationToken))
                {
                    _dbContext.JobPositions.Add(vac);
                    entitiesCreated++;
                }
            }
            await _dbContext.SaveChangesAsync(cancellationToken);

            var vacanciesByCode = await _dbContext.JobPositions
                .Where(j => j.IsSyntheticData)
                .ToDictionaryAsync(j => j.JobCode, StringComparer.Ordinal, cancellationToken);

            // =========================================================================
            // 5. CANDIDATOS SIMULADOS (candidates)
            // =========================================================================
            var candidateDefinitions = new[]
            {
                new Candidate
                {
                    CandidateCode = "CAN-DEMO-001",
                    FullName = "Sofía Solano Méndez (Perfil Sintético)",
                    Email = "sofia.solano.demo@candidatos-sinteticos.example",
                    Phone = "+506 7000-0001",
                    Location = "Liberia, Guanacaste",
                    Headline = "Especialista en Hospitalidad y Recepción Bilingüe",
                    Skills = "Atención al Huésped, Inglés C1, Opera PMS",
                    ExperienceSummary = "4 años en recepción hotelera (datos ficticios).",
                    ExpectedSalary = 720000.00m,
                    ExpectedSalaryCurrency = CurrencyCodes.CRC,
                    IsAvailable = true,
                    IsSyntheticData = true
                },
                new Candidate
                {
                    CandidateCode = "CAN-DEMO-002",
                    FullName = "Marco Brenes Castro (Perfil Sintético)",
                    Email = "marco.brenes.demo@candidatos-sinteticos.example",
                    Phone = "+506 7000-0002",
                    Location = "Santa Cruz, Guanacaste",
                    Headline = "Recepcionista y Coordinador Operativo",
                    Skills = "Front Desk, Inglés B2, Servicio al Cliente",
                    ExperienceSummary = "2 años en servicios turísticos y logística (datos ficticios).",
                    ExpectedSalary = 680000.00m,
                    ExpectedSalaryCurrency = CurrencyCodes.CRC,
                    IsAvailable = true,
                    IsSyntheticData = true
                },
                new Candidate
                {
                    CandidateCode = "CAN-DEMO-003",
                    FullName = "Javier Alfaro Quesada (Perfil Sintético)",
                    Email = "javier.alfaro.demo@candidatos-sinteticos.example",
                    Phone = "+506 7000-0003",
                    Location = "Curridabat, San José",
                    Headline = "Analista Financiero Senior CPA",
                    Skills = "FP&A, Presupuestos, SQL, Power BI, Inglés B2+",
                    ExperienceSummary = "5 años en planeación financiera regional (datos ficticios).",
                    ExpectedSalary = 1650000.00m,
                    ExpectedSalaryCurrency = CurrencyCodes.CRC,
                    IsAvailable = true,
                    IsSyntheticData = true
                },
                new Candidate
                {
                    CandidateCode = "CAN-DEMO-004",
                    FullName = "Paula Cordero Salazar (Perfil Sintético)",
                    Email = "paula.cordero.demo@candidatos-sinteticos.example",
                    Phone = "+506 7000-0004",
                    Location = "Belén, Heredia",
                    Headline = "Analista de Costos y Calidad Industrial",
                    Skills = "Finanzas Industriales, SAP, ISO 9001, Inglés B2",
                    ExperienceSummary = "3 años en empresas multinacionales de zona franca (datos ficticios).",
                    ExpectedSalary = 1500000.00m,
                    ExpectedSalaryCurrency = CurrencyCodes.CRC,
                    IsAvailable = true,
                    IsSyntheticData = true
                },
                new Candidate
                {
                    CandidateCode = "CAN-DEMO-005",
                    FullName = "Camila Salazar Umaña (Perfil Sintético)",
                    Email = "camila.salazar.demo@candidatos-sinteticos.example",
                    Phone = "+506 7000-0005",
                    Location = "Alajuela Centro",
                    Headline = "Ingeniera de Calidad Dispositivos Médicos",
                    Skills = "ISO 13485, CAPA, Six Sigma Green Belt, Inglés C1",
                    ExperienceSummary = "5 años en manufactura médica en El Coyol (datos ficticios).",
                    ExpectedSalary = 2700.00m,
                    ExpectedSalaryCurrency = CurrencyCodes.USD,
                    IsAvailable = true,
                    IsSyntheticData = true
                },
                new Candidate
                {
                    CandidateCode = "CAN-DEMO-006",
                    FullName = "Diego Rojas Alvarado (Perfil Sintético)",
                    Email = "diego.rojas.demo@candidatos-sinteticos.example",
                    Phone = "+506 7000-0006",
                    Location = "Grecia, Alajuela",
                    Headline = "Especialista en Validaciones y Metrología",
                    Skills = "IQ/OQ/PQ, Cuarto Limpio, Buenas Prácticas de Manufactura",
                    ExperienceSummary = "4 años en validación de equipos médicos (datos ficticios).",
                    ExpectedSalary = 920000.00m,
                    ExpectedSalaryCurrency = CurrencyCodes.CRC,
                    IsAvailable = false,
                    IsSyntheticData = true
                },
                new Candidate
                {
                    CandidateCode = "CAN-DEMO-007",
                    FullName = "Elena Campos Montero (Perfil Sintético)",
                    Email = "elena.campos.demo@candidatos-sinteticos.example",
                    Phone = "+506 7000-0007",
                    Location = "Heredia, Costa Rica",
                    Headline = "Coordinadora de Logística y Atención Ejecutiva",
                    Skills = "Aduanas, Tráfico Marítimo, Inglés C1, Liderazgo",
                    ExperienceSummary = "6 años en operaciones logísticas y servicio corporativo (datos ficticios).",
                    ExpectedSalary = 1720000.00m,
                    ExpectedSalaryCurrency = CurrencyCodes.CRC,
                    IsAvailable = true,
                    IsSyntheticData = true
                },
                new Candidate
                {
                    CandidateCode = "CAN-DEMO-008",
                    FullName = "Luis Ureña Fallas (Perfil Sintético)",
                    Email = "luis.urena.demo@candidatos-sinteticos.example",
                    Phone = "+506 7000-0008",
                    Location = "Cartago, Costa Rica",
                    Headline = "Analista Junior de Operaciones",
                    Skills = "Excel, Contabilidad Base, Inventarios",
                    ExperienceSummary = "1 año en soporte administrativo (datos ficticios).",
                    ExpectedSalary = 820000.00m,
                    ExpectedSalaryCurrency = CurrencyCodes.CRC,
                    IsAvailable = true,
                    IsSyntheticData = true
                }
            };

            foreach (var cand in candidateDefinitions)
            {
                if (!await _dbContext.Candidates.AnyAsync(x => x.CandidateCode == cand.CandidateCode, cancellationToken))
                {
                    _dbContext.Candidates.Add(cand);
                    entitiesCreated++;
                }
            }
            await _dbContext.SaveChangesAsync(cancellationToken);

            var candidatesByCode = await _dbContext.Candidates
                .Where(c => c.IsSyntheticData)
                .ToDictionaryAsync(c => c.CandidateCode, StringComparer.Ordinal, cancellationToken);

            // =========================================================================
            // 6. POSTULACIONES Y AVANCE POR ETAPAS (job_applications + histories)
            // Nota: VAC-DEMO-2026-004 se mantiene intencionalmente con 0 postulaciones
            // =========================================================================
            var plannedApplications = new (string JobCode, string CandidateCode, string[] StageProgression, string? DiscardReason)[]
            {
                ("VAC-DEMO-2026-001", "CAN-DEMO-001", new[] { JobApplicationStatuses.FiltroCurricular, JobApplicationStatuses.EnEntrevistas, JobApplicationStatuses.TernaFinal }, null),
                ("VAC-DEMO-2026-001", "CAN-DEMO-002", new[] { JobApplicationStatuses.EnEntrevistas }, null),
                ("VAC-DEMO-2026-002", "CAN-DEMO-001", new[] { JobApplicationStatuses.FiltroCurricular }, null),
                ("VAC-DEMO-2026-002", "CAN-DEMO-007", new[] { JobApplicationStatuses.FiltroCurricular, JobApplicationStatuses.EnEntrevistas }, null),
                ("VAC-DEMO-2026-003", "CAN-DEMO-003", new[] { JobApplicationStatuses.FiltroCurricular, JobApplicationStatuses.EnEntrevistas, JobApplicationStatuses.TernaFinal, JobApplicationStatuses.OfertaPresentada }, null),
                ("VAC-DEMO-2026-003", "CAN-DEMO-004", new[] { JobApplicationStatuses.FiltroCurricular, JobApplicationStatuses.EnEntrevistas, JobApplicationStatuses.Referencias }, null),
                ("VAC-DEMO-2026-003", "CAN-DEMO-008", new[] { JobApplicationStatuses.Descartado }, "Experiencia menor al perfil senior requerido."),
                ("VAC-DEMO-2026-005", "CAN-DEMO-005", new[] { JobApplicationStatuses.FiltroCurricular, JobApplicationStatuses.EnEntrevistas, JobApplicationStatuses.Referencias, JobApplicationStatuses.TernaFinal }, null),
                ("VAC-DEMO-2026-005", "CAN-DEMO-006", new[] { JobApplicationStatuses.FiltroCurricular, JobApplicationStatuses.EnEntrevistas, JobApplicationStatuses.Referencias }, null),
                ("VAC-DEMO-2026-005", "CAN-DEMO-004", new[] { JobApplicationStatuses.FiltroCurricular }, null),
                ("VAC-DEMO-2026-006", "CAN-DEMO-006", new[] { JobApplicationStatuses.FiltroCurricular, JobApplicationStatuses.EnEntrevistas, JobApplicationStatuses.OfertaPresentada, JobApplicationStatuses.Contratado }, null),
                ("VAC-DEMO-2026-006", "CAN-DEMO-008", new[] { JobApplicationStatuses.Descartado }, "No cuenta con experiencia previa en cuarto limpio."),
                ("VAC-DEMO-2026-007", "CAN-DEMO-007", new[] { JobApplicationStatuses.FiltroCurricular }, null),
                ("VAC-DEMO-2026-007", "CAN-DEMO-002", Array.Empty<string>(), null), // Permanece en Postulado (15%)
                ("VAC-DEMO-2026-008", "CAN-DEMO-003", Array.Empty<string>(), null)  // Vacante luego cancelada
            };

            foreach (var plan in plannedApplications)
            {
                var job = vacanciesByCode[plan.JobCode];
                var cand = candidatesByCode[plan.CandidateCode];

                var existingApp = await _dbContext.JobApplications
                    .Include(a => a.Histories)
                    .FirstOrDefaultAsync(a => a.JobPositionId == job.Id && a.CandidateId == cand.Id, cancellationToken);

                if (existingApp is null)
                {
                    var initialStage = stagesByCode[JobApplicationStatuses.Postulado];
                    var newApp = new JobApplication
                    {
                        JobPositionId = job.Id,
                        CandidateId = cand.Id,
                        CurrentSelectionStageId = initialStage.Id,
                        Status = JobApplicationStatuses.Postulado,
                        ApplicationDateUtc = job.OpenedAtUtc.AddDays(2),
                        ExperienceNotes = $"Evaluación simulada para {job.Title}.",
                        Observations = "Registro sintético para pruebas de BTI29 y BTI33.",
                        IsSyntheticData = true,
                        CreatedAtUtc = job.OpenedAtUtc.AddDays(2)
                    };

                    _dbContext.JobApplications.Add(newApp);
                    await _dbContext.SaveChangesAsync(cancellationToken);
                    entitiesCreated++;

                    // Historial inicial de postulación
                    _dbContext.JobApplicationHistories.Add(new JobApplicationHistory
                    {
                        JobApplicationId = newApp.Id,
                        SelectionStageId = initialStage.Id,
                        PreviousStatus = null,
                        NewStatus = JobApplicationStatuses.Postulado,
                        ChangedByActor = seederActor.ActorIdentifier,
                        Notes = "Postulación inicial registrada.",
                        IsSyntheticData = true,
                        ChangedAtUtc = job.OpenedAtUtc.AddDays(2)
                    });
                    entitiesCreated++;

                    foreach (var nextStatus in plan.StageProgression)
                    {
                        var stageEntity = stagesByCode[nextStatus];
                        DomainWorkflowRules.TransitionApplicationStatus(
                            newApp,
                            nextStatus,
                            seederActor.ActorIdentifier,
                            notes: $"Avance simulado a etapa {stageEntity.StageName}.",
                            discardReason: nextStatus == JobApplicationStatuses.Descartado ? plan.DiscardReason : null,
                            isSynthetic: true,
                            selectionStageId: stageEntity.Id);
                        entitiesCreated++;
                    }
                }
                else
                {
                    // Backfill no-destructivo de CurrentSelectionStageId y SelectionStageId para postulaciones ya existentes
                    if (!existingApp.CurrentSelectionStageId.HasValue &&
                        stagesByCode.TryGetValue(existingApp.Status, out var matchedStage))
                    {
                        existingApp.CurrentSelectionStageId = matchedStage.Id;
                    }

                    foreach (var hist in existingApp.Histories)
                    {
                        if (!hist.SelectionStageId.HasValue &&
                            stagesByCode.TryGetValue(hist.NewStatus, out var histStage))
                        {
                            hist.SelectionStageId = histStage.Id;
                        }
                    }
                }
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            // 7. Registro transaccional de auditoría
            _auditService.StageEvent(
                module: "Datos Sintéticos",
                entityName: "DemoDatasetBTI29_BTI33",
                entityId: "VAC-DEMO-2026-001..008",
                action: "Consolidación Idempotente de Datos Simulados (BTI29 / BTI33)",
                details: $"Conjunto simulado consolidado con {entitiesCreated} nuevos registros (4 clientes, 4 responsables, 8 etapas, 8 vacantes con estados/prioridades/fechas variadas, 8 candidatos y 15 postulaciones).",
                result: "Success",
                isSyntheticData: true,
                explicitActor: seederActor);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new DemoSeedResult(
                WasAlreadySeeded: false,
                EntitiesCreated: entitiesCreated,
                Summary: $"Conjunto simulado consolidado exitosamente ({entitiesCreated} registros nuevos añadidos sin alterar datos previos).");
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
