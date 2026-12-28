namespace PreschoolApp.Services.Interfaces;

public interface IAbsenceService
{
    // Reported days from the given one on, by child.
    Task<ILookup<int, DateOnly>> GetAbsencesOfParentAsync(int parentId, DateOnly from);

    // Both return false when the parent has no such accepted child. Repeating a call changes nothing.
    Task<bool> ReportAsync(int parentId, int childId, DateOnly date);
    Task<bool> WithdrawAsync(int parentId, int childId, DateOnly date);
}
