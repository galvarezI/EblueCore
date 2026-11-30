using System.ComponentModel.DataAnnotations;

namespace EblueWorkPlan.Models.ViewModels
{
    public class ProjectDetailsVM
    {

        public string ProjectId { get; set; }
        public string comment { get; set; }

        [Display(Name = "User Role")]
        public string userRole { get; set; }


    }
}
