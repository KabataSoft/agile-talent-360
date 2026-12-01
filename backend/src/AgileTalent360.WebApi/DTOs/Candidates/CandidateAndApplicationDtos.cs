using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.DTOs.Candidates;

public sealed class SelectionStageOptionDto
{
    public long Id { get; init; }
    public string StageCode { get; init; } = string.Empty;
    public string StageName { get; init; } = string.Empty;
    public int SequenceOrder { get; init; }
    public int ProgressPercentage { get; init; }
    public bool IsActiveFunnelStage { get; init; }
    public bool IsTerminalClosedStage { get; init; }
}

public sealed class AlignmentDecisionOptionDto
{
    public string Code { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Guidance { get; init; } = string.Empty;
}

public sealed class OpenVacancyOptionDto
{
    public long Id { get; init; }
    public string JobCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string StatusDisplayName { get; init; } = string.Empty;
    public string Priority { get; init; } = string.Empty;
    public string PriorityDisplayName { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public string Requirements { get; init; } = string.Empty;
    public decimal? SalaryMin { get; init; }
    public decimal? SalaryMax { get; init; }
    public string Currency { get; init; } = CurrencyCodes.CRC;
    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string? ServiceCode { get; init; }
    public string ResponsibleName { get; init; } = string.Empty;
}

public sealed class CandidateRecruiterOptionDto
{
    public long Id { get; init; }
    public string MemberCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string RoleTitle { get; init; } = string.Empty;
}

public sealed class CandidateFormCatalogsDto
{
    public IReadOnlyList<SelectionStageOptionDto> SelectionStages { get; init; } = Array.Empty<SelectionStageOptionDto>();
    public IReadOnlyList<AlignmentDecisionOptionDto> AlignmentDecisions { get; init; } = Array.Empty<AlignmentDecisionOptionDto>();
    public IReadOnlyList<OpenVacancyOptionDto> OpenVacancies { get; init; } = Array.Empty<OpenVacancyOptionDto>();
    public IReadOnlyList<CandidateRecruiterOptionDto> Recruiters { get; init; } = Array.Empty<CandidateRecruiterOptionDto>();
    public IReadOnlyList<string> Locations { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Currencies { get; init; } = new[] { CurrencyCodes.CRC, CurrencyCodes.USD };
}

public sealed class ApplicationStageHistoryItemDto
{
    public long Id { get; init; }
    public long? SelectionStageId { get; init; }
    public string StageName { get; init; } = string.Empty;
    public string? PreviousStatus { get; init; }
    public string? PreviousStatusDisplayName { get; init; }
    public string NewStatus { get; init; } = string.Empty;
    public string NewStatusDisplayName { get; init; } = string.Empty;
    public string ChangedByActor { get; init; } = string.Empty;
    public string? Notes { get; init; }
    public string ChangedAtCostaRica { get; init; } = string.Empty;
    public bool IsSyntheticData { get; init; }
}

public sealed class ApplicationItemDto
{
    public long Id { get; init; }

    public long JobPositionId { get; init; }
    public string JobCode { get; init; } = string.Empty;
    public string JobTitle { get; init; } = string.Empty;
    public string JobStatus { get; init; } = string.Empty;
    public string JobStatusDisplayName { get; init; } = string.Empty;
    public string JobPriority { get; init; } = string.Empty;
    public string JobPriorityDisplayName { get; init; } = string.Empty;
    public string JobLocation { get; init; } = string.Empty;
    public string JobRequirements { get; init; } = string.Empty;
    public decimal? JobSalaryMin { get; init; }
    public decimal? JobSalaryMax { get; init; }
    public string JobCurrency { get; init; } = CurrencyCodes.CRC;
    public string JobResponsibleName { get; init; } = string.Empty;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public long? ServiceId { get; init; }
    public string? ServiceCode { get; init; }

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

    public long? CurrentSelectionStageId { get; init; }
    public string Status { get; init; } = string.Empty;
    public string StatusDisplayName { get; init; } = string.Empty;
    public string StageCode { get; init; } = string.Empty;
    public string StageName { get; init; } = string.Empty;
    public int StageSequenceOrder { get; init; }
    public int StageProgressPercentage { get; init; }
    public bool IsTerminalStage { get; init; }
    public IReadOnlyList<string> AllowedNextStageCodes { get; init; } = Array.Empty<string>();

    public DateTime ApplicationDateUtc { get; init; }
    public string ApplicationDateCostaRica { get; init; } = string.Empty;

    // Evaluación manual verificable frente a requisitos (sin porcentajes automáticos inventados)
    public string AlignmentDecision { get; init; } = ProfileAlignmentDecisions.PendienteRevision;
    public string AlignmentDecisionDisplayName { get; init; } = string.Empty;
    public string? ReviewedByName { get; init; }
    public string? ReviewedAtDate { get; init; }
    public string? ExperienceNotes { get; init; }
    public string? SkillsEvaluation { get; init; }
    public string? Observations { get; init; }
    public string? DiscardReason { get; init; }

