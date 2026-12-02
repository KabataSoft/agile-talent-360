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

    /// <summary>
    /// Código virtual de filtro para entrevistas cerradas por inasistencia del candidato
    /// (persistidas como Status = 'Cancelada' y ResultOutcome = 'AusenciaCandidato', respetando CK_interviews_status).
    /// </summary>
    public const string FilterNoAsistio = "NoAsistio";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        Programada,
        Completada,
        Reprogramada,
        Cancelada
    };

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) && Supported.Contains(status);

    public static bool IsPendingExecution(string? status) =>
        status == Programada || status == Reprogramada;

    public static bool IsTerminal(string? status) =>
        status == Completada || status == Cancelada;
}

public static class InterviewModalities
{
    public const string Virtual = "Virtual";
    public const string Presencial = "Presencial";
    public const string Hibrida = "Hibrida";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        Virtual,
        Presencial,
        Hibrida
    };

    public static bool IsValid(string? code) =>
        !string.IsNullOrWhiteSpace(code) && Supported.Contains(code);
}

public static class InterviewOutcomes
{
    public const string Favorable = "Favorable";
    public const string FavorableConObservaciones = "FavorableConObservaciones";
    public const string NoFavorable = "NoFavorable";
    public const string AusenciaCandidato = "AusenciaCandidato";
    public const string CanceladaOperativamente = "CanceladaOperativamente";
    public const string CanceladaCliente = "CanceladaCliente";
    public const string CanceladaCandidato = "CanceladaCandidato";

    public static readonly IReadOnlySet<string> SupportedCompletionOutcomes = new HashSet<string>(StringComparer.Ordinal)
    {
        Favorable,
        FavorableConObservaciones,
        NoFavorable,
        AusenciaCandidato
    };

    public static bool IsValidCompletionOutcome(string? outcome) =>
        !string.IsNullOrWhiteSpace(outcome) && SupportedCompletionOutcomes.Contains(outcome);
}

public static class ClientDecisionStatuses
{
    public const string Pendiente = "Pendiente";
    public const string Aceptado = "Aceptado";
    public const string Rechazado = "Rechazado";
    public const string EnEspera = "EnEspera";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        Pendiente,
        Aceptado,
        Rechazado,
        EnEspera
    };

    public static readonly IReadOnlySet<string> DefinitiveStatuses = new HashSet<string>(StringComparer.Ordinal)
    {
        Aceptado,
        Rechazado
    };

    public static bool IsDefinitive(string? status) =>
        !string.IsNullOrWhiteSpace(status) && DefinitiveStatuses.Contains(status.Trim());
}

public static class ClientDecisionOutcomeCodes
{
    public const string Pendiente = "Pendiente";
    public const string Aceptado = "Aceptado";
    public const string Rechazado = "Rechazado";
    public const string SolicitaInformacion = "SolicitaInformacion";
    public const string SolicitaEvaluacion = "SolicitaEvaluacion";
    public const string EnEspera = "EnEspera";
    public const string CanceladoRetirado = "CanceladoRetirado";

    public static readonly IReadOnlySet<string> SupportedResponseOutcomes = new HashSet<string>(StringComparer.Ordinal)
    {
        Aceptado,
        Rechazado,
        SolicitaInformacion,
        SolicitaEvaluacion,
        EnEspera,
        CanceladoRetirado
    };

    public static bool IsValidResponseOutcome(string? outcome) =>
        !string.IsNullOrWhiteSpace(outcome) && SupportedResponseOutcomes.Contains(outcome.Trim());

    public static bool IsDefinitive(string? outcome) =>
        outcome is Aceptado or Rechazado;

    public static bool IsAdministrativelyClosed(string? outcome) =>
        outcome == CanceladoRetirado;

    public static string MapToDatabaseStatus(string outcome) => outcome switch
    {
        Pendiente => ClientDecisionStatuses.Pendiente,
        Aceptado => ClientDecisionStatuses.Aceptado,
        Rechazado => ClientDecisionStatuses.Rechazado,
        SolicitaInformacion => ClientDecisionStatuses.EnEspera,
        SolicitaEvaluacion => ClientDecisionStatuses.EnEspera,
        EnEspera => ClientDecisionStatuses.EnEspera,
        CanceladoRetirado => ClientDecisionStatuses.EnEspera,
        _ => throw new InvalidOperationException($"El resultado de decisión '{outcome}' no es compatible con el modelo.")
    };
}

public static class ClientCommunicationChannels
{
    public const string InformeEjecutivoCorreo = "InformeEjecutivoCorreo";
    public const string ReunionVirtual = "ReunionVirtual";
    public const string ReunionPresencial = "ReunionPresencial";
    public const string PortalCorporativoCliente = "PortalCorporativoCliente";
    public const string LlamadaEjecutiva = "LlamadaEjecutiva";
    public const string OficioFormal = "OficioFormal";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        InformeEjecutivoCorreo,
        ReunionVirtual,
        ReunionPresencial,
        PortalCorporativoCliente,
        LlamadaEjecutiva,
        OficioFormal
    };

    public static bool IsValid(string? channel) =>
        !string.IsNullOrWhiteSpace(channel) && Supported.Contains(channel.Trim());
}

