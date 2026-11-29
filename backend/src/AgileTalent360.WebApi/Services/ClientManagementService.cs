using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using AgileTalent360.WebApi.Common;
using AgileTalent360.WebApi.Data;
using AgileTalent360.WebApi.DTOs.Clients;
using AgileTalent360.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AgileTalent360.WebApi.Services;

public sealed class DomainValidationException : Exception
{
    public DomainValidationException(string message) : base(message) { }
}

public sealed class DomainConflictException : Exception
{
    public DomainConflictException(string message) : base(message) { }
}

public sealed class DomainNotFoundException : Exception
{
    public DomainNotFoundException(string message) : base(message) { }
}

public interface IClientManagementService
{
    Task<ClientsListResponseDto> GetClientsAsync(
        string? search,
        string? industry,
        bool? isActive,
        CancellationToken cancellationToken = default);

    Task<ClientDetailDto> GetClientDetailAsync(long id, CancellationToken cancellationToken = default);

    Task<ClientDetailDto> CreateClientAsync(CreateClientRequestDto request, CancellationToken cancellationToken = default);

    Task<ClientDetailDto> UpdateClientAsync(long id, UpdateClientRequestDto request, CancellationToken cancellationToken = default);

    Task<ClientDetailDto> UpdateClientStatusAsync(long id, bool isActive, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClientContactDto>> GetClientContactsAsync(long clientId, CancellationToken cancellationToken = default);

    Task<ClientContactDto> CreateClientContactAsync(
        long clientId,
        CreateClientContactRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ClientContactDto> UpdateClientContactAsync(
        long clientId,
        long contactId,
        UpdateClientContactRequestDto request,
        CancellationToken cancellationToken = default);
}

public sealed partial class ClientManagementService : IClientManagementService
{
    private static readonly EmailAddressAttribute EmailValidator = new();

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex MultiWhitespaceRegex();

    private readonly ApplicationDbContext _dbContext;
    private readonly IAuditService _auditService;

    public ClientManagementService(ApplicationDbContext dbContext, IAuditService auditService)
    {
        _dbContext = dbContext;
        _auditService = auditService;
    }

    public async Task<ClientsListResponseDto> GetClientsAsync(
        string? search,
        string? industry,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var allClientsQuery = _dbContext.Clients.AsNoTracking();

        var totalCount = await allClientsQuery.CountAsync(cancellationToken);
        var activeCount = await allClientsQuery.CountAsync(c => c.IsActive, cancellationToken);
        var inactiveCount = totalCount - activeCount;
        var totalContactsCount = await _dbContext.ClientContacts.AsNoTracking().CountAsync(c => c.IsActive, cancellationToken);

        var availableIndustries = await allClientsQuery
            .Select(c => c.Industry)
            .Distinct()
            .OrderBy(i => i)
            .ToListAsync(cancellationToken);

        var filteredQuery = _dbContext.Clients
            .AsNoTracking()
            .Include(c => c.Contacts)
            .Include(c => c.Opportunities)
            .Include(c => c.JobPositions)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(industry))
        {
            var normalizedIndustry = industry.Trim();
            filteredQuery = filteredQuery.Where(c => c.Industry == normalizedIndustry);
        }

        if (isActive.HasValue)
        {
            filteredQuery = filteredQuery.Where(c => c.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            filteredQuery = filteredQuery.Where(c =>
                EF.Functions.ILike(c.Name, term) ||
                (c.LegalName != null && EF.Functions.ILike(c.LegalName, term)) ||
                EF.Functions.ILike(c.ClientCode, term) ||
                EF.Functions.ILike(c.TaxId, term) ||
                EF.Functions.ILike(c.City, term) ||
                EF.Functions.ILike(c.Industry, term) ||
                c.Contacts.Any(ct => EF.Functions.ILike(ct.FullName, term) || EF.Functions.ILike(ct.Email, term)));
        }

        var entities = await filteredQuery
            .OrderByDescending(c => c.IsActive)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var items = entities.Select(c =>
        {
            var primary = c.Contacts
                .Where(ct => ct.IsActive)
                .OrderByDescending(ct => ct.IsPrimary)
                .ThenBy(ct => ct.Id)
                .FirstOrDefault();

            return new ClientListItemDto(
                c.Id,
                c.ClientCode,
                c.Name,
                c.LegalName,
                c.TaxId,
                c.Industry,
                c.Phone,
                c.Email,
                c.City,
                c.Country,
                c.IsActive,
                c.IsSyntheticData,
                primary?.FullName,
                primary?.Email,
                c.Contacts.Count(ct => ct.IsActive),
                c.Opportunities.Count,
                c.JobPositions.Count,
                c.CreatedAtUtc,
                CostaRicaTimeHelper.FormatCostaRicaIso(c.CreatedAtUtc));
        }).ToList();

        return new ClientsListResponseDto(
            items,
            totalCount,
            activeCount,
            inactiveCount,
            totalContactsCount,
            availableIndustries);
    }

    public async Task<ClientDetailDto> GetClientDetailAsync(long id, CancellationToken cancellationToken = default)
    {
        var client = await _dbContext.Clients
            .AsNoTracking()
            .Include(c => c.Contacts)
            .Include(c => c.Opportunities)
            .Include(c => c.Contracts)
            .Include(c => c.Services)
                .ThenInclude(s => s.ServiceCatalogItem)
            .Include(c => c.Services)
                .ThenInclude(s => s.Contract)
            .Include(c => c.Services)
                .ThenInclude(s => s.Opportunity)
            .Include(c => c.JobPositions)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (client is null)
        {
            throw new DomainNotFoundException($"No se encontró la empresa cliente con identificador #{id}.");
        }

        return MapClientDetail(client);
    }

    public async Task<ClientDetailDto> CreateClientAsync(
        CreateClientRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var cleanName = CollapseSpaces(request.Name);
        var cleanLegalName = NullIfWhiteSpace(request.LegalName);
        var cleanTaxId = NormalizeTaxId(request.TaxId);
        var cleanIndustry = CollapseSpaces(request.Industry);
        var cleanPhone = NullIfWhiteSpace(request.Phone);
        var cleanEmail = NormalizeOptionalEmail(request.Email);
        var cleanAddress = NullIfWhiteSpace(request.Address);
        var cleanCity = CollapseSpaces(request.City);
        var cleanCountry = CollapseSpaces(request.Country);

        ValidateMandatoryClientFields(cleanName, cleanTaxId, cleanIndustry, cleanCity, cleanCountry);

        await EnsureNoEvidentClientDuplicateAsync(cleanName, cleanTaxId, excludeClientId: null, cancellationToken);

        string? cleanInitialContactName = null;
        string? cleanInitialContactEmail = null;
        if (request.InitialContact is not null)
        {
            cleanInitialContactName = CollapseSpaces(request.InitialContact.FullName);
            cleanInitialContactEmail = NormalizeRequiredEmail(request.InitialContact.Email, "contacto inicial");
            if (cleanInitialContactName.Length < 2)
            {
                throw new DomainValidationException("El nombre completo del contacto inicial debe tener al menos 2 caracteres.");
            }
        }

        var createdClientId = await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                var nextCode = await GenerateNextClientCodeAsync(cancellationToken);
                var nowUtc = DateTime.UtcNow;

                var client = new Client
                {
                    ClientCode = nextCode,
                    Name = cleanName,
                    LegalName = cleanLegalName,
                    TaxId = cleanTaxId,
                    Industry = cleanIndustry,
                    Phone = cleanPhone,
                    Email = cleanEmail,
                    Address = cleanAddress,
                    City = cleanCity,
                    Country = cleanCountry,
                    IsActive = true,
                    IsSyntheticData = request.IsSyntheticData,
                    CreatedAtUtc = nowUtc
                };

                _dbContext.Clients.Add(client);
                await _dbContext.SaveChangesAsync(cancellationToken);

                if (request.InitialContact is not null && cleanInitialContactName is not null && cleanInitialContactEmail is not null)
                {
                    var contact = new ClientContact
                    {
                        ClientId = client.Id,
                        FullName = cleanInitialContactName,
                        JobTitle = NullIfWhiteSpace(request.InitialContact.JobTitle),
                        Email = cleanInitialContactEmail,
                        Phone = NullIfWhiteSpace(request.InitialContact.Phone),
                        IsPrimary = true,
                        IsActive = true,
                        IsSyntheticData = request.IsSyntheticData,
                        CreatedAtUtc = nowUtc
                    };
                    _dbContext.ClientContacts.Add(contact);
                    await _dbContext.SaveChangesAsync(cancellationToken);
                }

                return (
                    Result: client.Id,
                    EntityId: client.ClientCode,
                    Details: $"Empresa cliente registrada: {client.Name} ({client.ClientCode}, industria: {client.Industry}).");
            },
            module: "CRM - Clientes",
            entityName: "Client",
            action: "Creación de Empresa Cliente",
            isSyntheticData: request.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await GetClientDetailAsync(createdClientId, cancellationToken);
    }

    public async Task<ClientDetailDto> UpdateClientAsync(
        long id,
        UpdateClientRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var cleanName = CollapseSpaces(request.Name);
        var cleanLegalName = NullIfWhiteSpace(request.LegalName);
        var cleanTaxId = NormalizeTaxId(request.TaxId);
        var cleanIndustry = CollapseSpaces(request.Industry);
        var cleanPhone = NullIfWhiteSpace(request.Phone);
        var cleanEmail = NormalizeOptionalEmail(request.Email);
        var cleanAddress = NullIfWhiteSpace(request.Address);
        var cleanCity = CollapseSpaces(request.City);
        var cleanCountry = CollapseSpaces(request.Country);

        ValidateMandatoryClientFields(cleanName, cleanTaxId, cleanIndustry, cleanCity, cleanCountry);

        var existing = await _dbContext.Clients
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la empresa cliente con identificador #{id}.");

        await EnsureNoEvidentClientDuplicateAsync(cleanName, cleanTaxId, excludeClientId: id, cancellationToken);

        await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                existing.Name = cleanName;
                existing.LegalName = cleanLegalName;
                existing.TaxId = cleanTaxId;
                existing.Industry = cleanIndustry;
                existing.Phone = cleanPhone;
                existing.Email = cleanEmail;
                existing.Address = cleanAddress;
                existing.City = cleanCity;
                existing.Country = cleanCountry;
                existing.UpdatedAtUtc = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync(cancellationToken);

                return (
                    Result: existing.Id,
                    EntityId: existing.ClientCode,
                    Details: $"Datos actualizados para empresa cliente {existing.Name} ({existing.ClientCode}).");
            },
            module: "CRM - Clientes",
            entityName: "Client",
            action: "Edición de Empresa Cliente",
            isSyntheticData: existing.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await GetClientDetailAsync(id, cancellationToken);
    }

