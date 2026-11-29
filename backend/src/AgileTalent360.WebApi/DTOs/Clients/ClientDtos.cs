using System.ComponentModel.DataAnnotations;

namespace AgileTalent360.WebApi.DTOs.Clients;

public sealed record ClientsListResponseDto(
    IReadOnlyList<ClientListItemDto> Items,
    int TotalCount,
    int ActiveCount,
    int InactiveCount,
    int TotalContactsCount,
    IReadOnlyList<string> AvailableIndustries);

public sealed record ClientListItemDto(
    long Id,
    string ClientCode,
    string Name,
    string? LegalName,
    string TaxId,
    string Industry,
    string? Phone,
    string? Email,
    string City,
    string Country,
    bool IsActive,
    bool IsSyntheticData,
    string? PrimaryContactName,
    string? PrimaryContactEmail,
    int ContactsCount,
    int OpportunitiesCount,
    int VacanciesCount,
    DateTime CreatedAtUtc,
    string CreatedAtCostaRica);

public sealed record ClientContactDto(
    long Id,
    long ClientId,
    string FullName,
    string? JobTitle,
    string Email,
    string? Phone,
    bool IsPrimary,
    bool IsActive,
    bool IsSyntheticData,
    DateTime CreatedAtUtc,
    string CreatedAtCostaRica);

public sealed record ClientOpportunitySummaryDto(
    long Id,
    string OpportunityCode,
    string Title,
    string Stage,
    int Probability,
    decimal EstimatedAmount,
    string Currency,
    string Status,
    string ResponsibleName,
    string ExpectedCloseDateCostaRica);

public sealed record ClientContractSummaryDto(
    long Id,
    string ContractNumber,
    string Title,
    decimal AgreedAmount,
    string Currency,
    string Status,
    bool IsAccepted,
    string StartDateCostaRica);

public sealed record ClientServiceSummaryDto(
    long Id,
    string ServiceCode,
    string ServiceTypeName,
    string Description,
    string Status,
    string StartDateCostaRica,
    string StatusDisplayName = "",
    string? EndDateCostaRica = null,
    string? ResponsibleName = null,
    long? ContractId = null,
    string? ContractNumber = null,
    long? OpportunityId = null,
    string? OpportunityCode = null);

public sealed record ClientVacancySummaryDto(
    long Id,
    string JobCode,
    string Title,
    string Priority,
    string Status,
    int PlazasCount,
    string OpenedAtCostaRica);

public sealed record ClientCommercialHistoryDto(
    IReadOnlyList<ClientOpportunitySummaryDto> Opportunities,
    IReadOnlyList<ClientContractSummaryDto> Contracts,
    IReadOnlyList<ClientServiceSummaryDto> Services,
    IReadOnlyList<ClientVacancySummaryDto> JobPositions);

public sealed record ClientDetailDto(
    long Id,
    string ClientCode,
    string Name,
    string? LegalName,
    string TaxId,
    string Industry,
    string? Phone,
    string? Email,
    string? Address,
    string City,
    string Country,
    bool IsActive,
    bool IsSyntheticData,
    DateTime CreatedAtUtc,
    string CreatedAtCostaRica,
    string? UpdatedAtCostaRica,
    IReadOnlyList<ClientContactDto> Contacts,
    ClientCommercialHistoryDto CommercialHistory);

public sealed class CreateClientRequestDto
{
    [Required(ErrorMessage = "El nombre comercial de la empresa es obligatorio.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "El nombre comercial debe tener entre 2 y 200 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "La razón social no puede exceder 250 caracteres.")]
    public string? LegalName { get; set; }

    [Required(ErrorMessage = "La cédula jurídica o identificación tributaria es obligatoria.")]
    [StringLength(50, MinimumLength = 4, ErrorMessage = "La identificación tributaria debe tener entre 4 y 50 caracteres.")]
    public string TaxId { get; set; } = string.Empty;

