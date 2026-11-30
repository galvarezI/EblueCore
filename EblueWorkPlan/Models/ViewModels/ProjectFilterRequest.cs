namespace EblueWorkPlan.Models.ViewModels
{
    public class ProjectFilterRequest
    {
        public string? SearchTerm { get; set; }
        public int? StatusId { get; set; }
        public int? FiscalYearId { get; set; }
        public int? DepartmentId { get; set; }
       
    }
}