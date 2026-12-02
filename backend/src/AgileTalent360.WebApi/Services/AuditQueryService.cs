using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Audit;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Services;

public interface IAuditQueryService
{
    Task<AuditLogListResponseDto> QueryAsync(
        AuditQueryParametersDto query,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Servicio exclusivamente de lectura sobre audit_logs para la consola de Auditoría.
/// No expone operaciones de edición o eliminación: los registros de auditoría son inmutables.
/// </summary>
public sealed class AuditQueryService : IAuditQueryService
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 200;

    private readonly ApplicationDbContext _dbContext;

    public AuditQueryService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AuditLogListResponseDto> QueryAsync(
        AuditQueryParametersDto query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize <= 0 ? DefaultPageSize : Math.Min(query.PageSize, MaxPageSize);

        var baseQuery = _dbContext.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Module))
        {
            var module = query.Module.Trim();
            baseQuery = baseQuery.Where(l => l.Module == module);
        }

        if (!string.IsNullOrWhiteSpace(query.EntityName))
        {
            var entityName = query.EntityName.Trim();
            baseQuery = baseQuery.Where(l => l.EntityName == entityName);
        }

        if (!string.IsNullOrWhiteSpace(query.EntityId))
        {
            var entityId = query.EntityId.Trim();
            baseQuery = baseQuery.Where(l => l.EntityId != null && EF.Functions.ILike(l.EntityId, $"%{entityId}%"));
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            var action = query.Action.Trim();
            baseQuery = baseQuery.Where(l => l.Action == action);
        }

        if (!string.IsNullOrWhiteSpace(query.PerformedBy))
        {
            var performedBy = query.PerformedBy.Trim();
            baseQuery = baseQuery.Where(l => EF.Functions.ILike(l.PerformedBy, $"%{performedBy}%"));
        }

        if (!string.IsNullOrWhiteSpace(query.ActorType))
        {
            var actorType = query.ActorType.Trim();
            baseQuery = baseQuery.Where(l => l.ActorType == actorType);
        }

        if (!string.IsNullOrWhiteSpace(query.Result))
        {
            var result = query.Result.Trim();
            baseQuery = baseQuery.Where(l => l.Result == result);
        }

        if (query.DateFrom.HasValue)
        {
            var fromUtc = CostaRicaTimeHelper.ConvertCostaRicaInputToUtc(
                query.DateFrom.Value.ToDateTime(TimeOnly.MinValue));
            baseQuery = baseQuery.Where(l => l.Timestamp >= fromUtc);
        }

        if (query.DateTo.HasValue)
        {
            var toUtc = CostaRicaTimeHelper.ConvertCostaRicaInputToUtc(
                query.DateTo.Value.ToDateTime(TimeOnly.MaxValue));
            baseQuery = baseQuery.Where(l => l.Timestamp <= toUtc);
        }

        var totalFilteredCount = await baseQuery.CountAsync(cancellationToken);
        var totalPages = totalFilteredCount == 0 ? 0 : (int)Math.Ceiling(totalFilteredCount / (double)pageSize);

        var pagedLogs = await baseQuery
            .OrderByDescending(l => l.Timestamp)
            .ThenByDescending(l => l.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = pagedLogs.Select(l => new AuditLogEntryDto
        {
            Id = l.Id,
            Module = l.Module,
            EntityName = l.EntityName,
            EntityId = l.EntityId,
            Action = l.Action,
            ActorType = l.ActorType,
            PerformedBy = l.PerformedBy,
            Result = l.Result,
            TimestampUtc = l.Timestamp.ToString("o"),
            TimestampCostaRica = l.TimestampCostaRica,
            IpAddress = l.IpAddress,
            Details = l.Details,
            IsSyntheticData = l.IsSyntheticData,
            IsVerifiedIndividualActor = l.ActorType == "AuthenticatedUser"
        }).ToList();

        // Opciones de filtro calculadas sobre el universo completo (no solo la página actual)
        // para que la interfaz pueda ofrecer listas desplegables coherentes.
        var filterOptions = new AuditLogFilterOptionsDto
        {
            Modules = await _dbContext.AuditLogs.AsNoTracking()
                .Select(l => l.Module).Distinct().OrderBy(m => m).ToListAsync(cancellationToken),
            EntityNames = await _dbContext.AuditLogs.AsNoTracking()
                .Select(l => l.EntityName).Distinct().OrderBy(e => e).ToListAsync(cancellationToken),
            Actions = await _dbContext.AuditLogs.AsNoTracking()
                .Select(l => l.Action).Distinct().OrderBy(a => a).ToListAsync(cancellationToken),
            ActorTypes = await _dbContext.AuditLogs.AsNoTracking()
                .Select(l => l.ActorType).Distinct().OrderBy(a => a).ToListAsync(cancellationToken),
            Results = await _dbContext.AuditLogs.AsNoTracking()
                .Select(l => l.Result).Distinct().OrderBy(r => r).ToListAsync(cancellationToken)
        };

        return new AuditLogListResponseDto
        {
            Items = items,
            Pagination = new AuditLogPaginationDto
            {
                Page = page,
                PageSize = pageSize,
                TotalFilteredCount = totalFilteredCount,
                TotalPages = totalPages
            },
            FilterOptions = filterOptions
        };
    }
}
