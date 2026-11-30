using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EblueWorkPlan.Models;

public partial class SciProject
{
    public int SciId { get; set; }

    [Display(Name = "Investigators")]

    public int RosterId { get; set; }

    public int Roles { get; set; }

    public decimal? Credits { get; set; }

    public decimal? Tr { get; set; }

    public decimal? Ca { get; set; }

    public decimal? Ah { get; set; }

    public bool? AdHonorem { get; set; }

    public int? ProjectId { get; set; }

    public int? ThesisProjectId { get; set; }

    public int? SciRolesId { get; set; }

    public virtual Project Project { get; set; }

    [Display(Name = " Investigator")]

    public virtual Roster Roster { get; set; }

    public virtual SciRole SciRoles { get; set; }

    public virtual ThesisProject ThesisProject { get; set; }
}
