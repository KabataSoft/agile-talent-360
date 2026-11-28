using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.Models;

namespace AgileTalent360.WebApi.Services;

public interface IAuditService
{
    AuditLog StageEvent(
        string module,
        string entityName,
        string? entityId,
        string action,
        string? details = null,
        string result = "Success",
        bool isSyntheticData = false,
        ActorDescriptor? explicitActor = null);

    Task<TResult> ExecuteTransactionalAsync<TResult>(
        Func<Task<(TResult Result, string? EntityId, string? Details)>> operation,
        string module,
        string entityName,
        string action,
        bool isSyntheticData = false,
        ActorDescriptor? explicitActor = null,
        CancellationToken cancellationToken = default);
}

public sealed class AuditService : IAuditService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IActorContextResolver _actorResolver;

    public AuditService(ApplicationDbContext dbContext, IActorContextResolver actorResolver)
    {
        _dbContext = dbContext;
        _actorResolver = actorResolver;
    }

    public AuditLog StageEvent(
        string module,
        string entityName,
        string? entityId,
        string action,
        string? details = null,
        string result = "Success",
        bool isSyntheticData = false,
        ActorDescriptor? explicitActor = null)
    {
        var actor = explicitActor ?? _actorResolver.ResolveCurrentActor();

        var entry = new AuditLog
        {
            Module = module,
            EntityName = entityName,
            EntityId = entityId,
            Action = action,
            ActorType = actor.ActorType,
            PerformedBy = actor.ActorIdentifier,
            Result = result,
            Timestamp = DateTime.UtcNow,
            IpAddress = actor.IpAddress,
            Details = details,
            IsSyntheticData = isSyntheticData
        };

        _dbContext.AuditLogs.Add(entry);
        return entry;
    }

    public async Task<TResult> ExecuteTransactionalAsync<TResult>(
        Func<Task<(TResult Result, string? EntityId, string? Details)>> operation,
        string module,
        string entityName,
        string action,
        bool isSyntheticData = false,
        ActorDescriptor? explicitActor = null,
        CancellationToken cancellationToken = default)
    {
        // Si ya existe una transacción en curso, se reutiliza; en caso contrario se inicia una nueva transacción atómica.
        if (_dbContext.Database.CurrentTransaction is not null)
        {
            var (nestedResult, nestedEntityId, nestedDetails) = await operation();
            StageEvent(module, entityName, nestedEntityId, action, nestedDetails, "Success", isSyntheticData, explicitActor);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return nestedResult;
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var (result, entityId, details) = await operation();
            StageEvent(module, entityName, entityId, action, details, "Success", isSyntheticData, explicitActor);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
