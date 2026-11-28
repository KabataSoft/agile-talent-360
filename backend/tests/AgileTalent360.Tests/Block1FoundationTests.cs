using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Domain;
using AgileTalent360.WebApi.Models;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AgileTalent360.Tests;

public class Block1FoundationTests
{
    [Fact]
    public void Currency_DefaultIsCrc_AndForbidsCrossCurrencyAdditionWithoutExplicitConversion()
    {
        var defaultMoney = new MonetaryAmount(1500000.556m);
        Assert.Equal(CurrencyCodes.CRC, defaultMoney.Currency);
        Assert.Equal(1500000.56m, defaultMoney.Amount);

        var usdMoney = new MonetaryAmount(2500.00m, CurrencyCodes.USD);
        Assert.Equal(CurrencyCodes.USD, usdMoney.Currency);

        // No se permite sumar CRC + USD sin conversión explícita
        Assert.Throws<InvalidOperationException>(() => defaultMoney.Add(usdMoney));

        // Conversión explícita válida
        var convertedToCrc = usdMoney.ConvertTo(CurrencyCodes.CRC, 512.50m);
        var sumInCrc = defaultMoney.Add(convertedToCrc);
        Assert.Equal(CurrencyCodes.CRC, sumInCrc.Currency);
        Assert.Equal(1500000.56m + (2500.00m * 512.50m), sumInCrc.Amount);

        // Moneda no soportada es rechazada
        Assert.Throws<ArgumentException>(() => new MonetaryAmount(100m, "EUR"));
    }

    [Fact]
    public void Opportunity_CannotAdvanceToContratoFirmado_WithoutAcceptedContract()
    {
        var opp = new CommercialOpportunity
        {
            OpportunityCode = "OPP-TEST-01",
            Title = "Reclutamiento Gerencia",
            EstimatedAmount = 1800000m,
            ExpectedCloseDateUtc = DateTime.UtcNow.AddDays(10),
            ResponsibleName = "Operador Local"
        };

        Assert.Equal(CurrencyCodes.CRC, opp.Currency);

        // Sin contrato: debe fallar al intentar pasar a ContratoFirmado
        Assert.Throws<InvalidOperationException>(() =>
            DomainWorkflowRules.TransitionOpportunityStage(opp, OpportunityStages.ContratoFirmado, "Operador Local"));

        // Con contrato en Borrador (no aceptado): también debe fallar
        var draftContract = new Contract
        {
            ContractNumber = "CTR-TEST-01",
            Title = "Contrato en Borrador",
            AgreedAmount = 1800000m,
            StartDateUtc = DateTime.UtcNow
        };

        Assert.False(draftContract.IsAccepted);
        Assert.Equal(ContractStatuses.Borrador, draftContract.Status);

        Assert.Throws<InvalidOperationException>(() =>
            DomainWorkflowRules.TransitionOpportunityStage(opp, OpportunityStages.ContratoFirmado, "Operador Local", draftContract));

        Assert.Throws<InvalidOperationException>(() =>
            DomainWorkflowRules.CreateActivatedServiceFromAcceptedContract(draftContract, "SRV-TEST-01", "Servicio"));

        // Una vez registrada formalmente la aceptación del cliente, se habilita ContratoFirmado y la activación del Servicio
        draftContract.RegisterClientAcceptance("Directora RRHH Cliente");
        Assert.True(draftContract.IsAccepted);
        Assert.Equal(ContractStatuses.Aceptado, draftContract.Status);
        Assert.NotNull(draftContract.AcceptedAtUtc);

        var history = DomainWorkflowRules.TransitionOpportunityStage(
            opp, OpportunityStages.ContratoFirmado, "Operador Local", draftContract);

        Assert.Equal(OpportunityStages.ContratoFirmado, opp.Stage);
        Assert.Equal(100, opp.Probability);
        Assert.Equal(OpportunityStatuses.Ganada, opp.Status);
        Assert.Equal(100, history.NewProbability);

        var service = DomainWorkflowRules.CreateActivatedServiceFromAcceptedContract(
            draftContract, "SRV-TEST-01", "Servicio Reclutamiento Activo");

        Assert.Equal(ServiceStatuses.Activo, service.Status);

        // Evita duplicar servicio para el mismo contrato
        Assert.Throws<InvalidOperationException>(() =>
            DomainWorkflowRules.CreateActivatedServiceFromAcceptedContract(draftContract, "SRV-TEST-02", "Duplicado"));
    }

