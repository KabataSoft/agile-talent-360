using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.Models;

[Table("candidates")]
public class Candidate
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string CandidateCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(150)]
    public string Location { get; set; } = "San José, Costa Rica";

    [MaxLength(200)]
    public string? Headline { get; set; }

    [MaxLength(1000)]
    public string? Skills { get; set; }

    [MaxLength(2000)]
    public string? ExperienceSummary { get; set; }

    public decimal? ExpectedSalary { get; set; }

    [Required]
    [MaxLength(3)]
    public string ExpectedSalaryCurrency { get; set; } = CurrencyCodes.Default;

    public bool IsAvailable { get; set; } = true;

    public bool IsSyntheticData { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<JobApplication> Applications { get; set; } = new List<JobApplication>();
}
