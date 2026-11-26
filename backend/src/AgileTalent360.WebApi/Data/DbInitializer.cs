using AgileTalent360.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(ApplicationDbContext context, ILogger logger)
    {
        try
        {
            // Aplica migraciones o asegura que la base de datos exista
            await context.Database.EnsureCreatedAsync();

            if (!await context.AuditLogs.AnyAsync())
            {
                logger.LogInformation("Inicializando datos sintéticos de auditoría (Fase 1)...");

                var initialLogs = new List<AuditLog>
                {
                    new()
                    {
                        Module = "Sistema",
                        Action = "Inicialización de Base de Datos",
                        PerformedBy = "admin@agiletalentpartner.cr",
                        Timestamp = DateTime.UtcNow.AddMinutes(-30),
                        IpAddress = "192.168.1.10",
                        Details = "Despliegue inicial de la arquitectura Agile Talent 360 - Fase 1.",
                        IsSyntheticData = true
                    },
                    new()
                    {
                        Module = "Autenticación",
                        Action = "Inicio de Sesión Simulado",
                        PerformedBy = "gerencia@agiletalentpartner.cr",
                        Timestamp = DateTime.UtcNow.AddMinutes(-15),
                        IpAddress = "192.168.1.15",
                        Details = "Sesión demostrativa del dashboard corporativo.",
                        IsSyntheticData = true
                    },
                    new()
                    {
                        Module = "Configuración",
                        Action = "Verificación de Salud de Servicios",
                        PerformedBy = "devops@agiletalentpartner.cr",
                        Timestamp = DateTime.UtcNow.AddMinutes(-5),
                        IpAddress = "127.0.0.1",
                        Details = "Verificación de conectividad PostgreSQL y endpoints de salud.",
                        IsSyntheticData = true
                    }
                };

                await context.AuditLogs.AddRangeAsync(initialLogs);
                await context.SaveChangesAsync();
                logger.LogInformation("Datos sintéticos inicializados exitosamente.");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al inicializar la base de datos PostgreSQL.");
        }
    }
}