    [Fact]
    public void TimeHelper_StoresUtc_AndPresentsCostaRicaUtcMinusSix()
    {
        var sampleUtc = new DateTime(2026, 11, 26, 18, 30, 0, DateTimeKind.Utc);
        var crTime = CostaRicaTimeHelper.ToCostaRicaTime(sampleUtc);

        Assert.Equal(TimeSpan.FromHours(-6), crTime.Offset);
        Assert.Equal(12, crTime.Hour);
        Assert.Equal(30, crTime.Minute);
        Assert.Equal("2026-11-26T12:30:00-06:00", CostaRicaTimeHelper.FormatCostaRicaIso(sampleUtc));
    }

    [Fact]
    public void ActorResolver_NeverSimulatesAuthenticatedUsersWhenUnauthenticated()
    {
        var httpContext = new DefaultHttpContext();
        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var resolver = new HttpActorContextResolver(accessor);

        var actor = resolver.ResolveCurrentActor();

        Assert.False(actor.IsAuthenticated);
        Assert.Equal(ActorTypes.UnauthenticatedLocalOperator, actor.ActorType);
        Assert.Contains("Sin Autenticar", actor.ActorIdentifier);
    }

    [Fact]
    public void AcademicBpmBenchmark_ConstantsMatchSpecification()
    {
        Assert.Equal(4985.00m, AcademicBpmBenchmarks.AsIsMinutes);
        Assert.Equal(3315.00m, AcademicBpmBenchmarks.ToBeEstimatedMinutes);
        Assert.Equal(33.50m, AcademicBpmBenchmarks.ExpectedReductionPercentage);
    }

