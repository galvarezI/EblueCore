using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EblueWorkPlan.Models;

public partial class Roster
{
    [Column("RosterID")]
    public int RosterId { get; set; }

    public string RosterSegSoc { get; set; }

    [Display(Name = "Principal Investigator")]
    public string RosterName { get; set; }


    public string Email { get; set; }

    public int? DepartmentId { get; set; }

    public int LocationId { get; set; }

    public bool CanBePi { get; set; }

    public int? RoleId { get; set; }


    public Department? Department { get; set; }

    public Locationn? location { get; set; }

    public virtual ICollection<OtherPersonel> OtherPersonels { get; set; } = new List<OtherPersonel>();

    public virtual ICollection<Department> Departments { get; set; } = new List<Department>();

    public virtual ICollection<Locationn> Locationn { get; set; } = new List<Locationn>();

    public virtual ICollection<ProjectNote> ProjectNotes { get; set; } = new List<ProjectNote>();

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();

    public virtual ICollection<Role> Roles { get; set; } = new List<Role>();

    public virtual ICollection<SciProject> SciProjects { get; set; } = new List<SciProject>();

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
