namespace AgileTalent360.WebApi.DTOs.Audit;

/// <summary>
/// Parámetros de filtro para la consola de auditoría. Todos los filtros son opcionales y combinables (AND).
/// </summary>
public sealed class AuditQueryParametersDto
{
    /// <summary>Módulo que originó el evento (ej. CRM, ERP, Reportes, Seguridad).</summary>
    public string? Module { get; init; }

    /// <summary>Nombre de la entidad afectada (ej. Client, Contract, JobApplication).</summary>
    public string? EntityName { get; init; }

    /// <summary>Código o identificador del registro afectado (búsqueda parcial).</summary>
    public string? EntityId { get; init; }

    /// <summary>Tipo de operación (ej. Create, Update, Export, LoginSuccess, LoginFailed).</summary>
    public string? Action { get; init; }

    /// <summary>Responsable/actor declarado (búsqueda parcial sobre PerformedBy).</summary>
    public string? PerformedBy { get; init; }

    /// <summary>Tipo de actor (SystemStartup, ControlledDemoSeeder, UnauthenticatedLocalOperator, DemoProtectedOperator, AuthenticatedUser).</summary>
    public string? ActorType { get; init; }

    /// <summary>Resultado de la operación (Success, Failed, Denied).</summary>
    public string? Result { get; init; }

    /// <summary>Fecha inicial (interpretada en hora de Costa Rica, inclusive) del rango a consultar.</summary>
    public DateOnly? DateFrom { get; init; }

    /// <summary>Fecha final (interpretada en hora de Costa Rica, inclusive) del rango a consultar.</summary>
    public DateOnly? DateTo { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
}

public sealed class AuditLogEntryDto
{
    public long Id { get; init; }
    public string Module { get; init; } = string.Empty;
    public string EntityName { get; init; } = string.Empty;
    public string? EntityId { get; init; }
    public string Action { get; init; } = string.Empty;
    public string ActorType { get; init; } = string.Empty;
    public string PerformedBy { get; init; } = string.Empty;
    public string Result { get; init; } = string.Empty;
    public string TimestampUtc { get; init; } = string.Empty;
    public string TimestampCostaRica { get; init; } = string.Empty;
    public string IpAddress { get; init; } = string.Empty;
    public string? Details { get; init; }
    public bool IsSyntheticData { get; init; }

    /// <summary>
    /// Indica si el actor fue identificado mediante un mecanismo verificable de sesión individual.
    /// Mientras no exista autenticación real, siempre será false para evitar atribuir acciones a personas reales.
    /// </summary>
    public bool IsVerifiedIndividualActor { get; init; }
}

public sealed class AuditLogPaginationDto
{
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalFilteredCount { get; init; }
    public int TotalPages { get; init; }
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
}

public sealed class AuditLogFilterOptionsDto
{
    public IReadOnlyList<string> Modules { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> EntityNames { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Actions { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> ActorTypes { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Results { get; init; } = Array.Empty<string>();
}

public sealed class AuditLogListResponseDto
{
    public IReadOnlyList<AuditLogEntryDto> Items { get; init; } = Array.Empty<AuditLogEntryDto>();
    public AuditLogPaginationDto Pagination { get; init; } = new();
    public AuditLogFilterOptionsDto FilterOptions { get; init; } = new();
}
