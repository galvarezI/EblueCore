using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EblueWorkPlan.Models;

public partial class Locationn
{
    public int LocationId { get; set; }

    [Display(Name ="Location")]
    public string LocationName { get; set; }

    public int? LocationOldId { get; set; }

    public string FundsVar { get; set; }

    public virtual ICollection<FieldWork> FieldWorks { get; set; } = new List<FieldWork>();

    public virtual ICollection<Fund> Funds { get; set; } = new List<Fund>();

    public virtual ICollection<OtherPersonel> OtherPersonels { get; set; } = new List<OtherPersonel>();

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
