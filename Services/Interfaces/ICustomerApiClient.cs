using MDMS.Web.ViewModels.Customer;

namespace MDMS.Web.Services.Interfaces;

public interface ICustomerApiClient
{
    Task<List<CustomerViewModel>> GetCustomersAsync(string? search);

    Task<CustomerViewModel?> GetCustomerByIdAsync(int id);
}
