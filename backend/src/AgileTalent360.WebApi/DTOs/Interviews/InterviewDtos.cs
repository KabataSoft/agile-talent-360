using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.DTOs.Interviews;

public sealed class InterviewBriefSummaryDto
{
    public long Id { get; init; }
    public long JobApplicationId { get; init; }
    public int RoundNumber { get; init; }
    public string InterviewType { get; init; } = string.Empty;
    public string ScheduledAtCostaRica { get; init; } = string.Empty;
    public string? CompletedAtCostaRica { get; init; }
    public string InterviewerName { get; init; } = string.Empty;
    public string Modality { get; init; } = InterviewModalities.Virtual;
    public string ModalityDisplayName { get; init; } = string.Empty;
    public string? ModalityOrLocation { get; init; }
    public string Status { get; init; } = string.Empty;
    public string StatusDisplayName { get; init; } = string.Empty;
    public string? ResultOutcome { get; init; }
    public string? ResultOutcomeDisplayName { get; init; }
    public string? FeedbackSummary { get; init; }
    public bool IsPendingExecution { get; init; }
    public bool IsOverduePending { get; init; }
    public bool IsNoShow { get; init; }
    public bool HasTemporalAnomaly { get; init; }
    public string? TemporalAnomalySummary { get; init; }
}

public sealed class EligibleApplicationOptionDto
{
    public long ApplicationId { get; init; }
    public string ApplicationStatus { get; init; } = string.Empty;
    public string ApplicationStageName { get; init; } = string.Empty;
    public int StageProgressPercentage { get; init; }

    public long JobPositionId { get; init; }
    public string JobCode { get; init; } = string.Empty;
    public string JobTitle { get; init; } = string.Empty;
    public string JobLocation { get; init; } = string.Empty;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;

    public long CandidateId { get; init; }
    public string CandidateCode { get; init; } = string.Empty;
    public string CandidateFullName { get; init; } = string.Empty;
    public string? CandidateHeadline { get; init; }

    public int ExistingInterviewsCount { get; init; }
    public int SuggestedNextRoundNumber { get; init; }
    public long? SuggestedInterviewerTeamMemberId { get; init; }
    public string? SuggestedInterviewerName { get; init; }
}

public sealed class InterviewFilterOptionDto
{
    public long Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
}

public sealed class InterviewerOptionDto
{
    public long? TeamMemberId { get; init; }
    public string? MemberCode { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string RoleTitle { get; init; } = string.Empty;
    public bool IsActiveTeamMember { get; init; }
}

public sealed class InterviewCatalogCodeLabelDto
{
    public string Code { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
}

public sealed class InterviewFormCatalogsDto
{
    public IReadOnlyList<EligibleApplicationOptionDto> EligibleApplications { get; init; } = Array.Empty<EligibleApplicationOptionDto>();
    public IReadOnlyList<InterviewFilterOptionDto> Clients { get; init; } = Array.Empty<InterviewFilterOptionDto>();
    public IReadOnlyList<InterviewFilterOptionDto> Vacancies { get; init; } = Array.Empty<InterviewFilterOptionDto>();
    public IReadOnlyList<InterviewFilterOptionDto> Candidates { get; init; } = Array.Empty<InterviewFilterOptionDto>();
    public IReadOnlyList<InterviewerOptionDto> Interviewers { get; init; } = Array.Empty<InterviewerOptionDto>();
    public IReadOnlyList<string> InterviewTypes { get; init; } = Array.Empty<string>();
    public IReadOnlyList<InterviewCatalogCodeLabelDto> Modalities { get; init; } = Array.Empty<InterviewCatalogCodeLabelDto>();
    public IReadOnlyList<InterviewCatalogCodeLabelDto> Statuses { get; init; } = Array.Empty<InterviewCatalogCodeLabelDto>();
    public IReadOnlyList<InterviewCatalogCodeLabelDto> CompletionOutcomes { get; init; } = Array.Empty<InterviewCatalogCodeLabelDto>();
    public IReadOnlyList<InterviewCatalogCodeLabelDto> CancellationTypes { get; init; } = Array.Empty<InterviewCatalogCodeLabelDto>();
}

public sealed class InterviewBpmObservedTimestampsDto
{
    public string? CurriculumFilterReachedAtCostaRica { get; init; }
    public string InterviewRegisteredAtCostaRica { get; init; } = string.Empty;
    public string ScheduledAtCostaRica { get; init; } = string.Empty;
    public string? CompletedAtCostaRica { get; init; }
    public string? LastUpdatedAtCostaRica { get; init; }
    public int? ObservedMinutesFilterToRegistration { get; init; }
    public int? ObservedMinutesRegistrationToExecution { get; init; }
    public int? ObservedMinutesFilterToExecution { get; init; }
    public int? ObservedMinutesRegistrationToScheduledSlot { get; init; }
    public int? ObservedMinutesScheduledToExecution { get; init; }
    public int RescheduleCount { get; init; }
    public bool HasAttendanceIncidence { get; init; }
    public bool HasTemporalSequenceAnomaly { get; init; }
    public bool IsExcludedFromBpmSequenceMetrics { get; init; }
    public string? TemporalAnomalyCode { get; init; }
    public string? TemporalAnomalyDetail { get; init; }
}

public sealed class InterviewListItemDto
{
    public long Id { get; init; }
    public long JobApplicationId { get; init; }
    public int RoundNumber { get; init; }
    public string InterviewType { get; init; } = string.Empty;

