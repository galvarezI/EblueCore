using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EblueWorkPlan.Models;

public partial class Porganization
{
    public int PorganizationId { get; set; }

    [Display(Name = "Performing Organization")]

    public string PorganizationName { get; set; }

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
