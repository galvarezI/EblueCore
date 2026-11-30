using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EblueWorkPlan.Models;

public partial class FiscalYear
{
    public int FiscalYearId { get; set; }

    [Display(Name = "Fiscal Year")]

    public string FiscalYearName { get; set; }

    [Display(Name = "Fiscal Year")]

    public string FiscalYearNumber { get; set; }

    public int FiscalYearStatusId { get; set; }

    public virtual FiscalYearStatus FiscalYearStatus { get; set; }

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
