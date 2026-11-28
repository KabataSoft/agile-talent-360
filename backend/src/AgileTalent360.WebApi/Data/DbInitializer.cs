using System.Text.RegularExpressions;
using AgileTalent360.WebApi.Services;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Data;

public static partial class DbInitializer
{
    [GeneratedRegex("^[a-z_][a-z0-9_]{2,30}$", RegexOptions.Compiled)]
    private static partial Regex ValidPgRoleRegex();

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

                await EnsureMetabaseReadOnlyRoleAsync(context, logger);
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
    /// Aprovisiona de forma idempotente un rol PostgreSQL de estricta solo lectura (p. ej. metabase_reader)
    /// para que herramientas gerenciales como Metabase (BTI29) consulten la base oficial sin poder modificarla.
    /// </summary>
    public static async Task EnsureMetabaseReadOnlyRoleAsync(
        ApplicationDbContext context,
        ILogger logger)
    {
        if (!context.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true)
        {
            return;
        }

        var readOnlyUser = (Environment.GetEnvironmentVariable("METABASE_READONLY_USER") ?? "metabase_reader").Trim();
        var readOnlyPassword = Environment.GetEnvironmentVariable("METABASE_READONLY_PASSWORD");

        if (string.IsNullOrWhiteSpace(readOnlyPassword))
        {
            logger.LogInformation("METABASE_READONLY_PASSWORD no definida en entorno; se omite creación automática del usuario de solo lectura.");
            return;
        }

        if (!ValidPgRoleRegex().IsMatch(readOnlyUser))
        {
            logger.LogWarning("El nombre de rol '{Role}' para Metabase no cumple el formato seguro esperado.", readOnlyUser);
            return;
        }

        var escapedPassword = readOnlyPassword.Replace("'", "''", StringComparison.Ordinal);

        var sql = $@"
DO $body$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname = '{readOnlyUser}') THEN
        EXECUTE format('CREATE ROLE %I WITH LOGIN PASSWORD %L NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION', '{readOnlyUser}', '{escapedPassword}');
    ELSE
        EXECUTE format('ALTER ROLE %I WITH LOGIN PASSWORD %L NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION', '{readOnlyUser}', '{escapedPassword}');
    END IF;

    EXECUTE format('GRANT CONNECT ON DATABASE %I TO %I', current_database(), '{readOnlyUser}');
    EXECUTE format('GRANT USAGE ON SCHEMA public TO %I', '{readOnlyUser}');
    EXECUTE format('REVOKE CREATE ON SCHEMA public FROM %I', '{readOnlyUser}');
    EXECUTE format('REVOKE INSERT, UPDATE, DELETE, TRUNCATE, REFERENCES, TRIGGER ON ALL TABLES IN SCHEMA public FROM %I', '{readOnlyUser}');
    EXECUTE format('GRANT SELECT ON ALL TABLES IN SCHEMA public TO %I', '{readOnlyUser}');
    EXECUTE format('ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT ON TABLES TO %I', '{readOnlyUser}');
    EXECUTE format('ALTER ROLE %I SET default_transaction_read_only = on', '{readOnlyUser}');
END
$body$;";

        // Ejecutamos mediante DbCommand directo para no exponer jamás contraseñas en los logs de EF Core
        var conn = context.Database.GetDbConnection();
        var wasOpen = conn.State == System.Data.ConnectionState.Open;
        if (!wasOpen)
        {
            await conn.OpenAsync();
        }

        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            if (!wasOpen)
            {
                await conn.CloseAsync();
            }
        }

        logger.LogInformation("Rol PostgreSQL de solo lectura '{Role}' verificado y restringido para consultas analíticas (Metabase).", readOnlyUser);
    }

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