    public string Modality { get; init; } = InterviewModalities.Virtual;
    public string ModalityDisplayName { get; init; } = string.Empty;
    public string? LocationOrLinkDetail { get; init; }
    public string? ModalityOrLocation { get; init; }

    public long? InterviewerTeamMemberId { get; init; }
    public string InterviewerName { get; init; } = string.Empty;

    public DateTime ScheduledAtUtc { get; init; }
    public string ScheduledAtCostaRica { get; init; } = string.Empty;
    public string ScheduledDateCostaRica { get; init; } = string.Empty;
    public string ScheduledInputLocalCr { get; init; } = string.Empty;
    public string EarliestAllowedCompletionCostaRica { get; init; } = string.Empty;

    public DateTime? CompletedAtUtc { get; init; }
    public string? CompletedAtCostaRica { get; init; }

    public string Status { get; init; } = InterviewStatuses.Programada;
    public string StatusDisplayName { get; init; } = string.Empty;
    public bool IsPendingExecution { get; init; }
    public bool IsUpcoming { get; init; }
    public bool IsOverduePending { get; init; }
    public bool IsNoShow { get; init; }
    public bool IsEditable { get; init; }
    public bool HasTemporalAnomaly { get; init; }
    public bool IsExcludedFromBpmMetrics { get; init; }
    public string? TemporalAnomalyDetail { get; init; }

    public string? ResultOutcome { get; init; }
    public string? ResultOutcomeDisplayName { get; init; }
    public string? FeedbackNotes { get; init; }
    public string? ManualEvaluation { get; init; }
    public string? ReviewedCompetencies { get; init; }
    public string? SuggestedNextStep { get; init; }
    public int RescheduleCount { get; init; }
    public string? LastStatusReason { get; init; }
    public string? RecordedByCoordinator { get; init; }

    // Relaciones de la postulación, candidato, vacante y cliente
    public string ApplicationStatus { get; init; } = string.Empty;
    public string ApplicationStageName { get; init; } = string.Empty;
    public int ApplicationProgressPercentage { get; init; }

    public long CandidateId { get; init; }
    public string CandidateCode { get; init; } = string.Empty;
    public string CandidateFullName { get; init; } = string.Empty;
    public string CandidateEmail { get; init; } = string.Empty;
    public string? CandidateHeadline { get; init; }

    public long JobPositionId { get; init; }
    public string JobCode { get; init; } = string.Empty;
    public string JobTitle { get; init; } = string.Empty;
    public string JobStatus { get; init; } = string.Empty;
    public string JobStatusDisplayName { get; init; } = string.Empty;

