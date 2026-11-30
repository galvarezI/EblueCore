using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EblueWorkPlan.Models;

public partial class Commodity
{
    public int CommId { get; set; }

    [Display(Name = "Commodity")]

    public string CommName { get; set; }

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
