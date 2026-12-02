using MDMS.Web.ViewModels.Meter;

namespace MDMS.Web.Services.Interfaces;

public interface IMeterApiClient
{
    Task<List<MeterViewModel>> GetMetersAsync(
        string? search,
        string? status);

    Task<MeterViewModel?> GetMeterByIdAsync(int id);

    Task<bool> CreateMeterAsync(CreateMeterViewModel model);

    Task<bool> UpdateMeterAsync(int id, EditMeterViewModel model);

    Task<bool> DeleteMeterAsync(int id);
}