    [Fact]
    public async Task PostgreSqlIntegration_Migrations_Constraints_RestrictDeletes_Audit_AndIdempotentSeed()
    {
        var pgConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        if (string.IsNullOrWhiteSpace(pgConn))
        {
            // Si se corre aislado sin PostgreSQL disponible, valida con proveedor en memoria
            var inMemOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            await using var inMemCtx = new ApplicationDbContext(inMemOptions);
            var accessor = new HttpContextAccessor();
            var audit = new AuditService(inMemCtx, new HttpActorContextResolver(accessor));
            audit.StageEvent("Pruebas", "Client", "1", "Creación");
            await inMemCtx.SaveChangesAsync();

            var savedLog = await inMemCtx.AuditLogs.FirstAsync();
            inMemCtx.AuditLogs.Remove(savedLog);
            await Assert.ThrowsAsync<InvalidOperationException>(() => inMemCtx.SaveChangesAsync());
            return;
        }

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(pgConn)
            .Options;

        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();

        var httpAccessor = new HttpContextAccessor();
        var actorResolver = new HttpActorContextResolver(httpAccessor);
        var auditService = new AuditService(db, actorResolver);
        var seeder = new DemoDataSeeder(db, auditService);

        // 1. Primera ejecución del seeder controlado
        var firstSeed = await seeder.SeedControlledDemoScenarioAsync();
        Assert.False(firstSeed.WasAlreadySeeded);
        Assert.True(firstSeed.EntitiesCreated > 0);

        // 2. Segunda ejecución: idempotente, cero duplicados
        var countClientsBefore = await db.Clients.CountAsync();
        var countAppsBefore = await db.JobApplications.CountAsync();
        var secondSeed = await seeder.SeedControlledDemoScenarioAsync();
        Assert.True(secondSeed.WasAlreadySeeded);
        Assert.Equal(0, secondSeed.EntitiesCreated);
        Assert.Equal(countClientsBefore, await db.Clients.CountAsync());
        Assert.Equal(countAppsBefore, await db.JobApplications.CountAsync());
        Assert.Equal(4, await db.Clients.CountAsync());
        Assert.Equal(4, await db.TeamMembers.CountAsync());
        Assert.Equal(8, await db.SelectionStages.CountAsync());
        Assert.Equal(8, await db.JobPositions.CountAsync());

        // Verificar que una vacante no permita fecha límite anterior a su fecha de apertura (CK_job_positions_target_dates)
        var hotelRef = await db.Clients.FirstAsync(c => c.ClientCode == "CLI-DEMO-001");
        db.JobPositions.Add(new JobPosition
        {
            JobCode = "VAC-INVALID-DATES",
            ClientId = hotelRef.Id,
            Title = "Vacante Fechas Inválidas",
            Description = "Prueba restricción de fechas",
            Requirements = "Prueba",
            ResponsibleName = "QA",
            Priority = JobPositionPriorities.Alta,
            OpenedAtUtc = new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc),
            TargetFillDateUtc = new DateTime(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc)
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // 3. Verificar que un mismo candidato participa en múltiples vacantes distintas con historiales propios
        var sofia = await db.Candidates
            .Include(c => c.Applications)
                .ThenInclude(a => a.Histories)
            .FirstAsync(c => c.CandidateCode == "CAN-DEMO-001");

        Assert.Equal(2, sofia.Applications.Count);
        Assert.All(sofia.Applications, app => Assert.NotEmpty(app.Histories));

        // 4. Verificar índice único compuesto: el mismo candidato NO puede postular dos veces a la misma vacante
        var firstVacancyId = sofia.Applications.First().JobPositionId;
        db.JobApplications.Add(new JobApplication
        {
            CandidateId = sofia.Id,
            JobPositionId = firstVacancyId,
            Status = JobApplicationStatuses.Postulado
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // 5. Verificar DeleteBehavior.Restrict: NO se permite borrado en cascada de un cliente con registros históricos
        var hotel = await db.Clients.FirstAsync(c => c.ClientCode == "CLI-DEMO-001");
        db.Clients.Remove(hotel);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // 6. Verificar Check Constraint PostgreSQL: moneda inválida rechazada a nivel motor relacional
        var recCatalog = await db.ServiceCatalogItems.FirstAsync(s => s.Code == "REC-SEL");
        db.CommercialOpportunities.Add(new CommercialOpportunity
        {
            OpportunityCode = "OPP-INVALID-CURR",
            ClientId = hotel.Id,
            ServiceCatalogItemId = recCatalog.Id,
            Title = "Prueba Moneda Inválida",
            Currency = "EUR",
            EstimatedAmount = 1000m,
            ExpectedCloseDateUtc = DateTime.UtcNow.AddDays(5),
            ResponsibleName = "QA"
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // 7. Verificar inmutabilidad de AuditLogs y atomicidad transaccional en rollback
        var auditCountBeforeRollback = await db.AuditLogs.CountAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await auditService.ExecuteTransactionalAsync<bool>(
                async () =>
                {
                    db.Clients.Add(new Client
                    {
                        ClientCode = "CLI-ROLLBACK-999",
                        Name = "Cliente Rollback",
                        TaxId = "3-101-ROLLBACK",
                        Industry = "Tecnología"
                    });
                    await db.SaveChangesAsync();
                    throw new InvalidOperationException("Fallo simulado para comprobar rollback transaccional.");
                },
                module: "CRM",
                entityName: "Client",
                action: "Intento Fallido");
        });
        db.ChangeTracker.Clear();

        Assert.False(await db.Clients.AnyAsync(c => c.ClientCode == "CLI-ROLLBACK-999"));
        Assert.Equal(auditCountBeforeRollback, await db.AuditLogs.CountAsync());

        // Limpiar base de datos temporal de pruebas
        await db.Database.EnsureDeletedAsync();
    }
}
