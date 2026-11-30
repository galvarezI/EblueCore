using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EblueWorkPlan.Models;

public partial class Substacion
{
    public int SubstationId { get; set; }

    [Display(Name = "Substation")]

    public string SubStationName { get; set; }

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