    public int InterviewsCount { get; init; }
    public IReadOnlyList<AgileTalent360.WebApi.DTOs.Interviews.InterviewBriefSummaryDto> Interviews { get; init; }
        = Array.Empty<AgileTalent360.WebApi.DTOs.Interviews.InterviewBriefSummaryDto>();
    public AgileTalent360.WebApi.DTOs.ClientDecisions.ClientDecisionBriefSummaryDto? ClientDecision { get; init; }
    public bool IsBaselineBti29 { get; init; }
    public bool IsSyntheticData { get; init; }
    public string? UpdatedAtCostaRica { get; init; }

    public IReadOnlyList<ApplicationStageHistoryItemDto> StageHistories { get; init; } = Array.Empty<ApplicationStageHistoryItemDto>();
}

public sealed class CandidateListItemDto
{
    public long Id { get; init; }
    public string CandidateCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public string Location { get; init; } = string.Empty;
    public string? Headline { get; init; }
    public string? Skills { get; init; }
    public IReadOnlyList<string> SkillsList { get; init; } = Array.Empty<string>();
    public string? ExperienceSummary { get; init; }
    public string? EducationSummary { get; init; }
    public decimal? ExpectedSalary { get; init; }
    public string ExpectedSalaryCurrency { get; init; } = CurrencyCodes.CRC;
    public bool IsAvailable { get; init; }
    public string AvailabilityDisplayName { get; init; } = string.Empty;

    public int TotalApplicationsCount { get; init; }
    public int ActiveApplicationsCount { get; init; }
    public int HighestProgressPercentage { get; init; }
    public string? LatestStageDisplayName { get; init; }
    public IReadOnlyList<string> AppliedJobCodes { get; init; } = Array.Empty<string>();

    public bool IsBaselineBti29 { get; init; }
    public bool IsSyntheticData { get; init; }
    public string CreatedAtCostaRica { get; init; } = string.Empty;
    public string? UpdatedAtCostaRica { get; init; }
}

public sealed class CandidatesListResponseDto
{
    public IReadOnlyList<CandidateListItemDto> Items { get; init; } = Array.Empty<CandidateListItemDto>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalFilteredCount { get; init; }
    public int TotalPages { get; init; }

    public int TotalCount { get; init; }
    public int AvailableCount { get; init; }
    public int UnavailableCount { get; init; }
    public int WithActiveProcessesCount { get; init; }
    public int ShortlistedCount { get; init; }
    public int HiredCount { get; init; }
    public int TotalApplicationsCount { get; init; }
    public int BaselineBti29Count { get; init; }
}

public sealed class CandidateAuditEntryDto
{
    public long Id { get; init; }
    public string EntityName { get; init; } = string.Empty;
    public string? EntityId { get; init; }
    public string Action { get; init; } = string.Empty;
    public string PerformedBy { get; init; } = string.Empty;
    public string ActorType { get; init; } = string.Empty;
    public string? Details { get; init; }
    public string TimestampCostaRica { get; init; } = string.Empty;
    public bool IsSyntheticData { get; init; }
}

public sealed class CandidateDetailDto
{
    public CandidateListItemDto Candidate { get; init; } = null!;
    public IReadOnlyList<ApplicationItemDto> Applications { get; init; } = Array.Empty<ApplicationItemDto>();
    public IReadOnlyList<CandidateAuditEntryDto> AuditTrail { get; init; } = Array.Empty<CandidateAuditEntryDto>();
    public string AuditScopeNote { get; init; } = string.Empty;
}

public sealed class CreateCandidateRequestDto
{
    public string? CandidateCode { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public string? Location { get; init; }
    public string? Headline { get; init; }
    public string? Skills { get; init; }
    public string? ExperienceSummary { get; init; }
    public string? EducationSummary { get; init; }
    public decimal? ExpectedSalary { get; init; }
    public string ExpectedSalaryCurrency { get; init; } = CurrencyCodes.CRC;
    public bool IsAvailable { get; init; } = true;
    public bool IsSyntheticData { get; init; } = false;
}

public sealed class UpdateCandidateRequestDto
{
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public string? Location { get; init; }
    public string? Headline { get; init; }
    public string? Skills { get; init; }
    public string? ExperienceSummary { get; init; }
    public string? EducationSummary { get; init; }
    public decimal? ExpectedSalary { get; init; }
    public string ExpectedSalaryCurrency { get; init; } = CurrencyCodes.CRC;
    public bool IsAvailable { get; init; } = true;
}

public sealed class CreateApplicationRequestDto
{
    public long JobPositionId { get; init; }
    public long CandidateId { get; init; }
    public long? ResponsibleTeamMemberId { get; init; }
    public string? ExperienceNotes { get; init; }
    public string? SkillsEvaluation { get; init; }
    public string? AlignmentDecision { get; init; }
    public string? Observations { get; init; }
    public bool IsSyntheticData { get; init; } = false;
}

public sealed class TransitionApplicationStageRequestDto
{
    public string TargetStageCode { get; init; } = string.Empty;
    public long? ResponsibleTeamMemberId { get; init; }
    public string? Notes { get; init; }
    public string? DiscardReason { get; init; }
}

public sealed class EvaluateApplicationProfileRequestDto
{
    public string AlignmentDecision { get; init; } = ProfileAlignmentDecisions.PendienteRevision;
    public long? ReviewedByTeamMemberId { get; init; }
    public string? ExperienceNotes { get; init; }
    public string? SkillsEvaluation { get; init; }
    public string? Observations { get; init; }
}
