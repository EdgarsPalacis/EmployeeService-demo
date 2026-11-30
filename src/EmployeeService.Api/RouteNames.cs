namespace EmployeeService.Api;

/// <summary>
/// The name of every operation. The same string is the route name, the link relation,
/// and the OpenAPI operationId, so links and documentation can never drift apart.
/// </summary>
public static class RouteNames
{
    public const string ListEmployees = "listEmployees";
    public const string CreateEmployee = "createEmployee";
    public const string GetEmployee = "getEmployee";
    public const string UpdateEmployee = "updateEmployee";
    public const string ListEmploymentPeriods = "listEmploymentPeriods";
    public const string RejoinEmployee = "rejoinEmployee";
    public const string LeaveEmployee = "leaveEmployee";
    public const string UndoLeave = "undoLeave";
    public const string ChangeRate = "changeRate";
    
    public const string ListTimeEntries = "listTimeEntries";
    public const string GetTimeEntry = "getTimeEntry";
    public const string ReportTime = "reportTime";
    public const string UpdateTimeEntry = "updateTimeEntry";
    public const string DeleteTimeEntry = "deleteTimeEntry";

    public const string PreviewSalary = "previewSalary";
    public const string ListEmployeeSalaryCalculations = "listEmployeeSalaryCalculations";
    public const string ListSalaryCalculations = "listSalaryCalculations";
    public const string CalculateSalary = "calculateSalary";
    public const string GetSalaryCalculation = "getSalaryCalculation";
    public const string RevokeSalaryCalculation = "revokeSalaryCalculation";
}
