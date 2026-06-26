using YourService.Models;

namespace YourService.Helpers
{
    public static class StatusHelper
    {
        public static string GetDisplayName(RepairStatus status) => status switch
        {
            RepairStatus.New => "Новый",
            RepairStatus.InDiagnostics => "Диагностика",
            RepairStatus.InProgress => "В работе",
            RepairStatus.WaitingParts => "Ожидание запчастей",
            RepairStatus.Completed => "Выполнен",
            RepairStatus.Issued => "Выдан",
            _ => status.ToString()
        };

        public static string GetBadgeClass(RepairStatus status) => status switch
        {
            RepairStatus.New => "bg-secondary",
            RepairStatus.InDiagnostics => "bg-info text-dark",
            RepairStatus.InProgress => "bg-primary",
            RepairStatus.WaitingParts => "bg-warning text-dark",
            RepairStatus.Completed => "bg-success",
            RepairStatus.Issued => "bg-dark",
            _ => "bg-secondary"
        };
    }
}
