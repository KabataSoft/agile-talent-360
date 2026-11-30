namespace AgileTalent360.WebApi.Common;

public static class CurrencyCodes
{
    public const string CRC = "CRC";
    public const string USD = "USD";
    public const string Default = CRC;

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        CRC,
        USD
    };

    public static bool IsValid(string? code) =>
        !string.IsNullOrWhiteSpace(code) && Supported.Contains(code);
}

public static class OpportunityStages
{
    public const string Contacto = "Contacto";
    public const string ReunionNecesidades = "ReunionNecesidades";
    public const string PropuestaEnviada = "PropuestaEnviada";
    public const string Negociacion = "Negociacion";
    public const string ContratoFirmado = "ContratoFirmado";

    public static readonly IReadOnlyDictionary<string, int> Probabilities = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        { Contacto, 10 },
        { ReunionNecesidades, 30 },
        { PropuestaEnviada, 60 },
        { Negociacion, 80 },
        { ContratoFirmado, 100 }
    };

    public static bool TryGetProbability(string stage, out int probability) =>
        Probabilities.TryGetValue(stage, out probability);
}

public static class OpportunityStatuses
{
    public const string Abierta = "Abierta";
    public const string Ganada = "Ganada";
    public const string Perdida = "Perdida";
}

public static class ContractStatuses
{
    public const string Borrador = "Borrador";
    public const string PendienteAceptacion = "PendienteAceptacion";
    public const string Aceptado = "Aceptado";
    public const string Cancelado = "Cancelado";
}

public static class ServiceStatuses
{
    public const string PendienteActivacion = "PendienteActivacion";
    public const string Activo = "Activo";
    public const string EnEjecucion = "EnEjecucion";
    public const string Finalizado = "Finalizado";
    public const string Suspendido = "Suspendido";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        PendienteActivacion,
        Activo,
        EnEjecucion,
        Finalizado,
        Suspendido
    };

    public static readonly IReadOnlySet<string> EligibleForNewVacancies = new HashSet<string>(StringComparer.Ordinal)
    {
        Activo,
        EnEjecucion
    };

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) && Supported.Contains(status);

    public static bool CanReceiveVacancies(string? status) =>
        !string.IsNullOrWhiteSpace(status) && EligibleForNewVacancies.Contains(status);
}

public static class JobPositionStatuses
{
    public const string Borrador = "Borrador";
    public const string Activa = "Activa";
    public const string EnEvaluacion = "EnEvaluacion";
    public const string Cerrada = "Cerrada";
    public const string Cancelada = "Cancelada";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        Borrador,
        Activa,
        EnEvaluacion,
        Cerrada,
        Cancelada
    };

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) && Supported.Contains(status);

    public static bool IsClosedOrCancelled(string? status) =>
        status == Cerrada || status == Cancelada;
}

public static class JobPositionPriorities
{
    public const string Baja = "Baja";
    public const string Media = "Media";
    public const string Alta = "Alta";
    public const string Critica = "Critica";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        Baja,
        Media,
        Alta,
        Critica
    };

    public static bool IsValid(string? priority) =>
        !string.IsNullOrWhiteSpace(priority) && Supported.Contains(priority);
}

public static class JobApplicationStatuses
{
    public const string Postulado = "Postulado";
    public const string FiltroCurricular = "FiltroCurricular";
    public const string EnEntrevistas = "EnEntrevistas";
    public const string Referencias = "Referencias";
    public const string TernaFinal = "TernaFinal";
    public const string OfertaPresentada = "OfertaPresentada";
    public const string Contratado = "Contratado";
    public const string Descartado = "Descartado";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        Postulado,
        FiltroCurricular,
        EnEntrevistas,
        Referencias,
        TernaFinal,
        OfertaPresentada,
        Contratado,
        Descartado
    };

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) && Supported.Contains(status);

    public static bool IsTerminal(string? status) =>
        status == Contratado || status == Descartado;
}

public static class ProfileAlignmentDecisions
{
    public const string PendienteRevision = "PendienteRevision";
    public const string CumpleRequisitos = "CumpleRequisitos";
    public const string CumpleParcialmente = "CumpleParcialmente";
    public const string NoCumplePerfil = "NoCumplePerfil";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        PendienteRevision,
        CumpleRequisitos,
        CumpleParcialmente,
        NoCumplePerfil
    };

    public static bool IsValid(string? code) =>
        !string.IsNullOrWhiteSpace(code) && Supported.Contains(code);
}

public static class InterviewStatuses
{
    public const string Programada = "Programada";
    public const string Completada = "Completada";
    public const string Reprogramada = "Reprogramada";
    public const string Cancelada = "Cancelada";
}

public static class ClientDecisionStatuses
{
    public const string Pendiente = "Pendiente";
    public const string Aceptado = "Aceptado";
    public const string Rechazado = "Rechazado";
    public const string EnEspera = "EnEspera";
}

public static class AcademicBpmBenchmarks
{
    public const string ReclutamientoBenchmarkCode = "ACADEMIC-TALLER2-RECLUTAMIENTO";
    public const decimal AsIsMinutes = 4985.00m;
    public const decimal ToBeEstimatedMinutes = 3315.00m;
    public const decimal ExpectedReductionPercentage = 33.50m;
}

public static class ActorTypes
{
    public const string SystemStartup = "SystemStartup";
    public const string ControlledDemoSeeder = "ControlledDemoSeeder";
    public const string UnauthenticatedLocalOperator = "UnauthenticatedLocalOperator";
    public const string DemoProtectedOperator = "DemoProtectedOperator";
}
