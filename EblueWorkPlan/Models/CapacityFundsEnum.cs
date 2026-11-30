using System.ComponentModel.DataAnnotations;



namespace EblueWorkPlan.Models
    {
        public enum CapacityFundsEnum
        {
            [Display(Name = "Hatch")]
            Hatch,

            [Display(Name = "Hatch Multistate")]
            HatchMultistate,

            [Display(Name = "McIntire-Stennis")]
            McIntireStennis,

            [Display(Name = "Animal Health")]
            AnimalHealth,

            //[Display(Name = "Section 1444 Extension")]
            //Section1444,

            [Display(Name = "Other Federal Funds")]
            Other
        }
    }


