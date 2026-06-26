namespace YourService.Models
{
    public enum Role
    {
        Client = 0,
        Master = 1,
        Manager = 2
    }

    public enum RepairStatus
    {
        New = 0,
        InDiagnostics = 1,
        InProgress = 2,
        WaitingParts = 3,
        Completed = 4,
        Issued = 5
    }
}
