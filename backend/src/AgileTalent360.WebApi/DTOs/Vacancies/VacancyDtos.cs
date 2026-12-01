using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.DTOs.Vacancies;

public sealed class VacancyStatusDefinitionDto
{
    public string Code { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public int SequenceOrder { get; init; }
    public bool RequiresNotesOnEnter { get; init; }
    public bool IsTerminalWithoutReopen { get; init; }
}

public sealed class VacancyPriorityDefinitionDto
{
    public string Code { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public int SeverityOrder { get; init; }
}

public sealed class VacancyClientOptionDto
{
    public long Id { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Industry { get; init; } = string.Empty;
    public bool IsActive { get; init; }
}

public sealed class VacancyServiceOptionDto
{
    public long Id { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string StatusDisplayName { get; init; } = string.Empty;
    public bool EligibleForNewVacancies { get; init; }
    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public long ContractId { get; init; }
    public string ContractNumber { get; init; } = string.Empty;
    public string CatalogName { get; init; } = string.Empty;
    public long? SuggestedResponsibleTeamMemberId { get; init; }
    public string? SuggestedResponsibleName { get; init; }
}

public sealed class RecruiterWorkloadItemDto
{
    public long TeamMemberId { get; init; }
    public string MemberCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string RoleTitle { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;
    public int DraftCount { get; init; }
    public int ActiveCount { get; init; }
    public int InEvaluationCount { get; init; }
    public int OpenLoadCount { get; init; }
    public int OverdueCount { get; init; }
    public int ClosedCount { get; init; }
    public int CancelledCount { get; init; }
    public int TotalAssignedCount { get; init; }
}

public sealed class VacancyFormCatalogsDto
{
    public IReadOnlyList<VacancyClientOptionDto> Clients { get; init; } = Array.Empty<VacancyClientOptionDto>();
    public IReadOnlyList<VacancyServiceOptionDto> Services { get; init; } = Array.Empty<VacancyServiceOptionDto>();
    public IReadOnlyList<RecruiterWorkloadItemDto> Recruiters { get; init; } = Array.Empty<RecruiterWorkloadItemDto>();
    public IReadOnlyList<VacancyStatusDefinitionDto> Statuses { get; init; } = Array.Empty<VacancyStatusDefinitionDto>();
    public IReadOnlyList<VacancyPriorityDefinitionDto> Priorities { get; init; } = Array.Empty<VacancyPriorityDefinitionDto>();
    public IReadOnlyList<string> Currencies { get; init; } = new[] { CurrencyCodes.CRC, CurrencyCodes.USD };
}

public sealed class VacancyListItemDto
{
    public long Id { get; init; }
    public string JobCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Requirements { get; init; } = string.Empty;
    public string? OperationalNotes { get; init; }
    public string Location { get; init; } = string.Empty;
    public int PlazasCount { get; init; }
    public decimal? SalaryMin { get; init; }
    public decimal? SalaryMax { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;

    public string Priority { get; init; } = JobPositionPriorities.Media;
    public string PriorityDisplayName { get; init; } = string.Empty;

    public string Status { get; init; } = JobPositionStatuses.Activa;
    public string StatusDisplayName { get; init; } = string.Empty;
    public IReadOnlyList<string> AllowedNextStatuses { get; init; } = Array.Empty<string>();
    public bool IsEditable { get; init; }
    public bool CanReopen { get; init; }

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string ClientIndustry { get; init; } = string.Empty;
    public bool ClientIsActive { get; init; }

    public long? ServiceId { get; init; }
    public string? ServiceCode { get; init; }
    public string? ServiceStatus { get; init; }
    public string? ServiceStatusDisplayName { get; init; }
    public long? ContractId { get; init; }
    public string? ContractNumber { get; init; }

    public long? ResponsibleTeamMemberId { get; init; }
    public string? ResponsibleMemberCode { get; init; }
    public string ResponsibleName { get; init; } = string.Empty;
    public string? ResponsibleRoleTitle { get; init; }

    public DateTime OpenedAtUtc { get; init; }
    public string OpenedAtCostaRica { get; init; } = string.Empty;
    public string OpenedDateCostaRica { get; init; } = string.Empty;

    public DateTime? TargetFillDateUtc { get; init; }
    public string? TargetFillDateCostaRica { get; init; }
    public string? TargetDateCostaRica { get; init; }

    public DateTime? ClosedAtUtc { get; init; }
    public string? ClosedAtCostaRica { get; init; }

    public int ElapsedDays { get; init; }
    public int? RemainingDays { get; init; }
    public int OverdueDays { get; init; }
    public bool IsOverdue { get; init; }
    public bool IsDueSoon { get; init; }

    public int ApplicationsCount { get; init; }
    public int ActiveApplicationsCount { get; init; }
    public int PresentedFinalistsCount { get; init; }
    public int PendingClientDecisionsCount { get; init; }
    public int ApprovedClientDecisionsCount { get; init; }
    public int ProgressPercentage { get; init; }

    public bool IsBaselineBti29 { get; init; }
    public bool IsSyntheticData { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public string CreatedAtCostaRica { get; init; } = string.Empty;
    public string? UpdatedAtCostaRica { get; init; }
}

public sealed class VacanciesListResponseDto
{
    public IReadOnlyList<VacancyListItemDto> Items { get; init; } = Array.Empty<VacancyListItemDto>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalFilteredCount { get; init; }
    public int TotalPages { get; init; }

    public int TotalCount { get; init; }
    public int DraftCount { get; init; }
    public int ActiveCount { get; init; }
    public int InEvaluationCount { get; init; }
    public int ClosedCount { get; init; }
    public int CancelledCount { get; init; }
    public int OverdueCount { get; init; }
    public int DueSoonCount { get; init; }
    public int TotalApplicationsCount { get; init; }
    public int BaselineBti29Count { get; init; }

    public IReadOnlyList<RecruiterWorkloadItemDto> RecruiterWorkloads { get; init; } = Array.Empty<RecruiterWorkloadItemDto>();
}

public sealed class VacancyApplicationSummaryDto
{
    public long Id { get; init; }
    public long CandidateId { get; init; }
    public string CandidateCode { get; init; } = string.Empty;
    public string CandidateFullName { get; init; } = string.Empty;
    public string CandidateEmail { get; init; } = string.Empty;
    public string? CandidatePhone { get; init; }
    public string CandidateLocation { get; init; } = string.Empty;
    public string? CandidateHeadline { get; init; }
    public string? CandidateSkills { get; init; }
    public decimal? CandidateExpectedSalary { get; init; }
    public string CandidateExpectedSalaryCurrency { get; init; } = CurrencyCodes.CRC;
    public bool CandidateIsAvailable { get; init; }
    public string Status { get; init; } = string.Empty;
    public string StatusDisplayName { get; init; } = string.Empty;
    public string StageCode { get; init; } = string.Empty;
    public string StageName { get; init; } = string.Empty;
    public int StageProgressPercentage { get; init; }
    public bool IsTerminalStage { get; init; }
    public IReadOnlyList<string> AllowedNextStageCodes { get; init; } = Array.Empty<string>();
    public string ApplicationDateCostaRica { get; init; } = string.Empty;
    public int InterviewsCount { get; init; }
    public string AlignmentDecision { get; init; } = ProfileAlignmentDecisions.PendienteRevision;
    public string AlignmentDecisionDisplayName { get; init; } = string.Empty;
    public string? ReviewedByName { get; init; }
    public string? ReviewedAtDate { get; init; }
    public string? ExperienceNotes { get; init; }
    public string? SkillsEvaluation { get; init; }
    public string? DiscardReason { get; init; }
    public string? Observations { get; init; }
    public bool IsBaselineBti29 { get; init; }
    public bool IsSyntheticData { get; init; }
    public IReadOnlyList<AgileTalent360.WebApi.DTOs.Candidates.ApplicationStageHistoryItemDto> StageHistories { get; init; }
        = Array.Empty<AgileTalent360.WebApi.DTOs.Candidates.ApplicationStageHistoryItemDto>();
    public IReadOnlyList<AgileTalent360.WebApi.DTOs.Interviews.InterviewBriefSummaryDto> Interviews { get; init; }
        = Array.Empty<AgileTalent360.WebApi.DTOs.Interviews.InterviewBriefSummaryDto>();
    public AgileTalent360.WebApi.DTOs.ClientDecisions.ClientDecisionBriefSummaryDto? ClientDecision { get; init; }
}

public sealed class VacancyAuditEntryDto
{
    public long Id { get; init; }
    public string Action { get; init; } = string.Empty;
    public string PerformedBy { get; init; } = string.Empty;
    public string ActorType { get; init; } = string.Empty;
    public string Result { get; init; } = string.Empty;
    public string? Details { get; init; }
    public string TimestampCostaRica { get; init; } = string.Empty;
    public bool IsSyntheticData { get; init; }
}

public sealed class VacancyDetailDto
{
    public VacancyListItemDto Vacancy { get; init; } = null!;
    public IReadOnlyList<VacancyApplicationSummaryDto> Applications { get; init; } = Array.Empty<VacancyApplicationSummaryDto>();
    public IReadOnlyList<VacancyAuditEntryDto> AuditTrail { get; init; } = Array.Empty<VacancyAuditEntryDto>();
    public string AuditScopeNote { get; init; } = string.Empty;
}

public sealed class CreateVacancyRequestDto
{
    public string? JobCode { get; init; }
    public long ClientId { get; init; }
    public long ServiceId { get; init; }
    public long ResponsibleTeamMemberId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Requirements { get; init; } = string.Empty;
    public string? OperationalNotes { get; init; }
    public string? Location { get; init; }
    public int PlazasCount { get; init; } = 1;
    public decimal? SalaryMin { get; init; }
    public decimal? SalaryMax { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;
    public string Priority { get; init; } = JobPositionPriorities.Media;
    public string InitialStatus { get; init; } = JobPositionStatuses.Activa;
    public DateTime? OpenedAt { get; init; }
    public DateTime? TargetFillDate { get; init; }
    public bool IsSyntheticData { get; init; } = false;
}

public sealed class UpdateVacancyRequestDto
{
    public long? ServiceId { get; init; }
    public long ResponsibleTeamMemberId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Requirements { get; init; } = string.Empty;
    public string? OperationalNotes { get; init; }
    public string? Location { get; init; }
    public int PlazasCount { get; init; } = 1;
    public decimal? SalaryMin { get; init; }
    public decimal? SalaryMax { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;
    public string Priority { get; init; } = JobPositionPriorities.Media;
    public DateTime OpenedAt { get; init; }
    public DateTime? TargetFillDate { get; init; }
}

public sealed class TransitionVacancyStatusRequestDto
{
    public string TargetStatus { get; init; } = string.Empty;
    public string? Notes { get; init; }
}

public sealed class ReopenVacancyRequestDto
{
    public string ReopeningReason { get; init; } = string.Empty;
}