    [Required(ErrorMessage = "La industria o sector económico es obligatorio.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "La industria debe tener entre 2 y 100 caracteres.")]
    public string Industry { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "El teléfono no puede exceder 50 caracteres.")]
    public string? Phone { get; set; }

    [StringLength(150, ErrorMessage = "El correo electrónico no puede exceder 150 caracteres.")]
    public string? Email { get; set; }

    [StringLength(300, ErrorMessage = "La dirección no puede exceder 300 caracteres.")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "La ciudad o provincia es obligatoria.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "La ciudad debe tener entre 2 y 100 caracteres.")]
    public string City { get; set; } = "San José";

    [Required(ErrorMessage = "El país es obligatorio.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "El país debe tener entre 2 y 60 caracteres.")]
    public string Country { get; set; } = "Costa Rica";

    public bool IsSyntheticData { get; set; } = true;

    public CreateClientContactRequestDto? InitialContact { get; set; }
}

public sealed class UpdateClientRequestDto
{
    [Required(ErrorMessage = "El nombre comercial de la empresa es obligatorio.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "El nombre comercial debe tener entre 2 y 200 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "La razón social no puede exceder 250 caracteres.")]
    public string? LegalName { get; set; }

    [Required(ErrorMessage = "La cédula jurídica o identificación tributaria es obligatoria.")]
    [StringLength(50, MinimumLength = 4, ErrorMessage = "La identificación tributaria debe tener entre 4 y 50 caracteres.")]
    public string TaxId { get; set; } = string.Empty;

    [Required(ErrorMessage = "La industria o sector económico es obligatorio.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "La industria debe tener entre 2 y 100 caracteres.")]
    public string Industry { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "El teléfono no puede exceder 50 caracteres.")]
    public string? Phone { get; set; }

    [StringLength(150, ErrorMessage = "El correo electrónico no puede exceder 150 caracteres.")]
    public string? Email { get; set; }

    [StringLength(300, ErrorMessage = "La dirección no puede exceder 300 caracteres.")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "La ciudad o provincia es obligatoria.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "La ciudad debe tener entre 2 y 100 caracteres.")]
    public string City { get; set; } = "San José";

    [Required(ErrorMessage = "El país es obligatorio.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "El país debe tener entre 2 y 60 caracteres.")]
    public string Country { get; set; } = "Costa Rica";
}

public sealed class UpdateClientStatusRequestDto
{
    public bool IsActive { get; set; }
}

public sealed class CreateClientContactRequestDto
{
    [Required(ErrorMessage = "El nombre completo del contacto es obligatorio.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "El nombre del contacto debe tener entre 2 y 150 caracteres.")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(120, ErrorMessage = "El cargo no puede exceder 120 caracteres.")]
    public string? JobTitle { get; set; }

    [Required(ErrorMessage = "El correo electrónico del contacto es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo electrónico del contacto no tiene un formato válido.")]
    [StringLength(150, ErrorMessage = "El correo electrónico no puede exceder 150 caracteres.")]
    public string Email { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "El teléfono no puede exceder 50 caracteres.")]
    public string? Phone { get; set; }

    public bool IsPrimary { get; set; } = false;

    public bool IsSyntheticData { get; set; } = true;
}

public sealed class UpdateClientContactRequestDto
{
    [Required(ErrorMessage = "El nombre completo del contacto es obligatorio.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "El nombre del contacto debe tener entre 2 y 150 caracteres.")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(120, ErrorMessage = "El cargo no puede exceder 120 caracteres.")]
    public string? JobTitle { get; set; }

    [Required(ErrorMessage = "El correo electrónico del contacto es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo electrónico del contacto no tiene un formato válido.")]
    [StringLength(150, ErrorMessage = "El correo electrónico no puede exceder 150 caracteres.")]
    public string Email { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "El teléfono no puede exceder 50 caracteres.")]
    public string? Phone { get; set; }

    public bool IsPrimary { get; set; } = false;

    public bool IsActive { get; set; } = true;
}
