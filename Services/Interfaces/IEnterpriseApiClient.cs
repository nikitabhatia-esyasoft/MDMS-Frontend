using MDMS.Web.ViewModels.Enterprise;

namespace MDMS.Web.Services.Interfaces;

public interface IEnterpriseApiClient
{
    Task<EnterpriseDashboardViewModel?> GetDashboardAsync();
}
