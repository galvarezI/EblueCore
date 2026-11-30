using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EblueWorkPlan.Models;

public partial class FundType
{
    public int FundTypeId { get; set; }

    [Display(Name = "Type of Fund")]

    public string FundTypeName { get; set; }

    public bool? IsFederal { get; set; }

    public bool? IsState { get; set; }

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
