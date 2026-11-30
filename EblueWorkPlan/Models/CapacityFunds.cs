using System.ComponentModel.DataAnnotations;

namespace EblueWorkPlan.Models
{
    public class CapacityFunds
    {
        [Key]
        public int CapacityFundId { get; set; }

        [Display(Name = "Capacity Fund ")]
        public string capacityFundName { get; set; }

       

        public virtual ICollection<Project> Projects { get; set; } = new List<Project>();

    }
}