    public long ClientId { get; init; }
    public string ClientCode { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;

    public InterviewBpmObservedTimestampsDto BpmObserved { get; init; } = null!;

    public bool IsBaselineSeed { get; init; }
    public bool IsSyntheticData { get; init; }
    public string CreatedAtCostaRica { get; init; } = string.Empty;
    public string? UpdatedAtCostaRica { get; init; }
}

public sealed class InterviewsListResponseDto
{
    public IReadOnlyList<InterviewListItemDto> Items { get; init; } = Array.Empty<InterviewListItemDto>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalFilteredCount { get; init; }
    public int TotalPages { get; init; }

    public int TotalCount { get; init; }
    public int UpcomingCount { get; init; }
    public int OverduePendingCount { get; init; }
    public int PendingTotalCount { get; init; }
    public int RescheduledCount { get; init; }
    public int CompletedCount { get; init; }
    public int BpmValidCompletedCount { get; init; }
    public int TemporalAnomalyCount { get; init; }
    public int CancelledCount { get; init; }
    public int NoShowCount { get; init; }
    public int FavorableCompletedCount { get; init; }

    public string BpmScopeNote { get; init; } = string.Empty;
}

public sealed class InterviewAuditEntryDto
{
    public long Id { get; init; }
    public string Action { get; init; } = string.Empty;
    public string PerformedBy { get; init; } = string.Empty;
    public string ActorType { get; init; } = string.Empty;
    public string? Details { get; init; }
    public string TimestampCostaRica { get; init; } = string.Empty;
    public bool IsSyntheticData { get; init; }
}

public sealed class InterviewDetailDto
{
    public InterviewListItemDto Interview { get; init; } = null!;
    public IReadOnlyList<InterviewBriefSummaryDto> ApplicationRounds { get; init; } = Array.Empty<InterviewBriefSummaryDto>();
    public IReadOnlyList<InterviewBriefSummaryDto> OtherVacancyInterviewsForCandidate { get; init; } = Array.Empty<InterviewBriefSummaryDto>();
    public IReadOnlyList<InterviewAuditEntryDto> AuditTrail { get; init; } = Array.Empty<InterviewAuditEntryDto>();
}

public sealed class ScheduleInterviewRequestDto
{
    public long JobApplicationId { get; init; }
    public int? RoundNumber { get; init; }
    public string InterviewType { get; init; } = "Entrevista Técnica y Competencias";
    public DateTime ScheduledAt { get; init; }
    public long InterviewerTeamMemberId { get; init; }
    public string Modality { get; init; } = InterviewModalities.Virtual;
    public string? LocationOrLinkDetail { get; init; }
    public string? PreparationNotes { get; init; }
    public bool IsSyntheticData { get; init; } = false;
}

public sealed class UpdateInterviewRequestDto
{
    public int RoundNumber { get; init; }
    public string InterviewType { get; init; } = string.Empty;
    public DateTime ScheduledAt { get; init; }
    public long InterviewerTeamMemberId { get; init; }
    public string Modality { get; init; } = InterviewModalities.Virtual;
    public string? LocationOrLinkDetail { get; init; }
    public string? PreparationNotes { get; init; }
}

public sealed class RescheduleInterviewRequestDto
{
    public DateTime NewScheduledAt { get; init; }
    public long? InterviewerTeamMemberId { get; init; }
    public string? Modality { get; init; }
    public string? LocationOrLinkDetail { get; init; }
    public string Reason { get; init; } = string.Empty;
}

public sealed class CancelInterviewRequestDto
{
    public string CancellationReason { get; init; } = string.Empty;
    public string? CancellationType { get; init; }
}

public sealed class RecordInterviewResultRequestDto
{
    public string ResultOutcome { get; init; } = InterviewOutcomes.Favorable;
    public DateTime? CompletedAt { get; init; }
    public long? RecordedByTeamMemberId { get; init; }
    public string FeedbackNotes { get; init; } = string.Empty;
    public string? ManualEvaluation { get; init; }
    public string? ReviewedCompetencies { get; init; }
    public string? SuggestedNextStep { get; init; }
}