    public async Task<ClientDetailDto> UpdateClientStatusAsync(
        long id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.Clients
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la empresa cliente con identificador #{id}.");

        var actionName = isActive ? "Reactivación de Empresa Cliente" : "Desactivación de Empresa Cliente";

        await _auditService.ExecuteTransactionalAsync<long>(
            async () =>
            {
                existing.IsActive = isActive;
                existing.UpdatedAtUtc = DateTime.UtcNow;
                await _dbContext.SaveChangesAsync(cancellationToken);

                return (
                    Result: existing.Id,
                    EntityId: existing.ClientCode,
                    Details: $"Estado de empresa {existing.Name} ({existing.ClientCode}) actualizado a {(isActive ? "Activa" : "Inactiva")}.");
            },
            module: "CRM - Clientes",
            entityName: "Client",
            action: actionName,
            isSyntheticData: existing.IsSyntheticData,
            cancellationToken: cancellationToken);

        return await GetClientDetailAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<ClientContactDto>> GetClientContactsAsync(
        long clientId,
        CancellationToken cancellationToken = default)
    {
        var exists = await _dbContext.Clients.AnyAsync(c => c.Id == clientId, cancellationToken);
        if (!exists)
        {
            throw new DomainNotFoundException($"No se encontró la empresa cliente con identificador #{clientId}.");
        }

        var contacts = await _dbContext.ClientContacts
            .AsNoTracking()
            .Where(ct => ct.ClientId == clientId)
            .OrderByDescending(ct => ct.IsActive)
            .ThenByDescending(ct => ct.IsPrimary)
            .ThenBy(ct => ct.FullName)
            .ToListAsync(cancellationToken);

        return contacts.Select(MapContactDto).ToList();
    }

    public async Task<ClientContactDto> CreateClientContactAsync(
        long clientId,
        CreateClientContactRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var client = await _dbContext.Clients
            .FirstOrDefaultAsync(c => c.Id == clientId, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la empresa cliente con identificador #{clientId}.");

        var cleanName = CollapseSpaces(request.FullName);
        if (cleanName.Length < 2)
        {
            throw new DomainValidationException("El nombre completo del contacto debe tener al menos 2 caracteres.");
        }

        var cleanEmail = NormalizeRequiredEmail(request.Email, "contacto");

        var emailExists = await _dbContext.ClientContacts
            .AnyAsync(ct => ct.ClientId == clientId && ct.Email.ToLower() == cleanEmail.ToLower(), cancellationToken);

        if (emailExists)
        {
            throw new DomainConflictException(
                $"Ya existe un contacto registrado con el correo '{cleanEmail}' en la empresa {client.Name}.");
        }

        var createdContact = await _auditService.ExecuteTransactionalAsync<ClientContact>(
            async () =>
            {
                var existingContacts = await _dbContext.ClientContacts
                    .Where(ct => ct.ClientId == clientId)
                    .ToListAsync(cancellationToken);

                var shouldBePrimary = request.IsPrimary || !existingContacts.Any(ct => ct.IsActive && ct.IsPrimary);

                if (shouldBePrimary)
                {
                    foreach (var sibling in existingContacts.Where(ct => ct.IsPrimary))
                    {
                        sibling.IsPrimary = false;
                    }
                }

                var contact = new ClientContact
                {
                    ClientId = clientId,
                    FullName = cleanName,
                    JobTitle = NullIfWhiteSpace(request.JobTitle),
                    Email = cleanEmail,
                    Phone = NullIfWhiteSpace(request.Phone),
                    IsPrimary = shouldBePrimary,
                    IsActive = true,
                    IsSyntheticData = request.IsSyntheticData || client.IsSyntheticData,
                    CreatedAtUtc = DateTime.UtcNow
                };

                _dbContext.ClientContacts.Add(contact);
                await _dbContext.SaveChangesAsync(cancellationToken);

                return (
                    Result: contact,
                    EntityId: $"{client.ClientCode}:CT-{contact.Id}",
                    Details: $"Contacto '{contact.FullName}' asociado a la empresa {client.Name} ({client.ClientCode}).");
            },
            module: "CRM - Clientes",
            entityName: "ClientContact",
            action: "Registro de Contacto de Cliente",
            isSyntheticData: request.IsSyntheticData || client.IsSyntheticData,
            cancellationToken: cancellationToken);

        return MapContactDto(createdContact);
    }

    public async Task<ClientContactDto> UpdateClientContactAsync(
        long clientId,
        long contactId,
        UpdateClientContactRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var client = await _dbContext.Clients
            .FirstOrDefaultAsync(c => c.Id == clientId, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró la empresa cliente con identificador #{clientId}.");

        var contact = await _dbContext.ClientContacts
            .FirstOrDefaultAsync(ct => ct.Id == contactId && ct.ClientId == clientId, cancellationToken)
            ?? throw new DomainNotFoundException($"No se encontró el contacto #{contactId} para la empresa {client.Name}.");

        var cleanName = CollapseSpaces(request.FullName);
        if (cleanName.Length < 2)
        {
            throw new DomainValidationException("El nombre completo del contacto debe tener al menos 2 caracteres.");
        }

        var cleanEmail = NormalizeRequiredEmail(request.Email, "contacto");

        var duplicateEmail = await _dbContext.ClientContacts
            .AnyAsync(
                ct => ct.ClientId == clientId && ct.Id != contactId && ct.Email.ToLower() == cleanEmail.ToLower(),
                cancellationToken);

        if (duplicateEmail)
        {
            throw new DomainConflictException(
                $"Otro contacto en {client.Name} ya utiliza el correo '{cleanEmail}'.");
        }

        var updated = await _auditService.ExecuteTransactionalAsync<ClientContact>(
            async () =>
            {
                if (request.IsPrimary && request.IsActive)
                {
                    var siblings = await _dbContext.ClientContacts
                        .Where(ct => ct.ClientId == clientId && ct.Id != contactId && ct.IsPrimary)
                        .ToListAsync(cancellationToken);

                    foreach (var s in siblings)
                    {
                        s.IsPrimary = false;
                    }
                }

                contact.FullName = cleanName;
                contact.JobTitle = NullIfWhiteSpace(request.JobTitle);
                contact.Email = cleanEmail;
                contact.Phone = NullIfWhiteSpace(request.Phone);
                contact.IsActive = request.IsActive;
                contact.IsPrimary = request.IsActive && request.IsPrimary;

                await _dbContext.SaveChangesAsync(cancellationToken);

                return (
                    Result: contact,
                    EntityId: $"{client.ClientCode}:CT-{contact.Id}",
                    Details: $"Contacto '{contact.FullName}' actualizado en empresa {client.Name} ({client.ClientCode}).");
            },
            module: "CRM - Clientes",
            entityName: "ClientContact",
            action: "Edición de Contacto de Cliente",
            isSyntheticData: contact.IsSyntheticData,
            cancellationToken: cancellationToken);

        return MapContactDto(updated);
    }

    private async Task EnsureNoEvidentClientDuplicateAsync(
        string cleanName,
        string cleanTaxId,
        long? excludeClientId,
        CancellationToken cancellationToken)
    {
        var lowerName = cleanName.ToLowerInvariant();
        var lowerTaxId = cleanTaxId.ToLowerInvariant();

        var query = _dbContext.Clients.AsNoTracking();
        if (excludeClientId.HasValue)
        {
            query = query.Where(c => c.Id != excludeClientId.Value);
        }

        var conflictingByTaxId = await query
            .FirstOrDefaultAsync(c => c.TaxId.ToLower() == lowerTaxId, cancellationToken);

        if (conflictingByTaxId is not null)
        {
            throw new DomainConflictException(
                $"Ya existe una empresa registrada con la identificación tributaria '{cleanTaxId}' ({conflictingByTaxId.Name}).");
        }

        var conflictingByName = await query
            .FirstOrDefaultAsync(c => c.Name.ToLower() == lowerName, cancellationToken);

        if (conflictingByName is not null)
        {
            throw new DomainConflictException(
                $"Ya existe una empresa cliente registrada con el nombre comercial '{cleanName}' ({conflictingByName.ClientCode}).");
        }
    }

    private async Task<string> GenerateNextClientCodeAsync(CancellationToken cancellationToken)
    {
        var count = await _dbContext.Clients.CountAsync(cancellationToken);
        var candidateNumber = count + 1;

        while (true)
        {
            var code = $"CLI-2026-{candidateNumber:D3}";
            var exists = await _dbContext.Clients.AnyAsync(c => c.ClientCode == code, cancellationToken);
            if (!exists)
            {
                return code;
            }
            candidateNumber++;
        }
    }

    private static void ValidateMandatoryClientFields(
        string name,
        string taxId,
        string industry,
        string city,
        string country)
    {
        if (name.Length < 2)
        {
            throw new DomainValidationException("El nombre comercial de la empresa debe contener al menos 2 caracteres.");
        }

        if (taxId.Length < 4)
        {
            throw new DomainValidationException("La identificación tributaria / cédula jurídica debe contener al menos 4 caracteres.");
        }

        if (industry.Length < 2)
        {
            throw new DomainValidationException("Debe indicar la industria o sector económico de la empresa.");
        }

        if (city.Length < 2)
        {
            throw new DomainValidationException("Debe indicar la ciudad o provincia de la empresa.");
        }

        if (country.Length < 2)
        {
            throw new DomainValidationException("Debe indicar el país de la empresa.");
        }
    }

    private static string CollapseSpaces(string? input) =>
        string.IsNullOrWhiteSpace(input)
            ? string.Empty
            : MultiWhitespaceRegex().Replace(input.Trim(), " ");

    private static string NormalizeTaxId(string? input) =>
        string.IsNullOrWhiteSpace(input)
            ? string.Empty
            : MultiWhitespaceRegex().Replace(input.Trim().ToUpperInvariant(), "");

    private static string? NullIfWhiteSpace(string? input)
    {
        var collapsed = CollapseSpaces(input);
        return string.IsNullOrEmpty(collapsed) ? null : collapsed;
    }

    private static string? NormalizeOptionalEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var trimmed = email.Trim().ToLowerInvariant();
        if (!EmailValidator.IsValid(trimmed))
        {
            throw new DomainValidationException($"El correo electrónico '{email}' no tiene un formato válido.");
        }

        return trimmed;
    }

    private static string NormalizeRequiredEmail(string? email, string contextLabel)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new DomainValidationException($"El correo electrónico del {contextLabel} es obligatorio.");
        }

        var trimmed = email.Trim().ToLowerInvariant();
        if (!EmailValidator.IsValid(trimmed))
        {
            throw new DomainValidationException($"El correo electrónico '{email}' no tiene un formato válido.");
        }

        return trimmed;
    }

