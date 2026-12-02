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
                var pendingMigrations = await context.Database.GetPendingMigrationsAsync();
                if (pendingMigrations.Any())
                {
                    throw new InvalidOperationException(
                        "Hay migraciones pendientes. Su aplicacion requiere respaldo y autorizacion explicita; el arranque no modifica el esquema.");
                }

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

        if (!ValidPgRoleRegex().IsMatch(readOnlyUser))
        {
            throw new InvalidOperationException("El nombre del rol de Metabase no cumple el formato seguro esperado.");
        }

        var escapedPassword = readOnlyPassword?.Replace("'", "''", StringComparison.Ordinal) ?? "";
        var passwordConfigured = !string.IsNullOrWhiteSpace(readOnlyPassword) ? "TRUE" : "FALSE";

        var sql = $@"
DO $body$
DECLARE
    identity_table text;
    business_table record;
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname = '{readOnlyUser}') THEN
        IF NOT {passwordConfigured} THEN
            RETURN;
        END IF;
        EXECUTE format('CREATE ROLE %I WITH LOGIN PASSWORD %L NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION', '{readOnlyUser}', '{escapedPassword}');
    ELSIF {passwordConfigured} THEN
        EXECUTE format('ALTER ROLE %I WITH LOGIN PASSWORD %L NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION', '{readOnlyUser}', '{escapedPassword}');
    END IF;

    EXECUTE format('ALTER ROLE %I NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS', '{readOnlyUser}');
    EXECUTE format('GRANT CONNECT ON DATABASE %I TO %I', current_database(), '{readOnlyUser}');
    EXECUTE format('GRANT USAGE ON SCHEMA public TO %I', '{readOnlyUser}');
    EXECUTE format('REVOKE CREATE ON SCHEMA public FROM %I', '{readOnlyUser}');
    EXECUTE format('REVOKE INSERT, UPDATE, DELETE, TRUNCATE, REFERENCES, TRIGGER ON ALL TABLES IN SCHEMA public FROM %I', '{readOnlyUser}');
    FOR business_table IN
        SELECT tablename FROM pg_tables
        WHERE schemaname = 'public' AND tablename NOT LIKE 'AspNet%'
    LOOP
        EXECUTE format('GRANT SELECT ON TABLE public.%I TO %I', business_table.tablename, '{readOnlyUser}');
    END LOOP;
    FOREACH identity_table IN ARRAY ARRAY[
        'AspNetUsers', 'AspNetRoles', 'AspNetUserRoles', 'AspNetUserClaims',
        'AspNetUserLogins', 'AspNetUserTokens', 'AspNetRoleClaims']
    LOOP
        IF to_regclass(format('public.%I', identity_table)) IS NOT NULL THEN
            EXECUTE format('REVOKE ALL ON TABLE public.%I FROM PUBLIC', identity_table);
            EXECUTE format('REVOKE ALL ON TABLE public.%I FROM %I', identity_table, '{readOnlyUser}');
            IF has_table_privilege('{readOnlyUser}', format('public.%I', identity_table), 'SELECT,INSERT,UPDATE,DELETE,TRUNCATE,REFERENCES,TRIGGER') THEN
                RAISE EXCEPTION 'El rol analitico conserva privilegios heredados sobre Identity; revise sus membresias.';
            END IF;
        END IF;
    END LOOP;
    EXECUTE format('ALTER DEFAULT PRIVILEGES IN SCHEMA public REVOKE SELECT ON TABLES FROM %I', '{readOnlyUser}');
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
