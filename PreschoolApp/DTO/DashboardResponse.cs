namespace PreschoolApp.DTO;

// Children who are neither Present nor Absent have not been marked on that day.
public record DashboardDayResponse(DateOnly Date, int Present, int Absent);

// The numbers concern the groups of the teacher, or the whole preschool for an admin.
// ChildrenInGroups are those whose attendance can be marked.
// Teachers, WithoutGroup and Applications are only for admins.
public record DashboardResponse(
    int Children, int ChildrenInGroups, int Parents, int Groups,
    int? Teachers, int? WithoutGroup, int? Applications,
    IReadOnlyList<DashboardDayResponse> Week);
