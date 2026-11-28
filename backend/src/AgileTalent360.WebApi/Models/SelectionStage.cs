using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgileTalent360.WebApi.Models;

/// <summary>
/// Catálogo normalizado de etapas de selección con su orden secuencial y peso porcentual de avance.
/// Facilita el cálculo relacional directo en SQL del avance general por vacante y postulación.
/// </summary>
[Table("selection_stages")]
public class SelectionStage
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(40)]
    public string StageCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string StageName { get; set; } = string.Empty;

    public int SequenceOrder { get; set; }

    /// <summary>
    /// Porcentaje representativo de avance en el proceso (0 a 100).
    /// </summary>
    public int ProgressPercentage { get; set; }

    public bool IsActiveFunnelStage { get; set; } = true;

    public bool IsTerminalClosedStage { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<JobApplication> CurrentApplications { get; set; } = new List<JobApplication>();
    public ICollection<JobApplicationHistory> ApplicationHistories { get; set; } = new List<JobApplicationHistory>();
}
