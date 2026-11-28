using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AgileTalent360.WebApi.Common;

namespace AgileTalent360.WebApi.Models;

/// <summary>
/// Referencia separada para los indicadores académicos de BPM del Taller 2.
/// Estríctamente aislada de los indicadores operativos reales del sistema.
/// </summary>
[Table("bpm_benchmark_references")]
public class BpmBenchmarkReference
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string BenchmarkCode { get; set; } = AcademicBpmBenchmarks.ReclutamientoBenchmarkCode;

    [Required]
    [MaxLength(200)]
    public string ProcessName { get; set; } = string.Empty;

    /// <summary>
    /// Tiempo de ciclo académico As-Is (4.985 minutos).
    /// </summary>
    public decimal AsIsMinutes { get; set; } = AcademicBpmBenchmarks.AsIsMinutes;

    /// <summary>
    /// Tiempo de ciclo académico To-Be estimado (3.315 minutos).
    /// </summary>
    public decimal ToBeEstimatedMinutes { get; set; } = AcademicBpmBenchmarks.ToBeEstimatedMinutes;

    /// <summary>
    /// Reducción porcentual prevista (33,5 %).
    /// </summary>
    public decimal ExpectedReductionPercentage { get; set; } = AcademicBpmBenchmarks.ExpectedReductionPercentage;

    [MaxLength(1000)]
    public string? MethodologyNotes { get; set; }

    /// <summary>
    /// Garantiza que este registro es únicamente una referencia académica y nunca un KPI operativo en vivo.
    /// </summary>
    public bool IsAcademicReferenceOnly { get; set; } = true;

    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
}
