using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace AgileTalent360.WebApi.Security;

public static class PermissionCatalog
{
    private const string A = IdentitySecurityConfiguration.Administrator;
    private const string G = IdentitySecurityConfiguration.Management;
    private const string R = IdentitySecurityConfiguration.Recruitment;
    private const string C = IdentitySecurityConfiguration.Commercial;
    private const string U = IdentitySecurityConfiguration.Auditor;

    // Economic DTOs are deliberately unavailable to recruitment and auditors.
    public static readonly IReadOnlyDictionary<string, string[]> RoleGrants = new Dictionary<string, string[]>
    {
        ["Dashboard.Read"] = [A, G],
        ["Commercial.Read"] = [A, G, C],
        ["Commercial.Write"] = [A, C],
        ["Services.Read"] = [A, G, C],
        ["Recruitment.Read"] = [A, R],
        ["Recruitment.Write"] = [A, R],
        ["Candidates.ReadSensitive"] = [A, R],
        ["Finance.Read"] = [A, G],
        ["Finance.Write"] = [A],
        ["Reports.Read"] = [A, G, C, R],
        ["Reports.Commercial"] = [A, G, C],
        ["Reports.Recruitment"] = [A, G, R],
        ["Reports.Finance"] = [A, G],
        ["Reports.Export"] = [A, G, C, R],
        ["Audit.Read"] = [A, U],
        ["Users.Manage"] = [A]
    };

    public static bool Has(ClaimsPrincipal user, string permission) =>
        RoleGrants.TryGetValue(permission, out var roles) && roles.Any(user.IsInRole);

    public static string[] ForRoles(IEnumerable<string> roles) =>
        RoleGrants.Where(p => p.Value.Intersect(roles).Any()).Select(p => p.Key).Order().ToArray();

    public static string? ReportPermission(string? key) => key switch
    {
        "comercial" => "Reports.Commercial",
        "vacantes-reclutamiento" or "entrevistas-seleccion" or "decisiones-bpm" => "Reports.Recruitment",
        "economico-erp" => "Reports.Finance",
        _ => null
    };
}

public sealed class EndpointPermissionConvention : IApplicationModelConvention
{
    public static readonly IReadOnlyDictionary<string, string> Matrix = BuildMatrix();

    private static Dictionary<string, string> BuildMatrix()
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        void Add(string controller, string permission, params string[] actions)
        {
            foreach (var action in actions) result.Add($"{controller}.{action}", permission);
        }
        Add("Health", "Anonymous", "GetHealth");
        Add("Auth", "Anonymous", "Csrf", "Login");
        Add("Auth", "Authenticated", "Session", "Logout");
        Add("Users", "Users.Manage", "List", "Create", "ChangeRole", "ChangeActive");
        Add("Dashboard", "Dashboard.Read", "GetHomeDashboard");
        Add("Clients", "Commercial.Read", "GetClients", "GetClientDetail", "GetContacts");
        Add("Clients", "Commercial.Write", "CreateClient", "UpdateClient", "UpdateClientStatus", "CreateContact", "UpdateContact");
        Add("Opportunities", "Commercial.Read", "GetCatalogs", "GetOpportunities", "GetOpportunityDetail", "GetActivities");
        Add("Opportunities", "Commercial.Write", "CreateOpportunity", "UpdateOpportunity", "TransitionStage", "CloseLost", "CreateActivity", "UpdateActivity");
        Add("Contracts", "Commercial.Read", "GetCatalogs", "GetContracts", "GetContractDetail");
        Add("Contracts", "Commercial.Write", "CreateContract", "UpdateContract", "AcceptContract");
        Add("Services", "Services.Read", "GetCatalogs", "GetServices", "GetServiceDetail");
        Add("Services", "Commercial.Write", "RegisterOrActivateService", "UpdateServiceOperationalInfo", "TransitionServiceStatus");
        Add("Vacancies", "Recruitment.Read", "GetCatalogs", "GetVacancies", "GetVacancyDetail");
        Add("Vacancies", "Recruitment.Write", "CreateVacancy", "UpdateVacancy", "TransitionVacancyStatus", "ReopenVacancy");
        Add("Candidates", "Candidates.ReadSensitive", "GetCatalogs", "GetCandidates", "GetCandidateDetail");
        Add("Candidates", "Recruitment.Write", "CreateCandidate", "UpdateCandidate");
        Add("Applications", "Candidates.ReadSensitive", "GetApplications", "GetApplicationDetail");
        Add("Applications", "Recruitment.Write", "CreateApplication", "TransitionApplicationStage", "EvaluateApplicationProfile");
        Add("Interviews", "Candidates.ReadSensitive", "GetCatalogs", "GetInterviews", "GetInterviewDetail");
        Add("Interviews", "Recruitment.Write", "ScheduleInterview", "UpdateInterview", "RescheduleInterview", "CancelInterview", "RecordInterviewResult");
        Add("ClientDecisions", "Candidates.ReadSensitive", "GetCatalogs", "GetClientDecisions", "GetBpmSummary", "GetClientDecisionDetail");
        Add("ClientDecisions", "Recruitment.Write", "PresentFinalist", "RecordClientDecision", "UpdateDecisionDeadline", "RecordFollowUpAction");
        Add("Erp", "Finance.Read", "GetCatalogs", "GetOverview", "GetExecutiveIndicators", "GetRevenues", "GetCosts", "GetServiceEconomicDetail");
        Add("Erp", "Finance.Write", "RegisterRevenue", "UpdateRevenueStatus", "RectifyRevenue", "RegisterCost", "RectifyCost");
        Add("Reports", "Reports.Read", "GetCatalog");
        Add("Reports", "Reports.Commercial", "GetCommercialReport");
        Add("Reports", "Reports.Recruitment", "GetVacanciesRecruitmentReport", "GetInterviewsSelectionReport", "GetClientDecisionsBpmReport");
        Add("Reports", "Reports.Finance", "GetEconomicErpReport");
        Add("Reports", "Reports.Export", "ExportReportCsv");
        Add("Audit", "Audit.Read", "GetAuditLogs");
        // Legacy raw audit and demo seeding remain administrator-only.
        Add("SystemInfo", "Users.Manage", "GetInfo", "GetAuditLogs", "GetFoundationSummary", "SeedControlledDemo");
        Add("Security", "Users.Manage", "GetSecurityStatus", "VerifyWriteKey");
        return result;
    }

    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers)
        foreach (var action in controller.Actions)
        {
            var key = $"{controller.ControllerName}.{action.ActionName}";
            var permission = Matrix.GetValueOrDefault(key, "Deny.Unknown");
            foreach (var selector in action.Selectors)
            {
                if (permission == "Anonymous")
                    selector.EndpointMetadata.Add(new AllowAnonymousAttribute());
                else
                    selector.EndpointMetadata.Add(permission == "Authenticated"
                        ? new AuthorizeAttribute()
                        : new AuthorizeAttribute(permission));
            }
        }
    }
}
