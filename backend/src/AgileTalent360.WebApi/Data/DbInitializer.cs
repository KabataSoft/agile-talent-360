using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Services;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(
        ApplicationDbContext context,
        IDemoDataSeeder demoSeeder,
        ILogger logger,
        bool seedDemoScenarioOnStartup = true)
    {
        try
        {
            if (context.Database.IsRelational())
            {
                await UpgradeFromEnsureCreatedBaselineIfNeededAsync(context, logger);
                await context.Database.MigrateAsync();
                logger.LogInformation("Migraciones de Entity Framework Core aplicadas correctamente en PostgreSQL.");
            }
            else
            {
                await context.Database.EnsureCreatedAsync();
            }

            await demoSeeder.EnsureReferenceCatalogsAsync();

            if (seedDemoScenarioOnStartup)
            {
                var seedResult = await demoSeeder.SeedControlledDemoScenarioAsync();
                logger.LogInformation("Estado de datos sintéticos controlados: {Summary}", seedResult.Summary);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error crítico al inicializar o migrar la base de datos PostgreSQL.");
            throw;
        }
    }

    /// <summary>
    /// Si la base de datos proviene de la Fase 1 (creada con EnsureCreatedAsync sin __EFMigrationsHistory),
    /// respalda de forma atómica los registros previos de audit_logs, permite que EF Core aplique
    /// las migraciones formales y restaura íntegramente el historial previo sin pérdida de datos.
    /// </summary>
    private static async Task UpgradeFromEnsureCreatedBaselineIfNeededAsync(
        ApplicationDbContext context,
        ILogger logger)
    {
        if (!context.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true)
        {
            return;
        }

        var conn = context.Database.GetDbConnection();
        var wasOpen = conn.State == System.Data.ConnectionState.Open;
        if (!wasOpen)
        {
            await conn.OpenAsync();
        }

        try
        {
            bool hasMigrationsTable;
            bool hasLegacyAuditTable;

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"
                    SELECT
                        EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = '__EFMigrationsHistory'),
                        EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'audit_logs');";

                await using var reader = await cmd.ExecuteReaderAsync();
                await reader.ReadAsync();
                hasMigrationsTable = reader.GetBoolean(0);
                hasLegacyAuditTable = reader.GetBoolean(1);
            }

            if (!hasMigrationsTable && hasLegacyAuditTable)
            {
                logger.LogInformation("Detectada tabla previa de Fase 1 sin historial de migraciones. Respaldando registros para transición formal a EF Migrations...");

                await context.Database.ExecuteSqlRawAsync(@"
                    CREATE TABLE IF NOT EXISTS public._phase1_audit_backup AS SELECT * FROM public.audit_logs;
                    DROP TABLE public.audit_logs;
                ");

                await context.Database.MigrateAsync();

                await context.Database.ExecuteSqlRawAsync(@"
                    INSERT INTO public.audit_logs (
                        ""Id"", ""Module"", ""EntityName"", ""EntityId"", ""Action"",
                        ""ActorType"", ""PerformedBy"", ""Result"", ""Timestamp"",
                        ""IpAddress"", ""Details"", ""IsSyntheticData""
                    )
                    SELECT
                        ""Id"",
                        ""Module"",
                        'Phase1Legacy',
                        NULL,
                        ""Action"",
                        'SystemStartup',
                        ""PerformedBy"",
                        'Success',
                        ""Timestamp"",
                        COALESCE(""IpAddress"", '127.0.0.1'),
                        ""Details"",
                        ""IsSyntheticData""
                    FROM public._phase1_audit_backup
                    ON CONFLICT (""Id"") DO NOTHING;

                    SELECT setval(
                        pg_get_serial_sequence('public.audit_logs', 'Id'),
                        GREATEST(COALESCE((SELECT MAX(""Id"") FROM public.audit_logs), 1), 1),
                        true);

                    DROP TABLE public._phase1_audit_backup;
                ");

                logger.LogInformation("Registros históricos de Fase 1 migrados y conservados exitosamente.");
            }
        }
        finally
        {
            if (!wasOpen)
            {
                await conn.CloseAsync();
            }
        }
    }
}
