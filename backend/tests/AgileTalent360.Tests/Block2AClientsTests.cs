using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Clients;
using AgileTalent360.WebApi.Security;
using AgileTalent360.WebApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace AgileTalent360.Tests;

public class Block2AClientsTests
{
    [Fact]
    public void DemoWriteKeyValidator_FailsClosedWhenUnconfigured_AndValidatesConstantTimeHeader()
    {
        var emptyConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build();
        var unconfiguredValidator = new DemoWriteKeyValidator(emptyConfig);

        var ctxNoServerKey = new DefaultHttpContext();
        ctxNoServerKey.Request.Headers[DemoWriteKeyValidator.HeaderName] = "cualquier-clave";
        Assert.Equal(DemoWriteValidationOutcome.ServerKeyNotConfigured, unconfiguredValidator.Validate(ctxNoServerKey));

        var configured = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [DemoWriteKeyValidator.ConfigKey] = "ClavePruebaSegura#2026"
            })
            .Build();
        var validator = new DemoWriteKeyValidator(configured);

        // Sin cabecera -> rechazado
        var ctxMissing = new DefaultHttpContext();
        Assert.Equal(DemoWriteValidationOutcome.MissingOrInvalidKey, validator.Validate(ctxMissing));

        // Clave incorrecta -> rechazado
        var ctxWrong = new DefaultHttpContext();
        ctxWrong.Request.Headers[DemoWriteKeyValidator.HeaderName] = "ClaveIncorrecta";
        Assert.Equal(DemoWriteValidationOutcome.MissingOrInvalidKey, validator.Validate(ctxWrong));

        // Clave válida -> autorizado y registrado en el contexto para auditoría (incluyendo tildes codificadas en cabecera HTTP)
        var ctxValid = new DefaultHttpContext();
        ctxValid.Request.Headers[DemoWriteKeyValidator.HeaderName] = "ClavePruebaSegura#2026";
        ctxValid.Request.Headers["X-Operator-Reference"] = Uri.EscapeDataString("Equipo Académico BTI33");
        Assert.Equal(DemoWriteValidationOutcome.Authorized, validator.Validate(ctxValid));

        var actorResolver = new HttpActorContextResolver(new HttpContextAccessor { HttpContext = ctxValid });
        var actor = actorResolver.ResolveCurrentActor();
        Assert.Equal(ActorTypes.DemoProtectedOperator, actor.ActorType);
        Assert.Contains("Equipo Académico BTI33", actor.ActorIdentifier);
        Assert.False(actor.IsAuthenticated);
    }

    [Fact]
    public async Task ClientManagementService_Create_Edit_Filter_DuplicateValidation_Contacts_AndAudit()
    {
        var pgConn = Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION");
        DbContextOptions<ApplicationDbContext> options;
        var usingPostgres = !string.IsNullOrWhiteSpace(pgConn);

        if (usingPostgres)
        {
            var testDbConn = pgConn!.Replace("agile_talent_360_block1_test", "agile_talent_360_block2a_test");
            options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(testDbConn)
                .Options;
        }
        else
        {
            options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
        }

        await using var db = new ApplicationDbContext(options);
        if (usingPostgres)
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        }

        var httpCtx = new DefaultHttpContext();
        httpCtx.Items["DemoWriteAuthorized"] = true;
        httpCtx.Request.Headers["X-Operator-Reference"] = "QA Bloque 2A";

        var accessor = new HttpContextAccessor { HttpContext = httpCtx };
        var auditService = new AuditService(db, new HttpActorContextResolver(accessor));
        var clientService = new ClientManagementService(db, auditService);

        // 1. Crear empresa cliente con contacto inicial principal
        var created = await clientService.CreateClientAsync(new CreateClientRequestDto
        {
            Name = "Agroindustrias del Valle",
            LegalName = "Agroindustrias del Valle Central S.A. (Ficticia)",
            TaxId = "3-101-778899-DEMO",
            Industry = "Agroindustria",
            Phone = "+506 2440-1000",
            Email = "contacto.demo@agrovalle.example",
            Address = "Zona Industrial Coyol",
            City = "Alajuela",
            Country = "Costa Rica",
            IsSyntheticData = true,
            InitialContact = new CreateClientContactRequestDto
            {
                FullName = "Patricia Solís Vega (Simulado)",
                JobTitle = "Jefa de Talento Humano",
                Email = "psolis.demo@agrovalle.example",
                Phone = "+506 8700-1122",
                IsPrimary = true,
                IsSyntheticData = true
            }
        });

        Assert.StartsWith("CLI-2026-", created.ClientCode);
        Assert.Single(created.Contacts);
        Assert.True(created.Contacts[0].IsPrimary);

        // 2. Evitar duplicados por cédula jurídica o nombre comercial
        await Assert.ThrowsAsync<DomainConflictException>(() =>
            clientService.CreateClientAsync(new CreateClientRequestDto
            {
                Name = "Otra Empresa",
                TaxId = "3-101-778899-demo",
                Industry = "Servicios",
                City = "San José",
                Country = "Costa Rica"
            }));

        await Assert.ThrowsAsync<DomainConflictException>(() =>
            clientService.CreateClientAsync(new CreateClientRequestDto
            {
                Name = "  agroindustrias   del valle ",
                TaxId = "3-101-112233-DEMO",
                Industry = "Servicios",
                City = "San José",
                Country = "Costa Rica"
            }));

        // 3. Validaciones de formato de correo e inputs obligatorios
        await Assert.ThrowsAsync<DomainValidationException>(() =>
            clientService.CreateClientAsync(new CreateClientRequestDto
            {
                Name = "Empresa Correo Inválido",
                TaxId = "3-101-445566-DEMO",
                Industry = "Tecnología",
                Email = "correo-sin-arroba",
                City = "Heredia",
                Country = "Costa Rica"
            }));

        // 4. Agregar segundo contacto como principal -> desmarca el primero automáticamente
        var secondContact = await clientService.CreateClientContactAsync(created.Id, new CreateClientContactRequestDto
        {
            FullName = "Mauricio Rojas Castro (Simulado)",
            JobTitle = "Gerente Administrativo",
            Email = "mrojas.demo@agrovalle.example",
            Phone = "+506 8700-3344",
            IsPrimary = true,
            IsSyntheticData = true
        });

        Assert.True(secondContact.IsPrimary);

        var allContacts = await clientService.GetClientContactsAsync(created.Id);
        Assert.Equal(2, allContacts.Count);
        Assert.Equal(1, allContacts.Count(c => c.IsPrimary));
        Assert.Equal("mrojas.demo@agrovalle.example", allContacts.First(c => c.IsPrimary).Email);

        // 5. Evitar contacto duplicado en la misma empresa
        await Assert.ThrowsAsync<DomainConflictException>(() =>
            clientService.CreateClientContactAsync(created.Id, new CreateClientContactRequestDto
            {
                FullName = "Duplicado",
                Email = "MROJAS.DEMO@agrovalle.example"
            }));

        // 6. Editar cliente y cambiar estado (desactivar / reactivar)
        var updated = await clientService.UpdateClientAsync(created.Id, new UpdateClientRequestDto
        {
            Name = "Agroindustrias del Valle CR",
            LegalName = "Agroindustrias del Valle Central S.A. (Ficticia)",
            TaxId = "3-101-778899-DEMO",
            Industry = "Agroindustria Exportadora",
            Phone = "+506 2440-2000",
            Email = "talento.demo@agrovalle.example",
            Address = "Parque Industrial Alajuela",
            City = "Alajuela",
            Country = "Costa Rica"
        });
        Assert.Equal("Agroindustrias del Valle CR", updated.Name);

        var deactivated = await clientService.UpdateClientStatusAsync(created.Id, false);
        Assert.False(deactivated.IsActive);

        // 7. Búsqueda y filtros
        var inactiveFilter = await clientService.GetClientsAsync("Agroindustrias", "Agroindustria Exportadora", false);
        Assert.Single(inactiveFilter.Items);

        var activeFilter = await clientService.GetClientsAsync("Agroindustrias", null, true);
        Assert.Empty(activeFilter.Items);

        // 8. Verificar bitácora de auditoría transaccional
        var auditCount = await db.AuditLogs.CountAsync(a => a.Module == "CRM - Clientes");
        Assert.True(auditCount >= 4);

        if (usingPostgres)
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