    private static ClientContactDto MapContactDto(ClientContact ct) =>
        new(
            ct.Id,
            ct.ClientId,
            ct.FullName,
            ct.JobTitle,
            ct.Email,
            ct.Phone,
            ct.IsPrimary,
            ct.IsActive,
            ct.IsSyntheticData,
            ct.CreatedAtUtc,
            CostaRicaTimeHelper.FormatCostaRicaIso(ct.CreatedAtUtc));

    private static ClientDetailDto MapClientDetail(Client client)
    {
        var contacts = client.Contacts
            .OrderByDescending(ct => ct.IsActive)
            .ThenByDescending(ct => ct.IsPrimary)
            .ThenBy(ct => ct.FullName)
            .Select(MapContactDto)
            .ToList();

        var opportunities = client.Opportunities
            .OrderByDescending(o => o.CreatedAtUtc)
            .Select(o => new ClientOpportunitySummaryDto(
                o.Id,
                o.OpportunityCode,
                o.Title,
                o.Stage,
                o.Probability,
                o.EstimatedAmount,
                o.Currency,
                o.Status,
                o.ResponsibleName,
                CostaRicaTimeHelper.FormatCostaRicaIso(o.ExpectedCloseDateUtc)))
            .ToList();

        var contracts = client.Contracts
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(c => new ClientContractSummaryDto(
                c.Id,
                c.ContractNumber,
                c.Title,
                c.AgreedAmount,
                c.Currency,
                c.Status,
                c.IsAccepted,
                CostaRicaTimeHelper.FormatCostaRicaIso(c.StartDateUtc)))
            .ToList();

        var services = client.Services
            .OrderByDescending(s => s.CreatedAtUtc)
            .Select(s =>
            {
                var meta = ServiceManagementService.ParseOperationalMetadata(s);
                var respName = meta.ResponsibleName
                    ?? s.Opportunity?.ResponsibleName
                    ?? client.JobPositions.FirstOrDefault(j => j.ServiceId == s.Id)?.ResponsibleName;

                return new ClientServiceSummaryDto(
                    s.Id,
                    s.ServiceCode,
                    s.ServiceCatalogItem?.Name ?? "Reclutamiento y Selección",
                    meta.CleanDescription,
                    s.Status,
                    CostaRicaTimeHelper.FormatCostaRicaIso(s.StartDateUtc),
                    ServiceManagementService.GetStatusDisplayName(s.Status),
                    s.EndDateUtc.HasValue ? CostaRicaTimeHelper.FormatCostaRicaIso(s.EndDateUtc.Value) : null,
                    respName,
                    s.ContractId,
                    s.Contract?.ContractNumber,
                    s.OpportunityId,
                    s.Opportunity?.OpportunityCode);
            })
            .ToList();

        var vacancies = client.JobPositions
            .OrderByDescending(j => j.OpenedAtUtc)
            .Select(j => new ClientVacancySummaryDto(
                j.Id,
                j.JobCode,
                j.Title,
                j.Priority,
                j.Status,
                j.PlazasCount,
                CostaRicaTimeHelper.FormatCostaRicaIso(j.OpenedAtUtc)))
            .ToList();

        return new ClientDetailDto(
            client.Id,
            client.ClientCode,
            client.Name,
            client.LegalName,
            client.TaxId,
            client.Industry,
            client.Phone,
            client.Email,
            client.Address,
            client.City,
            client.Country,
            client.IsActive,
            client.IsSyntheticData,
            client.CreatedAtUtc,
            CostaRicaTimeHelper.FormatCostaRicaIso(client.CreatedAtUtc),
            client.UpdatedAtUtc.HasValue ? CostaRicaTimeHelper.FormatCostaRicaIso(client.UpdatedAtUtc.Value) : null,
            contacts,
            new ClientCommercialHistoryDto(opportunities, contracts, services, vacancies));
    }
}
