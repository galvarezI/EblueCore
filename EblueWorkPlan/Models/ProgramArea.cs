using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EblueWorkPlan.Models;

public partial class ProgramArea
{
    public int ProgramAreaId { get; set; }

    [Display(Name = "Program Area")]

    public string ProgramAreaName { get; set; }

    public int? ProgramAreaOldId { get; set; }

    public int? RosterProgragmaticCoordinatorId { get; set; }

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
