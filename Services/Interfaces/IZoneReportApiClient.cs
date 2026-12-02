using MDMS.Web.ViewModels.Zone;

namespace MDMS.Web.Services.Interfaces;

public interface IZoneReportApiClient
{
    Task<ZoneReportViewModel?> GetConsumptionReportAsync(DateTime startDate, DateTime endDate, int? meterId);
}