public static class ClientFollowUpActionTypes
{
    public const string ContactoCliente = "ContactoCliente";
    public const string RecordatorioRealizado = "RecordatorioRealizado";
    public const string SolicitudInformacion = "SolicitudInformacion";
    public const string NuevaFechaCompromiso = "NuevaFechaCompromiso";
    public const string ObservacionSeguimiento = "ObservacionSeguimiento";
    public const string RespuestaRecibida = "RespuestaRecibida";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        ContactoCliente,
        RecordatorioRealizado,
        SolicitudInformacion,
        NuevaFechaCompromiso,
        ObservacionSeguimiento,
        RespuestaRecibida
    };

    public static bool IsValid(string? actionType) =>
        !string.IsNullOrWhiteSpace(actionType) && Supported.Contains(actionType.Trim());
}

public static class ClientDecisionSlaAlertStates
{
    public const string EnPlazo = "EnPlazo";
    public const string ProximoAVencer = "ProximoAVencer";
    public const string Vencido = "Vencido";
    public const string RespondidoEnPlazo = "RespondidoEnPlazo";
    public const string RespondidoFueraDePlazo = "RespondidoFueraDePlazo";
    public const string CerradoSinRespuesta = "CerradoSinRespuesta";
}

public static class AcademicBpmBenchmarks
{
    public const string ReclutamientoBenchmarkCode = "ACADEMIC-TALLER2-RECLUTAMIENTO";
    public const decimal AsIsMinutes = 4985.00m;
    public const decimal ToBeEstimatedMinutes = 3315.00m;
    public const decimal ExpectedReductionPercentage = 33.50m;

    public const decimal InterviewCoordinationAsIsMinutes = 960.00m;
    public const decimal InterviewCoordinationToBeMinutes = 240.00m;
    public const decimal ClientDecisionWaitAsIsMinutes = 1440.00m;
    public const decimal ClientDecisionWaitToBeMinutes = 480.00m;

    public const int DefaultDueSoonThresholdHours = 24;
    public const int MinDueSoonThresholdHours = 1;
    public const int MaxDueSoonThresholdHours = 168;
}

public static class ActorTypes
{
    public const string SystemStartup = "SystemStartup";
    public const string ControlledDemoSeeder = "ControlledDemoSeeder";
    public const string UnauthenticatedLocalOperator = "UnauthenticatedLocalOperator";
    public const string DemoProtectedOperator = "DemoProtectedOperator";
}

public static class ErpEntryTypes
{
    public const string Registro = "Registro";
    public const string AjusteRectificativo = "AjusteRectificativo";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        Registro,
        AjusteRectificativo
    };

    public static bool IsValid(string? entryType) =>
        !string.IsNullOrWhiteSpace(entryType) && Supported.Contains(entryType.Trim());
}

public static class RevenueEconomicStatuses
{
    public const string Registrado = "Registrado";
    public const string Facturado = "Facturado";
    public const string ParcialmenteCobrado = "ParcialmenteCobrado";
    public const string Cobrado = "Cobrado";
    public const string Anulado = "Anulado";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        Registrado,
        Facturado,
        ParcialmenteCobrado,
        Cobrado,
        Anulado
    };

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) && Supported.Contains(status.Trim());

    public static bool CountsAsRecognizedRevenue(string? status) =>
        status is Registrado or Facturado or ParcialmenteCobrado or Cobrado;

    public static bool CountsAsBilled(string? status) =>
        status is Facturado or ParcialmenteCobrado or Cobrado;
}

public static class CostNatures
{
    public const string Estimado = "Estimado";
    public const string Real = "Real";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        Estimado,
        Real
    };

    public static bool IsValid(string? nature) =>
        !string.IsNullOrWhiteSpace(nature) && Supported.Contains(nature.Trim());
}

public static class CostCategories
{
    public const string HorasReclutamiento = "HorasReclutamiento";
    public const string EvaluacionesEntrevistas = "EvaluacionesEntrevistas";
    public const string ServiciosTerceros = "ServiciosTerceros";
    public const string PublicacionesCaptacion = "PublicacionesCaptacion";
    public const string HerramientasTecnologicas = "HerramientasTecnologicas";
    public const string GastosOperativosServicio = "GastosOperativosServicio";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        HorasReclutamiento,
        EvaluacionesEntrevistas,
        ServiciosTerceros,
        PublicacionesCaptacion,
        HerramientasTecnologicas,
        GastosOperativosServicio
    };

    public static bool IsValid(string? category) =>
        !string.IsNullOrWhiteSpace(category) && Supported.Contains(category.Trim());

    public static string GetDisplayName(string? category) => category switch
    {
        HorasReclutamiento => "Horas del equipo de reclutamiento",
        EvaluacionesEntrevistas => "Evaluaciones y entrevistas",
        ServiciosTerceros => "Servicios de terceros",
        PublicacionesCaptacion => "Publicaciones y captación",
        HerramientasTecnologicas => "Herramientas tecnológicas",
        GastosOperativosServicio => "Gastos operativos del servicio",
        _ => category ?? "Sin categoría"
    };
}

public static class AuditEntities
{
    public const string ClientDecision = "ClientDecision";
    public const string ServiceRevenueEntry = "ServiceRevenueEntry";
    public const string ServiceCostEntry = "ServiceCostEntry";
}
