using VetKlinik.ViewModels.Dashboard;

namespace VetKlinik.Services.Interfaces;

public interface IDashboardService
{
    Task<AdminDashboardViewModel> GetAdminDashboardAsync();
    Task<VeterinerDashboardViewModel> GetVeterinerDashboardAsync(string userId);
    Task<MemberDashboardViewModel> GetMemberDashboardAsync(string userId);
}
