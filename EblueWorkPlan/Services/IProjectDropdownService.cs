using EblueWorkPlan.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace EblueWorkPlan.Services
{
    public interface IProjectDropdownService
    {
        List<SelectListItem> GetRosters();
        List<SelectListItem> GetDepartments();
        List<SelectListItem> GetPorganizations();
        List<SelectListItem> GetCommodities();
        List<SelectListItem> GetFundTypes();
        List<SelectListItem> GetFiscalYears();
        List<SelectListItem> GetSubstations();
        List<SelectListItem> GetProgramAreas();
        List<SelectListItem> GetLocations();
        List<SelectListItem> GetSciRoles();
        List<SelectListItem> GetGradOptions();
        List<SelectListItem> GetThesisProjects();
        List<SelectListItem> GetRoles();

        List<SelectListItem> GetCapacityFunds();
        void LoadCreateDropdowns(dynamic viewBag);
        void LoadProjectListDropdowns(dynamic viewBag);
    }

    public class ProjectDropdownService : IProjectDropdownService
    {
        private readonly WorkplandbContext _context;

        public ProjectDropdownService(WorkplandbContext context)
        {
            _context = context;
        }

        public List<SelectListItem> GetRosters() =>
            _context.Rosters
            .OrderBy(r => r.RosterName)
            .Select(r => new SelectListItem
            {
                Text = r.RosterName,
                Value = r.RosterId.ToString()
            }).ToList();

        public List<SelectListItem> GetDepartments() =>
            _context.Departments
            .OrderBy(d => d.DepartmentName)
            .Select(d => new SelectListItem
            {
                Text = d.DepartmentName,
                Value = d.DepartmentId.ToString()
            }).ToList();

        public List<SelectListItem> GetPorganizations() =>
            _context.Porganizations
            .OrderBy(p => p.PorganizationName)
            .Select(p => new SelectListItem
            {
                Text = p.PorganizationName,
                Value = p.PorganizationId.ToString()
            }).ToList();

        public List<SelectListItem> GetCommodities() =>
            _context.Commodities
            .OrderBy(c => c.CommName)
            .Select(c => new SelectListItem
            {
                Text = c.CommName,
                Value = c.CommId.ToString()
            }).ToList();

        public List<SelectListItem> GetFundTypes() =>
            _context.FundTypes
            .OrderBy(f => f.FundTypeName)
            .Select(f => new SelectListItem
            {
                Text = f.FundTypeName,
                Value = f.FundTypeId.ToString()
            }).ToList();

        public List<SelectListItem> GetFiscalYears() =>
            _context.FiscalYears.Select(f => new SelectListItem
            {
                Text = f.FiscalYearName,
                Value = f.FiscalYearId.ToString()
            }).ToList();

        public List<SelectListItem> GetSubstations() =>
            _context.Substacions
            .OrderBy(s => s.SubStationName)
            .Select(s => new SelectListItem
            {
                Text = s.SubStationName,
                Value = s.SubstationId.ToString()
            })
            .ToList();

        public List<SelectListItem> GetProgramAreas() =>
            _context.ProgramAreas
            .OrderBy(p=> p.ProgramAreaName)
            .Select(p => new SelectListItem
            {
                Text = p.ProgramAreaName,
                Value = p.ProgramAreaId.ToString()
            }).ToList();

        public List<SelectListItem> GetLocations() =>
            _context.Locationns
            .OrderBy(l => l.LocationName)
            .Select(l => new SelectListItem
            {
                Text = l.LocationName,
                Value = l.LocationId.ToString()
            }).ToList();

        public List<SelectListItem> GetSciRoles() =>
            _context.SciRoles.Select(s => new SelectListItem
            {
                Text = s.SciRoleName,
                Value = s.SciRolesId.ToString()
            }).ToList();

        public List<SelectListItem> GetGradOptions() =>
            _context.GradOptions.Select(g => new SelectListItem
            {
                Text = g.GradOptionName,
                Value = g.GradoptionId.ToString()
            }).ToList();

        public List<SelectListItem> GetThesisProjects() =>
            _context.ThesisProjects.Select(t => new SelectListItem
            {
                Text = t.OptionName,
                Value = t.ThesisProjectId.ToString()
            }).ToList();

        public List<SelectListItem> GetRoles() =>
            _context.Roles.Select(r => new SelectListItem
            {
                Text = r.Rname,
                Value = r.RolesId.ToString()
            }).ToList();

        
        public List<SelectListItem> GetCapacityFunds() =>
            Enum.GetValues(typeof(CapacityFundsEnum))
                .Cast<CapacityFundsEnum>()
                .Select(e => new SelectListItem
                {
                    Text = e.GetType()
                            .GetMember(e.ToString())
                            .First()
                            .GetCustomAttribute<DisplayAttribute>()?.Name ?? e.ToString(),
                    Value = e.GetType()
                             .GetMember(e.ToString())
                             .First()
                             .GetCustomAttribute<DisplayAttribute>()?.Name ?? e.ToString()
                }).ToList();


        // ── Carga todos los ViewBag para Create ──────────────────────────────
        public void LoadCreateDropdowns(dynamic viewBag)
        {
            viewBag.rosterItems = GetRosters();
            viewBag.selectedProjectPI = GetRosters();
            viewBag.departmentItems = GetDepartments();
            viewBag.porganizationItem = GetPorganizations();
            viewBag.commodityItems = GetCommodities();
            viewBag.fundtypeItems = GetFundTypes();
            viewBag.fiscalyearItems = GetFiscalYears();
            viewBag.substationItems = GetSubstations();
            viewBag.programAreaItems = GetProgramAreas();
            viewBag.locationsItems = GetLocations();
            viewBag.capacityFundsItems = GetCapacityFunds();
        }

        // ── Carga todos los ViewBag para ProjectList / Page0 ─────────────────
        public void LoadProjectListDropdowns(dynamic viewBag)
        {
            viewBag.rosterItems = GetRosters();
            viewBag.selectedProjectPI = GetRosters();
            viewBag.substationItems = GetSubstations();
            viewBag.CommoditiesItem = GetCommodities();
            viewBag.DepartmentItem = GetDepartments();
            viewBag.FiscalYearItem = GetFiscalYears();
            viewBag.ProgramAreaItem = GetProgramAreas();
            viewBag.POrganizationItem = GetPorganizations();
            viewBag.FundTypeItem = GetFundTypes();
            viewBag.LocationItem = GetLocations();
            viewBag.capacityFundsItems = GetCapacityFunds();
        }
    }
}