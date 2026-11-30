using AspNetCore.Reporting;
using EblueWorkPlan.Models;
using EblueWorkPlan.Models.ViewModels;
using EblueWorkPlan.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
//using Microsoft.Build.Evaluation;
//using Microsoft.Build.Execution;
using Microsoft.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.Extensions.Hosting;
using Rotativa.AspNetCore;
using System;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Reflection.Metadata.Ecma335;
using System.Security.Claims;
using System.Security.Policy;
using static EblueWorkPlan.Models.ProjectApprovalHistory;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using System.Globalization;
using Microsoft.Extensions.Logging;

namespace EblueWorkPlan.Controllers
{
    [ServiceFilter(typeof(PermissionViewBagFilter))]
    [Authorize]
    public class ProjectsController : Controller
    {
        private readonly WorkplandbContext _context;
        private readonly PermissionService permissionService;
        private readonly PermissionAccessService _accessService;
        private List<SelectListItem> _rosterItems;
        private List<SelectListItem> _departmentsItems;
        private List<SelectListItem> _porganizationsItems;

        private List<SelectListItem> _fundtypeItems;
        private List<SelectListItem> _commodityItems;
        private List<SelectListItem> _fiscalYearItems;
        private List<SelectListItem> _substationItems;
        private List<SelectListItem> _programAreaItems;
        private List<SelectListItem> _locationsItems;
        private List<SelectListItem> _thesisItems;
        private List<SelectListItem> _gradItems;
        private List<SelectListItem> _scirolesItems;
        private List<SelectListItem> _substationsItems;
        private readonly ILogger<ProjectsController> _logger;
        private readonly IProjectDropdownService _dropdownService;
        private readonly IApprovalRoleService _roleService;
        private readonly IProjectApprovalService _approvalService;
        private readonly IWebHostEnvironment _hostEnvironment;
        private readonly IProjectFilterService _projectFilterService;
        public ProjectsController(WorkplandbContext context, PermissionService permissionService, 
            PermissionAccessService accessService , IProjectDropdownService projectDropdownService,
            IApprovalRoleService roleService,
            IProjectApprovalService approvalService, IWebHostEnvironment hostEnvironment, IProjectFilterService projectFilterService, ILogger<ProjectsController> logger)
        {
            _context = context;
            this.permissionService = permissionService;
            this._accessService = accessService;
            this._dropdownService = projectDropdownService;
            this._roleService = roleService;
            this._approvalService = approvalService;
            this._hostEnvironment = hostEnvironment;
            this._projectFilterService = projectFilterService;
            _logger = logger;
        }

        // GET: Projects

        public async Task<IActionResult> Index(ProjectFilterRequest filter)
        {

          var permissions = permissionService.GetCurrentUserPermissions(User);
            
            ViewBag.Permissions = permissions;


            

            // Usamos el nuevo servicio
            var proyectosFiltrados = _projectFilterService.GetFilteredProjects(User, filter);

            var lista = await proyectosFiltrados.ToListAsync();

            ViewBag.StatusList = new SelectList(_context.ProjectStatuses, "ProjectStatusId", "StatusName", filter.StatusId);
            ViewBag.FiscalYears = new SelectList(_context.FiscalYears, "FiscalYearId", "FiscalYearName", filter.FiscalYearId);

            ViewBag.CurrentFilter = filter;

            return View(lista);


        }

        public async Task<ActionResult> IndexVM(int? statusId = null, string? searchTerm = null)
        {
            var query = _context.Projects
                .Include(p => p.Department)
                .Include(p => p.Comm)
                .Include(p => p.FiscalYear)
                .Include(p => p.ProjectStatus)
                .Include(p => p.ProgramArea)
                .Include(p => p.Roster)
                .AsQueryable();

            
            if (statusId.HasValue)
            {
                query = query.Where(p => p.ProjectStatusId == statusId.Value);
            }

            // Filtro por búsqueda (opcional)
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(p => p.ProjectTitle.Contains(searchTerm) ||
                                         p.ProjectNumber.Contains(searchTerm));
            }

            // Dropdowns para la vista
            ViewBag.StatusList = new SelectList(
                _context.ProjectStatuses,
                "ProjectStatusId",
                "StatusName",
                statusId
            );
            ViewBag.CurrentStatusId = statusId;
            ViewBag.CurrentSearch = searchTerm;

            var projects = await query.ToListAsync();
            return View(projects);
        }

        public async Task<ActionResult> IndexDVM(int? statusId = null, string? searchTerm = null)
        {
            var query = _context.Projects
                .Include(p => p.Department)
                .Include(p => p.Comm)
                .Include(p => p.FiscalYear)
                .Include(p => p.ProjectStatus)
                .Include(p => p.ProgramArea)
                .Include(p => p.Roster)
                .AsQueryable();

            var isSubstationAdmin = User.IsInRole("Research Substation Administrator");
            var (isDirector, directorDepartmentId) = await permissionService.GetDirectorDepartmentAsync(User);

            var allowedProjectIds = new List<int>();
            var allowedDepartmentIds = new List<int>();

            // Alcance por Substation
            if (isSubstationAdmin)
            {
                var substationNames = await permissionService.GetAdministratorSubstationNamesAsync(User);
                _logger.LogInformation("Substations de {User}: [{Names}]",
                    User.Identity?.Name, string.Join(" | ", substationNames));

                if (substationNames.Count > 0)
                {
                    allowedProjectIds = await permissionService.GetProjectIdsForSubstationsAsync(substationNames);
                    _logger.LogInformation("Proyectos por substation: {Count}", allowedProjectIds.Count);
                }
            }

            // Alcance por Departamento
            if (isDirector)
            {
                if (directorDepartmentId.HasValue)
                    allowedDepartmentIds.Add(directorDepartmentId.Value);
            }
            else
            {
                // Departamento por roster (aplica también si además es Substation Admin)
                var rosterDeptId = await permissionService.GetDepartmentIdForIdentityAsync(User);
                if (rosterDeptId.HasValue)
                    allowedDepartmentIds.Add(rosterDeptId.Value);
            }

            // UNIÓN de ambos alcances (EF traduce lista vacía a "false")
            query = query.Where(p =>
                allowedProjectIds.Contains(p.ProjectId) ||
                allowedDepartmentIds.Contains((int)p.DepartmentId));

            if (statusId.HasValue)
                query = query.Where(p => p.ProjectStatusId == statusId.Value);

            if (!string.IsNullOrEmpty(searchTerm))
                query = query.Where(p => p.ProjectTitle.Contains(searchTerm) ||
                                         p.ProjectNumber.Contains(searchTerm));

            ViewBag.StatusList = new SelectList(_context.ProjectStatuses, "ProjectStatusId", "StatusName", statusId);
            ViewBag.CurrentStatusId = statusId;
            ViewBag.CurrentSearch = searchTerm;

            return View(await query.ToListAsync());
        }

        private void LoadPermissions()
        {
           

            var permissions = permissionService.GetCurrentUserPermissions(User);
            ViewBag.Permissions = permissions;
        }


        public async Task<IActionResult> ProjectDetails(int? id)
        {
            var roles = _context.Roles.ToList();
            var _roleItems = new List<SelectListItem>();
            foreach (var item in roles)
            {
                _roleItems.Add(new SelectListItem
                {
                    Text = item.Rname,
                    Value = item.RolesId.ToString()



                });



            }

            ViewBag.roleItems = _roleItems;


            var query = (from p in _context.Projects
                         where p.ProjectId == id
                         select p).FirstOrDefault();


            ProjectFormView projectTemplate = new ProjectFormView()
            {
                ProjectId = query.ProjectId,
                Projects = query,
                ProjectNumber = query.ProjectNumber
                ,
                ProjectTitle = query.ProjectTitle
            };



            var rosters = _context.Rosters.ToList();
            _rosterItems = new List<SelectListItem>();
            foreach (var item in rosters)
            {
                _rosterItems.Add(new SelectListItem
                {
                    Text = item.RosterName,
                    Value = item.RosterId.ToString()
                });
            }
            ViewBag.rosterItems = _rosterItems;
            ViewData["selectedProjectPI"] = _rosterItems;

            var substation = _context.Substacions.ToList();
            _substationItems = new List<SelectListItem>();
            foreach (var item in substation)
            {
                _substationItems.Add(new SelectListItem
                {
                    Text = item.SubStationName,
                    Value = item.SubstationId.ToString()
                });
                ViewBag.substationItems = _substationItems;
            }


            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }

            var project = await _context.Projects.FindAsync(id);
            if (project == null)
            {
                return NotFound();
            }

            ViewBag.rosterPI = _rosterItems;


            LoadPermissions();



            return View(projectTemplate);
        }


        // GET: Projects/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }

            var project = await _context.Projects
                .Include(p => p.Comm)
                .Include(p => p.Department)
                .Include(p => p.FiscalYear)
                .Include(p => p.ProgramArea)
                .Include(p => p.ProjectStatus)
                .FirstOrDefaultAsync(m => m.ProjectId == id);
            if (project == null)
            {
                return NotFound();
            }

            return View(project);
        }

        // GET: Projects/Create
        public async Task<IActionResult> Create( )
        {

            ProjectViewModel projects = new ProjectViewModel();

            // ViewBag Area:

            _dropdownService.LoadCreateDropdowns(ViewBag);
            return View(new ProjectViewModel());

            
           
        }

        
        [HttpPost]

        [ValidateAntiForgeryToken]


        public async Task<IActionResult> Create(ProjectViewModel template)
        {
            // Si el usuario eligió "Other", el FundTypeId del dropdown ya no es obligatorio
            if (template.IsOtherFund)
            {
                ModelState.Remove(nameof(template.FundTypeId));
                if (string.IsNullOrWhiteSpace(template.OtherFundtype))
                {
                    ModelState.AddModelError(nameof(template.OtherFundtype), "Please enter the new Fund Type name.");
                }
            }

            if (!ModelState.IsValid)
            {
                _dropdownService.LoadCreateDropdowns(ViewBag);
                return View(template);
            }

            if (template.SubStationSelectedArray == null || template.SubStationSelectedArray.Length == 0)
            {
                ModelState.AddModelError("SubStationSelectedArray", "Please select at least one Substation.");
            }

            if (ModelState.IsValid)
            {
                string[] substacion = new string[template.SubStationSelectedArray.Length];
                int index = 0;
                foreach (var item in template.SubStationSelectedArray)
                {
                    var consult = (from s in _context.Substacions
                                   where s.SubstationId == item
                                   select s).FirstOrDefault();

                    substacion[index] = consult.SubStationName;
                    index++;
                }
                string substationString = string.Join(",", substacion);

                var fundTypeIdToUse = template.FundTypeId;

                // Solo creamos el FundType nuevo si el usuario marcó "If Other"
                if (template.IsOtherFund && !string.IsNullOrWhiteSpace(template.OtherFundtype))
                {
                    var newFundType = new FundType()
                    {
                        FundTypeName = template.OtherFundtype
                    };
                    _context.Add(newFundType);
                    await _context.SaveChangesAsync(); // se guarda aparte para obtener el Id generado
                    fundTypeIdToUse = newFundType.FundTypeId;
                }

                var Project = new Models.Project()
                {
                    ProjectNumber = template.ProjectNumber,
                    ProjectTitle = template.ProjectTitle,
                    DepartmentId = template.DepartmentId,
                    CommId = template.CommId,
                    ProgramAreaId = template.ProgramAreaId,
                    SubStationId = template.SubStationId,
                    FundTypeId = fundTypeIdToUse,
                    ContractNumber = template.ContractNumber,
                    Orcid = template.Orcid,
                    PorganizationsId = template.PorganizationsId,
                    Substation = substationString,
                    RosterId = template.RosterId,
                    FiscalYearId = template.FiscalYearId,
                    ProjectStatusId = 1,
                    IsFederal = template.IsFederal,
                    capacityFunds = template.capacityFunds,
                    DateRegister = DateTime.Now
                };

                TempData["AlertCreate"] = "Project Created Succesfully!";

                _context.Add(Project);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["selectedProjectPI"] = _rosterItems;
            ViewBag.rosterPI = _rosterItems;
            ViewBag.CommoditiesItem = new SelectList(_context.Commodities, "CommId", "CommName");
            ViewBag.DepartmentItem = new SelectList(_context.Departments, "DepartmentId", "DepartmentName");
            ViewBag.FiscalYearItem = new SelectList(_context.FiscalYears, "FiscalYearId", "FiscalYearName");
            ViewBag.ProgramAreaItem = new SelectList(_context.ProgramAreas, "ProgramAreaId", "ProgramAreaName");
            ViewBag.POrganizationItem = new SelectList(_context.Porganizations, "PorganizationId", "PorganizationName");
            ViewBag.FundTypeItem = new SelectList(_context.FundTypes, "FundTypeId", "FundTypeName");
            ViewBag.LocationItem = new SelectList(_context.Locationns, "LocationId", "LocationName");

            return View(template);
        }




        // GET: Projects/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }

            var project = await _context.Projects.FindAsync(id);
            if (project == null)
            {
                return NotFound();
            }
            ViewData["CommId"] = new SelectList(_context.Commodities, "CommId", "CommId", project.CommId);
            ViewData["DepartmentId"] = new SelectList(_context.Departments, "DepartmentId", "DepartmentId", project.DepartmentId);
            ViewData["FiscalYearId"] = new SelectList(_context.FiscalYears, "FiscalYearId", "FiscalYearId", project.FiscalYearId);
            ViewData["ProgramAreaId"] = new SelectList(_context.ProgramAreas, "ProgramAreaId", "ProgramAreaId", project.ProgramAreaId);
            return View(project);
        }

        // POST: Projects/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ProjectId,ProjectNumber,ProjectTitle,ProjectPi,DepartmentId,CommId,ProgramAreaId,SubStationId,DateRegister,LastUpdate,ProjectStatusId,FiscalYearId,Objectives,ObjWorkPlan,PresentOutlook,Wp1fieldWork,Wp2id,Workplan2Desc,ResultsAvailable,Facilities,Impact,Salaries,Materials,Equipment,Travel,Abroad,Others,Wfsid,Wfupdate,StartDate,TerminationDate,FundTypeId,WorkPlan2,Wages,Benefits,Assistant,Subcontracts,IndirectCosts,ContractNumber,Orcid,ProcessProjectWayId,PorganizationsId,LocationId")] Models.Project project)
        {
            if (id != project.ProjectId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    project.LastUpdate = DateTime.Now;
                    _context.Update(project);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProjectExists(project.ProjectId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["CommId"] = new SelectList(_context.Commodities, "CommId", "CommId", project.CommId);
            ViewData["DepartmentId"] = new SelectList(_context.Departments, "DepartmentId", "DepartmentId", project.DepartmentId);
            ViewData["FiscalYearId"] = new SelectList(_context.FiscalYears, "FiscalYearId", "FiscalYearId", project.FiscalYearId);
            ViewData["ProgramAreaId"] = new SelectList(_context.ProgramAreas, "ProgramAreaId", "ProgramAreaId", project.ProgramAreaId);
            return View(project);
        }

        // GET: Projects/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }

            var project = await _context.Projects
                .Include(p => p.Comm)
                .Include(p => p.Department)
                .Include(p => p.FiscalYear)
                .Include(p => p.ProgramArea)
                .FirstOrDefaultAsync(m => m.ProjectId == id);
            if (project == null)
            {
                return NotFound();
            }

            return View(project);
        }
        // POST: Projects/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (_context.Projects == null)
            {
                return Problem("Entity set 'WorkplandbContext.Projects' is null.");
            }

            var projectExists = await _context.Projects
                .AnyAsync(p => p.ProjectId == id);

            if (!projectExists)
            {
                return NotFound();
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // 1. Historial de aprobaciones
                var approvalHistories = await _context.ProjectApprovalHistories
                    .Where(h => h.ProjectId == id)
                    .ToListAsync();

                _context.ProjectApprovalHistories.RemoveRange(approvalHistories);

                // 2. Notas y comentarios del proyecto
                var projectNotes = await _context.ProjectNotes
                    .Where(n => n.ProjectId == id)
                    .ToListAsync();

                _context.ProjectNotes.RemoveRange(projectNotes);

                // 3. Firmas / asentimientos del proyecto
                var projectAssents = await _context.ProjectAssents
                    .Where(a => a.ProjectId == id)
                    .ToListAsync();

                _context.ProjectAssents.RemoveRange(projectAssents);

                // 4. Comentarios del Administrative Officer
                var adminOfficerComments = await _context.AdminOfficerComments
                    .Where(c => c.ProjectId == id)
                    .ToListAsync();

                _context.AdminOfficerComments.RemoveRange(adminOfficerComments);

                // 5. Análisis requeridos
                var analyticals = await _context.Analyticals
                    .Where(a => a.ProjectId == id)
                    .ToListAsync();

                _context.Analyticals.RemoveRange(analyticals);

                // 6. Trabajos de campo
                var fieldWorks = await _context.FieldWorks
                    .Where(f => f.ProjectId == id)
                    .ToListAsync();

                _context.FieldWorks.RemoveRange(fieldWorks);

                // 7. Fondos / presupuesto
                var funds = await _context.Funds
                    .Where(f => f.ProjectId == id)
                    .ToListAsync();

                _context.Funds.RemoveRange(funds);

                // 8. Graduate assistants
                var gradAsses = await _context.GradAsses
                    .Where(g => g.ProjectId == id)
                    .ToListAsync();

                _context.GradAsses.RemoveRange(gradAsses);

                // 9. Laboratorios
                var laboratories = await _context.Laboratories
                    .Where(l => l.ProjectId == id)
                    .ToListAsync();

                _context.Laboratories.RemoveRange(laboratories);

                // 10. Otro personal asociado al proyecto
                var otherPersonels = await _context.OtherPersonels
                    .Where(o => o.ProjectId == id)
                    .ToListAsync();

                _context.OtherPersonels.RemoveRange(otherPersonels);

                // 11. Scientific projects vinculados
                var sciProjects = await _context.SciProjects
                    .Where(s => s.ProjectId == id)
                    .ToListAsync();

                _context.SciProjects.RemoveRange(sciProjects);

                // 12. Finalmente, eliminar el proyecto principal
                var project = await _context.Projects.FindAsync(id);

                if (project != null)
                {
                    _context.Projects.Remove(project);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return RedirectToAction(nameof(IndexVM));
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private bool ProjectExists(int id)
        {
            return (_context.Projects?.Any(e => e.ProjectId == id)).GetValueOrDefault();
        }


        #region nav

        //Page1

            [HttpPost]
            public  IActionResult RedirectPL(ProjectDetailsVM detailsVM) {

                int id = int.Parse(detailsVM.ProjectId);
                bool redirect = true;
                string url = Url.Action("ProjectList", "Projects", new{id = id });

                return Json(new {redirect = redirect, url = url });
            }


        //Page2
        [HttpPost]
            public IActionResult RedirectP2(ProjectDetailsVM detailsVM)
            {

                int id = int.Parse(detailsVM.ProjectId);
                bool redirect = true;
                string url = Url.Action("Page2", "Projects", new { id = id });

                return Json(new { redirect = redirect, url = url });
            }

        //Page3

            [HttpPost]
            public IActionResult RedirectP3(ProjectDetailsVM detailsVM)
            {

                int id = int.Parse(detailsVM.ProjectId);
                bool redirect = true;
                string url = Url.Action("Page3", "Projects", new { id = id });

                return Json(new { redirect = redirect, url = url });
            }

        //Page4

            [HttpPost]
            public IActionResult RedirectP4(ProjectDetailsVM detailsVM)
            {

                int id = int.Parse(detailsVM.ProjectId);
                bool redirect = true;
                string url = Url.Action("Page4", "Projects", new { id = id });

                return Json(new { redirect = redirect, url = url });
            }

        //Page5

            [HttpPost]
            public IActionResult RedirectP5(ProjectDetailsVM detailsVM)
            {

                int id = int.Parse(detailsVM.ProjectId);
                bool redirect = true;
                string url = Url.Action("Page5", "Projects", new { id = id });

                return Json(new { redirect = redirect, url = url });
            }

        //Page6

            [HttpPost]
            public IActionResult RedirectP6(ProjectDetailsVM detailsVM)
            {

                int id = int.Parse(detailsVM.ProjectId);
                bool redirect = true;
                string url = Url.Action("Page6", "Projects", new { id = id });

                return Json(new { redirect = redirect, url = url });
            }

        //Page7

            [HttpPost]
            public IActionResult RedirectP7(ProjectDetailsVM detailsVM)
            {

                int id = int.Parse(detailsVM.ProjectId);
                bool redirect = true;
                string url = Url.Action("Page7", "Projects", new { id = id });

                return Json(new { redirect = redirect, url = url });
            }

        //Page8

            [HttpPost]
            public IActionResult RedirectP8(ProjectDetailsVM detailsVM)
            {

                int id = int.Parse(detailsVM.ProjectId);
                bool redirect = true;
                string url = Url.Action("Page8", "Projects", new { id = id });

                return Json(new { redirect = redirect, url = url });
            }

        //Page9

            [HttpPost]
            public IActionResult RedirectP9(ProjectDetailsVM detailsVM)
            {

                int id = int.Parse(detailsVM.ProjectId);
                bool redirect = true;
                string url = Url.Action("Page9", "Projects", new { id = id });

                return Json(new { redirect = redirect, url = url });
            }

        //Page10

            [HttpPost]
            public IActionResult RedirectP10(ProjectDetailsVM detailsVM)
            {

                int id = int.Parse(detailsVM.ProjectId);
                bool redirect = true;
                string url = Url.Action("Page10", "Projects", new { id = id });

                return Json(new { redirect = redirect, url = url });
            }

        //Page11

            [HttpPost]
            public IActionResult RedirectP11(ProjectDetailsVM detailsVM)
            {

                int id = int.Parse(detailsVM.ProjectId);
                bool redirect = true;
                string url = Url.Action("Page11", "Projects", new { id = id });

                return Json(new { redirect = redirect, url = url });
            }

        //Project Review

        [HttpPost]
        public IActionResult RedirectP12(ProjectDetailsVM detailsVM) {

            int id = int.Parse(detailsVM.ProjectId);
            bool redirect = true;
            string url = Url.Action("ProjectReview", "Projects", new { id = id });

            return Json(new { redirect = redirect, url = url });
        }
        #endregion








        //PAGE 0:

        public async Task<IActionResult> Page0(int? id) {

            var rosters = _context.Rosters.ToList();
            _rosterItems = new List<SelectListItem>();
            foreach (var item in rosters)
            {
                _rosterItems.Add(new SelectListItem
                {
                    Text = item.RosterName,
                    Value = item.RosterId.ToString()
                });
            }
            ViewBag.rosterItems = _rosterItems;
            ViewData["selectedProjectPI"] = _rosterItems;

            var substation = _context.Substacions.ToList();
            _substationItems = new List<SelectListItem>();
            foreach (var item in substation)
            {
                _substationItems.Add(new SelectListItem
                {
                    Text = item.SubStationName,
                    Value = item.SubstationId.ToString()
                });
                ViewBag.substationItems = _substationItems;
            }




            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }

            var project = await _context.Projects.FindAsync(id);
            if (project == null)
            {
                return NotFound();
            }



            ViewData["CommId"] = new SelectList(_context.Commodities, "CommId", "CommName", project.CommId);
            ViewData["DepartmentId"] = new SelectList(_context.Departments, "DepartmentId", "DepartmentName", project.DepartmentId);
            ViewData["FiscalYearId"] = new SelectList(_context.FiscalYears, "FiscalYearId", "FiscalYearName", project.FiscalYearId);
            ViewData["ProgramAreaId"] = new SelectList(_context.ProgramAreas, "ProgramAreaId", "ProgramAreaName", project.ProgramAreaId);
            ViewData["SubstationId"] = new SelectList(_context.Substacions, "SubStationId", "SubStationName", project.SubStationId);

            ViewBag.ProjectNumberItem = project.ProjectNumber;
            ViewBag.CommoditiesItem = new SelectList(_context.Commodities, "CommId", "CommName");
            ViewBag.DepartmentItem = new SelectList(_context.Departments, "DepartmentId", "DepartmentName");
            ViewBag.FiscalYearItem = new SelectList(_context.FiscalYears, "FiscalYearId", "FiscalYearName");
            ViewBag.ProgramAreaItem = new SelectList(_context.ProgramAreas, "ProgramAreaId", "ProgramAreaName");
            ViewBag.POrganizationItem = new SelectList(_context.Porganizations, "PorganizationId", "PorganizationName");
            ViewBag.FundTypeItem = new SelectList(_context.FundTypes, "FundTypeId", "FundTypeName");
            ViewBag.LocationItem = new SelectList(_context.Locationns, "LocationId", "LocationName");
            LoadPermissions();
            return View(project);


        }

        //GET WORKPLAN PAGE 1:
        [HttpPost]
        public async Task<IActionResult> Page0(int id, Models.Project project)
        {
            var current = await _context.Projects
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProjectId == project.ProjectId);

            if (current == null)
                return NotFound();

            bool isDirector = User.IsInRole("Department Director");
            bool isApproved = current.ProjectStatusId == 9; // 9 = APPROVED, nadie puede editar
            bool isLocked = current.ProjectStatusId >= 3;

            // Nadie puede editar si está APPROVED
            if (isApproved)
                return Json(new { success = false, message = "This project has been approved and cannot be edited." });

            // Solo Director puede editar si está bloqueado pero no aprobado
            if (isLocked && !isDirector)
                return Json(new { success = false, message = "This project is locked and cannot be edited." });

            if (ModelState.IsValid)
            {
                var query = await _context.Projects
                    .FirstOrDefaultAsync(p => p.ProjectId == project.ProjectId);

                query.ContractNumber = project.ContractNumber;
                query.Orcid = project.Orcid;
                query.LastUpdate = DateTime.Now;

                await _context.SaveChangesAsync();

                return RedirectToAction("ProjectList", new
                {
                    ID = project.ProjectId,
                    projectName = project.ProjectNumber
                });
            }

            ViewBag.IsLocked = isLocked;
            ViewBag.IsApproved = isApproved;
            ViewBag.IsDirector = isDirector;

            LoadPermissions();
            return View(current);
        }










        // Report Section
        public IActionResult Print(int? id)
        {

            string param = id.ToString();

            Dictionary<string,string> parameters= new Dictionary<string,string>();
            parameters.Add("projectID", param);

            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

            var filepath = @"C:\Users\GGJEANZS\Documents\Prueba.rdl";
            var local = new LocalReport(filepath);
            var rpt = local.Execute(RenderType.Pdf,0,parameters);

            return File(rpt.MainStream, "application/pdf");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]

        public async Task<IActionResult> ProjectDetails(int id, [Bind("ProjectId,ProjectNumber,ProjectTitle,DepartmentId,CommId,ProgramAreaId,SubStationId,ProjectStatusId,FiscalYearId,ProjectPi")] Models.Project project)
        {


            if (id != project.ProjectId)
            {
                return NotFound();
            }
            

            if (ModelState.IsValid)
            {

                // return RedirectToAction(nameof(Page2));

                return RedirectToAction("ProjectList", new
                {
                    ID = project.ProjectId,
                    projectName = project.ProjectTitle
                });
            }
            LoadPermissions();

            return View();



        }




        //Project : WorkPlan Page 2, Process 1>

        public async Task<IActionResult> Page2(int? id, Models.Project project)
        {
            var permisos = permissionService.GetCurrentUserPermissions(User);

            ViewBag.Permissions = permisos;






            var projects = await _context.Projects.FindAsync(id);
            ViewBag.IsLocked = project.ProjectStatusId >= 3;



            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }

            var projectss = await _context.Projects.FindAsync(id);

            var query = (from p in _context.Projects
                         where p.ProjectId == project.ProjectId
                         select
                         p).FirstOrDefault();

            var queryL = (from p in _context.Projects
                          where p.ProjectId == project.ProjectId
                          select p).ToList();
            ProjectFormView projectTemplate = new ProjectFormView()
            {

                ProjectNumber = projectss.ProjectNumber,
                ProjectstatusId = (int)projectss.ProjectStatusId


            };
            if (projects == null)
            {
                return NotFound();
            }

            if (projectTemplate == null)
            {



            }
            else
            {
                //if(projectTemplate.Objectives.)
                if (projectss.Objectives == null)
                {
                    projectTemplate.Objectives = "";
                }
                else
                {

                    projectTemplate.Objectives = projectss.Objectives.ToString();
                }

                if (projectss.ObjWorkPlan == null)
                {
                    projectTemplate.ObjWorkPlan = "";
                }
                else
                {

                    projectTemplate.ObjWorkPlan = projectss.ObjWorkPlan.ToString();
                }


                if (projectss.PresentOutlook == null)
                {
                    projectTemplate.PresentOutlook = "";
                }
                else
                {

                    projectTemplate.PresentOutlook = projectss.PresentOutlook.ToString();
                }

                projectTemplate.ProjectId = id.Value;




            }

            LoadPermissions();


            return View(projectTemplate);
        }




        //Project : WorkPlan Page 2, Process 1>

        [HttpPost]
        [ValidateAntiForgeryToken]
       
        public async Task<IActionResult> Page2(int id,  Models.Project project)
        {
           

            if (ModelState.IsValid) {

                try
                {

                    var query = (from p in _context.Projects
                                 where p.ProjectId == project.ProjectId
                                 select
                                 p).FirstOrDefault();

                    query.Objectives = project.Objectives;

                    query.ObjWorkPlan = project.ObjWorkPlan;
                    query.PresentOutlook = project.PresentOutlook;
                    query.ProjectStatusId = 2;

                    _context.SaveChanges();








                    return RedirectToAction("Page2", new
                    {
                        ID = project.ProjectId,
                        projectName = project.ProjectTitle
                    });



                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProjectExists(project.ProjectId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                
               
            }
            LoadPermissions();

            return View();



        }


     
        public IActionResult GetFieldWork(int fieldWorkId) 
        {
            return Ok(fieldWorkId);
        }


        public async Task<IActionResult> ProjectList(int? id)
        {
            
            var permisos = permissionService.GetCurrentUserPermissions(User);

            ViewBag.Permissions = permisos;


            var project = await _context.Projects.FindAsync(id);


            // ── Flags de estado y rol ────────────────────────────────────────
            bool isDirector = User.IsInRole("Department Director");
            bool isApproved = project.ProjectStatusId == 9; // 9 = APPROVED
            bool isLocked = project.ProjectStatusId >= 3;

            ViewBag.IsLocked = isLocked;
            ViewBag.IsApproved = isApproved;
            ViewBag.IsDirector = isDirector;
            // ────────────────────────────────────────────────────────────────








            var rosters = _context.Rosters.ToList();
            _rosterItems = new List<SelectListItem>();
            foreach (var item in rosters)
            {
                _rosterItems.Add(new SelectListItem
                {
                    Text = item.RosterName,
                    Value = item.RosterId.ToString()
                });
            }
            ViewBag.rosterItems = _rosterItems;
            ViewData["selectedProjectPI"] = _rosterItems;

            var substation = _context.Substacions.ToList();
            _substationItems = new List<SelectListItem>();
            foreach (var item in substation)
            {
                _substationItems.Add(new SelectListItem
                {
                    Text = item.SubStationName,
                    Value = item.SubstationId.ToString()
                });
                ViewBag.substationItems = _substationItems;
            }




            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }

            ViewBag.IsLocked = project.ProjectStatusId >= 3;


            if (project == null)
            {
                return NotFound();
            }

            //var access = CheckProjectAccess(project);
            //if (access != null) return access;


            ViewData["CommId"] = new SelectList(_context.Commodities, "CommId", "CommName", project.CommId);
            ViewData["DepartmentId"] = new SelectList(_context.Departments, "DepartmentId", "DepartmentName", project.DepartmentId);
            ViewData["FiscalYearId"] = new SelectList(_context.FiscalYears, "FiscalYearId", "FiscalYearName", project.FiscalYearId);
            ViewData["ProgramAreaId"] = new SelectList(_context.ProgramAreas, "ProgramAreaId", "ProgramAreaName", project.ProgramAreaId);
            ViewData["SubstationId"] = new SelectList(_context.Substacions, "SubStationId", "SubStationName", project.SubStationId);

            ViewBag.ProjectNumberItem = project.ProjectNumber;
            ViewBag.CommoditiesItem = new SelectList(_context.Commodities, "CommId", "CommName");
            ViewBag.DepartmentItem = new SelectList(_context.Departments, "DepartmentId", "DepartmentName");
            ViewBag.FiscalYearItem = new SelectList(_context.FiscalYears, "FiscalYearId", "FiscalYearName");
            ViewBag.ProgramAreaItem = new SelectList(_context.ProgramAreas, "ProgramAreaId", "ProgramAreaName");
            ViewBag.POrganizationItem = new SelectList(_context.Porganizations, "PorganizationId", "PorganizationName");
            ViewBag.FundTypeItem = new SelectList(_context.FundTypes, "FundTypeId", "FundTypeName");
            ViewBag.LocationItem = new SelectList(_context.Locationns, "LocationId", "LocationName");
            LoadPermissions();
            return View(project);
        }




        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProjectList( Models.Project project, int id) {




            if (ModelState.IsValid)
            {
                var query = (from p in _context.Projects
                             where p.ProjectId == project.ProjectId
                             select
                             p).FirstOrDefault();

                query.ContractNumber = project.ContractNumber;
                query.Orcid = project.Orcid;
                query.Award = project.Award;
                query.Ascesion = project.Ascesion;

                _context.SaveChanges();

                return RedirectToAction("Page2", new
                {
                    ID = project.ProjectId,
                    projectName = project.ProjectNumber
                });
            }


            LoadPermissions();


            return View();
        }

        #region fechas
        private static bool TryParseDate(string? s, out DateTime d) =>
            DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out d)
            || DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out d);

        private static bool TryGetDateRange(string? start, string? end,
            out DateTime dateStarted, out DateTime dateEnded, out string error)
        {
            error = string.Empty;
            dateEnded = default;

            if (!TryParseDate(start, out dateStarted))
            { error = "Date Started is required and must be a valid date."; return false; }

            if (!TryParseDate(end, out dateEnded))
            { error = "Date Ended is required and must be a valid date."; return false; }

            if (dateEnded.Date < dateStarted.Date)
            { error = "Date Ended cannot be earlier than Date Started."; return false; }

            return true;
        }
        #endregion

        #region CrudSection

        // Page 3:
        public async Task<IActionResult> Page3(int? id ) {

            var permisos = permissionService.GetCurrentUserPermissions(User);

            ViewBag.Permissions = permisos;

            var project = await _context.Projects.FindAsync(id);
            ViewBag.IsLocked = project.ProjectStatusId >= 3;

            _dropdownService.LoadCreateDropdowns(ViewBag);

            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }


            var fields = _context.FieldOptions.ToList();
            _gradItems = new List<SelectListItem>();
            foreach (var item in fields)
            {
                _gradItems.Add(new SelectListItem
                {
                    Text = item.OptionName,
                    Value = item.FieldoptionId.ToString()
                });
            }
            ViewBag.fieldItems = _gradItems;


            var fieldworks = (from f in _context.FieldWorks
                              where f.ProjectId == id
                              select f).ToList();

            var fieldworks1 = (from f in _context.FieldWorks
                               where f.ProjectId == id
                               select f).FirstOrDefault();

            ProjectFormView template = new ProjectFormView()
            {
                ProjectNumber = project.ProjectNumber,
                ProjectId = project.ProjectId,
                fieldsWork = fieldworks,
                ProjectstatusId = (int)project.ProjectStatusId


            };

            template.ProjectId = project.ProjectId;


            // template.FieldWorkId = fieldworks1.FieldWorkId;





            if (project == null)
            {
                return NotFound();
            }
            ViewData["CommId"] = new SelectList(_context.Commodities, "CommId", "CommId", project.CommId);
            ViewData["DepartmentId"] = new SelectList(_context.Departments, "DepartmentId", "DepartmentId", project.DepartmentId);
            ViewData["FiscalYearId"] = new SelectList(_context.FiscalYears, "FiscalYearId", "FiscalYearId", project.FiscalYearId);
            ViewData["ProgramAreaId"] = new SelectList(_context.ProgramAreas, "ProgramAreaId", "ProgramAreaId", project.ProgramAreaId);


            var location = _context.Locationns
                .OrderBy(l => l.LocationName)
                .ToList();
            _locationsItems = new List<SelectListItem>();
            foreach (var item in location)
            {

                _locationsItems.Add(new SelectListItem
                {
                    Text = item.LocationName,
                    Value = item.LocationId.ToString()
                });
                ViewBag.locationsItems = _locationsItems;


            }
            LoadPermissions();

            return View(template);
        }










        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Page3( int? id, FieldWorkView fieldWorkView , Models.Project project  ) {
            if (ModelState.IsValid)
            {

                if (!TryGetDateRange(fieldWorkView.dateStarted, fieldWorkView.dateEnded,
                         out var dateStarted, out var dateEnded, out var dateError))
                {
                    TempData["Error"] = dateError;
                    return RedirectToAction("Page3", new { id = project.ProjectId });   // NO guarda
                }

                FieldWork fieldwork = new FieldWork()
                {
                    ProjectId = project.ProjectId,


                    Wfieldwork = fieldWorkView.wfieldwork,
                    LocationId = fieldWorkView.LocationId,
                    DateStarted = DateTime.Parse(fieldWorkView.dateStarted),
                    DateEnded = DateTime.Parse(fieldWorkView.dateEnded),
                    FieldoptionId = fieldWorkView.fieldoption,
                    //InProgress = template.InProgress,
                    //ToBeInitiated = template.ToBeInitiated,
                    Area =fieldWorkView.area
                    




                };
                _context.Add(fieldwork);
                await _context.SaveChangesAsync();

                return RedirectToAction("Page3", new
                {
                    ID = project.ProjectId,
                    projectName = project.ProjectTitle
                });




            }
            LoadPermissions();

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Page3Post(FieldWorkView fieldWork)
        {
            var datos = fieldWork;
            var query = (from f in _context.FieldWorks
                         where f.FieldWorkId == fieldWork.fieldWorkId
                         select f).FirstOrDefault();

            if (!TryGetDateRange(fieldWork.dateStarted, fieldWork.dateEnded,
                     out var dateStarted, out var dateEnded, out var dateError))
                return Json(new { success = false, redirect = false, message = dateError });



            try
            {
                FieldWork fieldwork = new FieldWork()
                {
                    
                    ProjectId = int.Parse(fieldWork.projectId),


                    Wfieldwork = fieldWork.wfieldwork,
                    LocationId = fieldWork.LocationId,
                    DateStarted = DateTime.Parse(fieldWork.dateStarted),
                    DateEnded = DateTime.Parse(fieldWork.dateEnded),
                    FieldoptionId = fieldWork.fieldoption,
                    Area = fieldWork.area





                };
                _context.Add(fieldwork);
                await _context.SaveChangesAsync();

            }
            catch
            {
            }
            int id = int.Parse(fieldWork.projectId);
            bool redirect = true;
            string url = Url.Action("Page3", "Projects", new { id = id });
            LoadPermissions();

            return Json(new { redirect = redirect, url = url });
        }






        [HttpPost]
        public async Task<IActionResult> PostFieldWorkData(FieldWorkView fieldWork)
        {
            var datos = fieldWork;
            var query = (from f in _context.FieldWorks
                         where f.FieldWorkId == fieldWork.fieldWorkId
                         select f).FirstOrDefault();
            if (!TryGetDateRange(fieldWork.dateStarted, fieldWork.dateEnded,
                     out var dateStarted, out var dateEnded, out var dateError))
                return Json(new { success = false, redirect = false, message = dateError });


            try
            {
                query.FieldWorkId = fieldWork.fieldWorkId;
                query.Wfieldwork = fieldWork.wfieldwork;
                query.LocationId = fieldWork.LocationId;
                query.FieldoptionId = fieldWork.fieldoption;
                query.Area = fieldWork.area;
                query.ProjectId = int.Parse(fieldWork.projectId);
                query.DateStarted = DateTime.Parse(fieldWork.dateStarted);
                query.DateEnded = DateTime.Parse(fieldWork.dateEnded);
                //query.InProgress = fieldWork.inProgress;
                //query.ToBeInitiated = fieldWork.toBeInitiated;
                _context.SaveChanges();

            }
            catch
            {
            }


            int id = query.ProjectId;
            bool redirect = true;
            string url = Url.Action("Page3", "Projects", new { id = id });
            return Json(new { redirect = redirect, url = url });
        }

        

        public async Task<IActionResult> DeletePage3(FieldWorkView fieldWorkView)
        {

            var datos = fieldWorkView;
            var query = (from f in _context.FieldWorks
                         where f.FieldWorkId == fieldWorkView.fieldWorkId
                         select f).FirstOrDefault();

            var entity = _context.FieldWorks.Find(query.FieldWorkId);
            try
            {
                if (entity == null) return NotFound();

                _context.FieldWorks.Remove(entity);
                _context.SaveChanges();
            }
            catch
            {



            }

            int id = query.ProjectId;
            bool redirect = true;
            string url = Url.Action("Page3", "Projects", new { id = id });
            return Json(new { redirect = redirect, url = url });
        }






        //Edit from Page4

        [HttpPost]
        public async Task<IActionResult> PostPage3Data(LaboratoryVM projectTemplate)
        {
            var datos = projectTemplate;
            var query = (from f in _context.Laboratories
                         where f.LabId == projectTemplate.LabId
                         select f).FirstOrDefault();
            try
            {
                query.LabId = projectTemplate.LabId;
                query.WorkPlanned = projectTemplate.WorkPlanned;
                query.Descriptions = projectTemplate.Descriptions;
                query.EstimatedTime = projectTemplate.TimeEstimated;
                query.FacilitiesNeeded = projectTemplate.FacilitiesNeeded;
                query.CentralLaboratory = projectTemplate.CentralLaboratory;
                query.ProjectId = projectTemplate.ProjectId;
                _context.SaveChanges();

            }
            catch
            {
            }
            int id = query.ProjectId.Value;
            bool redirect = true;
            string url = Url.Action("Page4", "Projects", new { id = id });
            return Json(new { redirect = redirect, url = url });

           
        }




        //Page 4> Analitical

        public async Task<IActionResult> Page4(int? id ) {

            var permisos = permissionService.GetCurrentUserPermissions(User);

            ViewBag.Permissions = permisos;



            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }

            var project = await _context.Projects.FindAsync(id);
            ViewBag.IsLocked = project.ProjectStatusId >= 3;

            if (project == null)
            {
                return NotFound();
            }

           

            var laboratory = (from l in _context.Laboratories
                              where l.ProjectId == id
                              select l).ToList();

            ProjectFormView projectTemplate = new ProjectFormView()
            {
                ProjectNumber = project.ProjectNumber,
                laboratories = laboratory,
                ProjectstatusId = (int) project.ProjectStatusId,

            };


            projectTemplate.ProjectId = id.Value;
            projectTemplate.ProjectNumber = project.ProjectNumber;

            LoadPermissions();
            return View(projectTemplate);
        }






        [HttpPost]
        public async Task<IActionResult> Page4(int? id, Models.Project project, ProjectFormView projectTemplate) {
            
            if (ModelState.IsValid) {
                Laboratory laboratory = new Laboratory()
                {



                    WorkPlanned = projectTemplate.WorkPlanned,
                    Descriptions = projectTemplate.Descriptions,
                    EstimatedTime = projectTemplate.EstimatedTime,
                    FacilitiesNeeded = projectTemplate.FacilitiesNeeded,
                    CentralLaboratory = projectTemplate.CentralLaboratory,
                    ProjectId = projectTemplate.ProjectId




                };
                _context.Add(laboratory);
                await _context.SaveChangesAsync();

               
                return RedirectToAction("Page4", new
                {
                    ID = project.ProjectId,
                    projectName = project.ProjectNumber
                    
                });

            }



            LoadPermissions();

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Page4Post(LaboratoryVM projectTemplate)
        {
           
            try
            {
                Laboratory laboratory = new Laboratory()
                {

                    WorkPlanned = projectTemplate.WorkPlanned,
                    Descriptions = projectTemplate.Descriptions,
                    EstimatedTime = projectTemplate.TimeEstimated,

                    
                    FacilitiesNeeded = projectTemplate.FacilitiesNeeded,
                    CentralLaboratory = projectTemplate.CentralLaboratory,
                    ProjectId = projectTemplate.ProjectId

                };
                _context.Add(laboratory);
                await _context.SaveChangesAsync();

            }
            catch
            {
            }
            int id = projectTemplate.ProjectId.Value;
            bool redirect = true;
            string url = Url.Action("Page4", "Projects", new { id = id });

            return Json(new { redirect = redirect, url = url });
        }



        public async Task<IActionResult> DeletePage4(LaboratoryVM laboratoryVM)
        {

            var datos = laboratoryVM;
            var query = (from f in _context.Laboratories
                         where f.LabId == laboratoryVM.LabId
                         select f).FirstOrDefault();

            var entity = _context.Laboratories.Find(query.LabId);
            try
            {
                if (entity == null) return NotFound();

                _context.Laboratories.Remove(entity);
                _context.SaveChanges();
            }
            catch
            {



            }

            int id = query.ProjectId.Value;
            bool redirect = true;
            string url = Url.Action("Page4", "Projects", new { id = id });
            return Json(new { redirect = redirect, url = url });
        }






        public async Task<IActionResult> Page5(int? id) {

            var permisos = permissionService.GetCurrentUserPermissions(User);

            ViewBag.Permissions = permisos;




            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }

            var project = await _context.Projects.FindAsync(id);
            if (project == null)
            {
                return NotFound();
            }

           


            var scientist =(from  s in _context.SciProjects
                            where s.ProjectId == id
                            select s).ToList();
            ProjectFormView projectTemplate = new ProjectFormView() { 
            
                sciProjects = scientist,
                ProjectstatusId =(int)project.ProjectStatusId
            
            
            };
            projectTemplate.ProjectNumber = project.ProjectNumber;
            projectTemplate.ProjectId = id.Value;
            
            var rosters = _context.Rosters
                .OrderBy(r => r.RosterName)
                .ToList();
            _rosterItems = new List<SelectListItem>();
            foreach (var item in rosters)
            {
                _rosterItems.Add(new SelectListItem
                {
                    Text = item.RosterName,
                    Value = item.RosterId.ToString()
                });
            }
            ViewBag.rosterItems = _rosterItems;
            ViewData["selectedProjectPI"] = _rosterItems;



            var roles = _context.SciRoles.ToList();
            _scirolesItems = new List<SelectListItem>();
            foreach (var item in roles)
            {
                _scirolesItems.Add(new SelectListItem
                {
                    Text = item.SciRoleName,
                    Value = item.SciRolesId.ToString()
                });
            }
            ViewBag.scirolesItems = _scirolesItems;
            ViewData["selectedProjectPI"] = _rosterItems;

            LoadPermissions();
            return View(projectTemplate);
        }


        [HttpPost]
        public async Task<IActionResult> Page5(int? id, ProjectFormView projectTemplate) {
            
            if (ModelState.IsValid) {
                SciProject sciProject = new SciProject() { 
                    //
                    RosterId = (int)projectTemplate.RosterId,
                    SciRolesId = projectTemplate.SciRolesId,
                 
                    Tr = projectTemplate.Tr,
                    Ca = projectTemplate.Ca,
                    Ah= projectTemplate.Ah,
                    Credits =projectTemplate.Tr + projectTemplate.Ca + projectTemplate.Ah,
                    ProjectId = projectTemplate.ProjectId
                    
                
                
                
                };
                _context.Add(sciProject);
                await _context.SaveChangesAsync();

                return RedirectToAction("Page5", new
                {
                    ID = projectTemplate.ProjectId,
                    projectName = projectTemplate.ProjectTitle
                });


            }




            LoadPermissions();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> PostPage5Data(SciProjectVM projectTemplate)
        {
            var datos = projectTemplate;
            var query = (from f in _context.SciProjects
                         where f.SciId == projectTemplate.sciPId
                         select f).FirstOrDefault();

            

            try
            {
                if (projectTemplate.ca is null)
                {
                    projectTemplate.ca = 0;

                }
                if (projectTemplate.tr is null)
                {
                    projectTemplate.tr = 0;

                }

                if (projectTemplate.ah is null)
                {
                    projectTemplate.ah = 0;

                }


                string trFormat = string.Format("{0:0.0000}",projectTemplate.tr);
                string caFormat = string.Format("{0:0.0000}", projectTemplate.ca);
                string ahFormat = string.Format("{0:0.0000}", projectTemplate.ah);

                query.SciId = projectTemplate.sciPId;
                query.RosterId = (int)projectTemplate.rosterid;
                
                query.Tr = decimal.Parse(trFormat);
                query.Ca = decimal.Parse(caFormat);
                query.Ah = decimal.Parse(ahFormat);

                
                ;
                query.Credits = query.Tr + query.Ca + query.Ah;
                string creditFormaat = string.Format("{0:0.0000}", query.Credits);
                query.Credits = decimal.Parse(creditFormaat);
                query.SciRolesId= (int)projectTemplate.SciRolesId;

                query.ProjectId = projectTemplate.projectId;

               
               
                

                


                _context.SaveChanges();

            }
            catch
            {
            }
            int id = query.ProjectId.Value;
            bool redirect = true;
            string url = Url.Action("Page5", "Projects", new { id = id });
            return Json(new { redirect = redirect, url = url });
        }


        public async Task<IActionResult> DeletePage5(SciProjectVM sciProjectVM) {

            var datos = sciProjectVM;

            var query = (from f in _context.SciProjects
                         where f.SciId == sciProjectVM.sciPId
                         select f).FirstOrDefault();

            var entity = _context.SciProjects.Find(query.SciId);
            try
            {
                if (entity == null) return NotFound();
                
                _context.SciProjects.Remove(entity);
                _context.SaveChanges();
            }
            catch {
            
            
            
            }

            int id = query.ProjectId.Value;
            bool redirect = true;
            string url = Url.Action("Page5", "Projects", new { id = id });
            return Json(new { redirect = redirect, url = url });
        }



        public async Task<IActionResult> Page6(int? id ) {

            var permisos = permissionService.GetCurrentUserPermissions(User);

            ViewBag.Permissions = permisos;



            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }

            var project = await _context.Projects.FindAsync(id);
            if (project == null)
            {
                return NotFound();
            }
            

            var otherPersonel =( from op in _context.OtherPersonels
                                where op.ProjectId == id
                                select op).ToList();

           

            ProjectFormView projectTemplate = new ProjectFormView()
            {
               otherPersonels= otherPersonel,
               ProjectstatusId =(int)project.ProjectStatusId
            };
            projectTemplate.ProjectNumber = project.ProjectNumber;
            projectTemplate.ProjectId = id.Value;
            if (projectTemplate.PerTime != null)
            {
                var porciento = projectTemplate.PerTime * 100;
            }
            else
            {
                var porciento = 0; // o maneja el caso nulo como corresponda
            }


            //var porciento = projectTemplate.PerTime * 100;

            var location = _context.Locationns
                .OrderBy(l => l.LocationName)
                .ToList();
            _locationsItems = new List<SelectListItem>();
            foreach (var item in location)
            {

                _locationsItems.Add(new SelectListItem
                {
                    Text = item.LocationName,
                    Value = item.LocationId.ToString()
                });
                ViewBag.locationsItems = _locationsItems;


            }

            var rosters = _context.Rosters
                .ToList();
            _rosterItems = new List<SelectListItem>();
            foreach (var item in rosters)
            {
                _rosterItems.Add(new SelectListItem
                {
                    Text = item.RosterName,
                    Value = item.RosterId.ToString()
                });
            }
            ViewBag.rosterItems = _rosterItems;
            ViewData["selectedProjectPI"] = _rosterItems;

            LoadPermissions();

            return View(projectTemplate);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Page6(int? id, Models.Project project,  ProjectFormView projectTemplate) {
            if (ModelState.IsValid) {

                OtherPersonel otherPersonel = new OtherPersonel() {

                    Name = projectTemplate.Name,
                    PerTime= projectTemplate.PerTime,
                    LocationId= projectTemplate.LocationId,
                    RosterId = projectTemplate.RosterId,
                    PersonnelManAdded= projectTemplate.PersonnelManAdded,
                    RoleManAdded= projectTemplate.RoleManAdded,
                    ProjectId= projectTemplate.ProjectId,
                
                
                };
                _context.Add(otherPersonel);
                await _context.SaveChangesAsync();



                return RedirectToAction("Page6", new
                {
                    ID = project.ProjectId,
                    projectName = project.ProjectTitle
                });



            }
            LoadPermissions();
            return View(projectTemplate);



        }



        [HttpPost]
        public async Task<IActionResult> PostPage6Data(OtherPersonnelVM projectTemplate)
        
        {
            
            var datos = projectTemplate;
            
            if (projectTemplate.Opid == 0)
            {
                OtherPersonel otherPersonel = new OtherPersonel()
                {

                    Name = projectTemplate.perName,
                    PerTime = projectTemplate.pertime,
                    LocationId = projectTemplate.locationid,
                    RosterId = projectTemplate.rosterid,

                    ProjectId = projectTemplate.projectId








                };
                _context.Add(otherPersonel);
                await _context.SaveChangesAsync();
                

            }
            else {
                var queryP = (from f in _context.OtherPersonels
                             where f.Opid == projectTemplate.Opid
                             select f).FirstOrDefault();
                try
                {
                    queryP.Opid = projectTemplate.Opid;
                    queryP.Name = projectTemplate.perName;
                         
                    queryP.LocationId = projectTemplate.locationid;
                    queryP.RosterId = projectTemplate.rosterid;
                    queryP.PerTime = projectTemplate.pertime;
                    queryP.PersonnelManAdded = projectTemplate.personnelman;
                    queryP.RoleManAdded = projectTemplate.roleman;
                    queryP.ProjectId = projectTemplate.projectId;
                    _context.SaveChanges();

                }
                catch
                {
                }


            }
            var query = (from f in _context.OtherPersonels
                         where f.Opid == projectTemplate.Opid
                         select f).FirstOrDefault();

            int id = projectTemplate.projectId.Value;
            bool redirect = true;
            string url = Url.Action("Page6", "Projects", new { id = id });
            return Json(new { redirect = redirect, url = url });
        }


        public async Task<IActionResult> DeletePage6(OtherPersonnelVM otherPersonnelVM)
        {

            var datos = otherPersonnelVM;
            var query = (from f in _context.OtherPersonels
                         where f.Opid == otherPersonnelVM.Opid
                         select f).FirstOrDefault();

            var entity = _context.OtherPersonels.Find(query.Opid);
            try
            {
                if (entity == null) return NotFound();

                _context.OtherPersonels.Remove(entity);
                _context.SaveChanges();
            }
            catch
            {



            }

            int id = query.ProjectId.Value;
            bool redirect = true;
            string url = Url.Action("Page6", "Projects", new { id = id });
            return Json(new { redirect = redirect, url = url });
        }




        public async Task<IActionResult> Page7(int? id) {

            var permisos = permissionService.GetCurrentUserPermissions(User);
            LoadPermissions();
            //ViewBag.Permissions = permisos;

            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }

            var project = await _context.Projects.FindAsync(id);
            if (project == null)
            {
                return NotFound();
            }

         

            var grad = _context.GradOptions.ToList();
            _gradItems = new List<SelectListItem>();
            foreach (var item in grad)
            {
                _gradItems.Add(new SelectListItem
                {
                    Text = item.GradOptionName,
                    Value = item.GradoptionId.ToString()
                });
            }
            ViewBag.gradItems = _gradItems;


            var Graduas = (from g in _context.GradAsses
                           where g.ProjectId == id
                           select g).ToList();

            var thesis = _context.ThesisProjects.ToList();
            _thesisItems = new List<SelectListItem>();
            foreach (var item in thesis)
            {
                _thesisItems.Add(new SelectListItem
                {
                    Text = item.OptionName,
                    Value = item.ThesisProjectId.ToString()
                });
            }
            ViewBag.thesisItems = _thesisItems;


            ProjectFormView projectTemplate = new ProjectFormView()
            {
                gradAsses= Graduas,
                ProjectNumber = project.ProjectNumber,
                ProjectstatusId = (int)project.ProjectStatusId
            };
            
            projectTemplate.ProjectId = id.Value;
            
            return View(projectTemplate);


        }


        [HttpPost]
        public async Task<IActionResult> Page7(int? id, Models.Project project, ProjectFormView projectTemplate) {

            LoadPermissions();
            if (ModelState.IsValid)
            {
                GradAss gradAss = new GradAss() { 
                
                    Gname = projectTemplate.Gname,
                    Thesis = projectTemplate.Thesis,
                    StudentId= projectTemplate.StudentId,
                    GradoptionId= projectTemplate.GradoptionId,
                    ProjectId= project.ProjectId,
                    ThesisProjectId= projectTemplate.ThesisProjectId,
                
                };
                _context.Add(gradAss);
                await _context.SaveChangesAsync();
                return RedirectToAction("Page7", new
                {
                    ID = project.ProjectId,
                    projectName = project.ProjectTitle
                });


            }
            

            return View();
        }



        [HttpPost]
        public async Task<IActionResult> PostPage7Data(GradassVM projectTemplate)
        {
            var datos = projectTemplate;
            var query = (from f in _context.GradAsses
                         where f.Gaid == projectTemplate.gradId
                         select f).FirstOrDefault();
            try
            {
                query.Gaid = projectTemplate.gradId;
                query.Gname = projectTemplate.gname;

                query.Thesis = projectTemplate.thesis;
                query.StudentId = projectTemplate.student;
          
               
                query.GradoptionId = projectTemplate.gradoption;
                query.ThesisProjectId = projectTemplate.thesisid;
                query.ProjectId = projectTemplate.projectId;
                _context.SaveChanges();

            }
            catch
            {
            }

            int id = query.ProjectId.Value;
            bool redirect = true;
            string url = Url.Action("Page7", "Projects", new { id = id });
            return Json(new { redirect = redirect, url = url });
        }



        public async Task<IActionResult> DeletePage7(GradassVM gradassVM)
        {

            var datos = gradassVM;
            var query = (from f in _context.GradAsses
                         where f.Gaid == gradassVM.gradId
                         select f).FirstOrDefault();

            var entity = _context.GradAsses.Find(query.Gaid);
            try
            {
                if (entity == null) return NotFound();

                _context.GradAsses.Remove(entity);
                _context.SaveChanges();
            }
            catch
            {



            }

            int id = query.ProjectId.Value;
            bool redirect = true;
            string url = Url.Action("Page7", "Projects", new { id = id });
            return Json(new { redirect = redirect, url = url });
        }





        public async Task<IActionResult> Page8(int? id ) {

            var permisos = permissionService.GetCurrentUserPermissions(User);

            LoadPermissions();



            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }

            var project = await _context.Projects.FindAsync(id);
            if (project == null)
            {
                return NotFound();
            }

           

            var funds = (from fu in _context.Funds
                         .Include(f => f.Substation)
                         where fu.ProjectId == id
                         select fu).ToList();



            var tSalaries = (from fun in _context.Funds
                             where fun.ProjectId == id
                             select fun.Salaries).ToList();

            var tWages = (from fun in _context.Funds
                          where fun.ProjectId == id
                          select fun.Wages).ToList();

            var tBenefits = (from fun in _context.Funds
                             where fun.ProjectId == id
                             select fun.Benefits).ToList();

            var tAssistant = (from fun in _context.Funds
                              where fun.ProjectId == id
                              select fun.Assistant).ToList();

            var tMaterials = (from fun in _context.Funds
                              where fun.ProjectId == id
                              select fun.Materials).ToList();

            var tEquipment = (from fun in _context.Funds
                              where fun.ProjectId == id
                              select fun.Equipment).ToList();

            var tTravel = (from fun in _context.Funds
                           where fun.ProjectId == id
                           select fun.Travel).ToList();


            var tAbroad = (from fun in _context.Funds
                           where fun.ProjectId == id
                           select fun.Abroad).ToList();

            var tSubcontracts = (from fun in _context.Funds
                                 where fun.ProjectId == id
                                 select fun.Subcontracts).ToList();

            var tOthers = (from fun in _context.Funds
                           where fun.ProjectId == id
                           select fun.Others).ToList();

            var tIndirectCosts = (from fun in _context.Funds
                                  where fun.ProjectId == id
                                  select fun.IndirectCosts).ToList();

            var tTotalAmount = (from fun in _context.Funds
                                where fun.ProjectId == id
                                select fun.TotalAmount).ToList();

            

            var location = _context.Substacions
                .OrderBy(s => s.SubStationName)
                .ToList();
            _substationsItems = new List<SelectListItem>();
            foreach (var item in location)
            {

                _substationsItems.Add(new SelectListItem
                {
                    Text = item.SubStationName,
                    Value = item.SubstationId.ToString()
                });
                ViewBag.substationsItems = _substationsItems;


            }
            ProjectFormView projectTemplate = new ProjectFormView()
            {
                ProjectNumber = project.ProjectNumber,
                Fundss = funds,
                TSalaries = tSalaries.Sum(),
                TWages = tWages.Sum(),
                TBenefits= tBenefits.Sum(),
                TAssistant= tAssistant.Sum(),
                TMaterials= tMaterials.Sum(),
                TEquipment= tEquipment.Sum(),
                TTravel = tTravel.Sum(),
                TAbroad = tAbroad.Sum(),
                TSubcontracts= tSubcontracts.Sum(),
                TOthers= tOthers.Sum(),
                TIndirectCosts= tIndirectCosts.Sum(),
                TTotalAmount= tTotalAmount.Sum(),
                ProjectstatusId = (int)project.ProjectStatusId,
                

            };

            
            projectTemplate.ProjectId = id.Value;
            
            return View(projectTemplate);

        }




        [HttpPost]
        public async Task<IActionResult> Page8(int? id, Models.Project project, ProjectFormView projectTemplate) {
            if(ModelState.IsValid)
            {
                


                Fund fund = new Fund()
                {
                  //LocationId = (int)projectTemplate.LocationId,
                  SubstationId = (int)projectTemplate.SubStationId,
                  Salaries= projectTemplate.Salaries,
                  Wages = projectTemplate.Wages,
                  Subcontracts= projectTemplate.Subcontracts,
                  Benefits= projectTemplate.Benefits,
                  Assistant= projectTemplate.Assistant,
                  Materials= projectTemplate.Materials,
                  Equipment= projectTemplate.Equipment,
                  Travel = projectTemplate.Travel,
                  Abroad= projectTemplate.Abroad,
                  Others= projectTemplate.Others,
                  Ufisaccount= projectTemplate.Ufisaccount,
                  IndirectCosts= projectTemplate.IndirectCosts,
                  TotalAmount = projectTemplate.Salaries + projectTemplate.Wages + projectTemplate.Subcontracts + projectTemplate.Benefits + projectTemplate.Assistant +projectTemplate.Materials +
                    projectTemplate.Equipment +projectTemplate.Travel+projectTemplate.Abroad+projectTemplate.Others+projectTemplate.IndirectCosts,
                  ProjectId= project.ProjectId




                };
                _context.Add(fund);
                await _context.SaveChangesAsync();

                return RedirectToAction("Page8", new
                {
                    ID = project.ProjectId,
                    projectName = project.ProjectTitle
                });

            }





            return View();
        }

        [HttpPost]
        public async Task<IActionResult> PostPage8Data(FundVM datos)
        {
            //var datos = projectTemplate;
            var query = (from f in _context.Funds
                         where f.FundId == datos.fundId
                         select f).FirstOrDefault();
            try
            {
                query.FundId = datos.fundId;
                //query.LocationId = int.Parse( datos.LocationId);
                query.SubstationId = int.Parse(datos.SubstationId);
                query.Salaries = datos.salaries;
                query.Wages = datos.wages;
                query.Benefits = datos.benefit;
                query.Assistant = datos.assistant;
                query.Materials = datos.materials;
                query.Equipment = datos.equipment;
                query.Travel = datos.travel;
                query.Abroad= datos.abroad;
                query.Subcontracts = datos.subcontract;
                query.Others = datos.others;
                
                query.IndirectCosts = datos.indirectcosts;
                query.ProjectId = datos.projectId;
                query.TotalAmount = datos.salaries + datos.wages + datos.subcontract + datos.benefit + datos.assistant + datos.materials +
                    datos.equipment + datos.travel + datos.abroad + datos.others + datos.indirectcosts;
                _context.SaveChanges();

            }
            catch
            {
            }

            int id = query.ProjectId;
            bool redirect = true;
            string url = Url.Action("Page8", "Projects", new { id = id });
            return Json(new { redirect = redirect, url = url });
        }


        public async Task<IActionResult> DeletePage8(FundVM fundVM)
        {

            var datos = fundVM;
            var query = (from f in _context.Funds
                         where f.FundId == fundVM.fundId
                         select f).FirstOrDefault();

            var entity = _context.Funds.Find(query.FundId);
            try
            {
                if (entity == null) return NotFound();

                _context.Funds.Remove(entity);
                _context.SaveChanges();
            }
            catch
            {



            }

            int id = query.ProjectId;
            bool redirect = true;
            string url = Url.Action("Page8", "Projects", new { id = id });
            return Json(new { redirect = redirect, url = url });
        }




        // Workplan Page 9>
        [HttpGet]
        public async Task<IActionResult> Page9(int? id)
        {
            LoadPermissions();

            if (id == null || _context.Projects == null)
                return NotFound();

            var project = await _context.Projects.FirstOrDefaultAsync(p => p.ProjectId == id);
            if (project == null)
                return NotFound();

            var projectViewModel = new ProjectViewModel
            {
                ProjectId = project.ProjectId,
                ProjectNumber = project.ProjectNumber,
                Impact = project.Impact,
                Salaries = project.Salaries,
                Benefits = project.Benefits,
                Assistant = project.Assistant,
                Materials = project.Materials,
                Equipment = project.Equipment,
                Travel = project.Travel,
                Abroad = project.Abroad,
                Others = project.Others,
                Wages = project.Wages,
                Subcontracts = project.Subcontracts,
                IndirectCosts = project.IndirectCosts,
                oProject = project
            };

            return View(projectViewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Page9(ProjectViewModel projectTemplate)
        {
            LoadPermissions();

            if (projectTemplate == null || projectTemplate.ProjectId <= 0)
                return NotFound();

            // Busca directamente en Projects por ID
            var project = await _context.Projects
                .FirstOrDefaultAsync(p => p.ProjectId == projectTemplate.ProjectId);

            if (project == null)
                return NotFound();

            // Asigna directamente sobre la entidad Project
            project.Impact = projectTemplate.Impact;
            project.Salaries = projectTemplate.Salaries;
            project.Benefits = projectTemplate.Benefits;
            project.Assistant = projectTemplate.Assistant;
            project.Materials = projectTemplate.Materials;
            project.Equipment = projectTemplate.Equipment;
            project.Travel = projectTemplate.Travel;
            project.Abroad = projectTemplate.Abroad;
            project.Others = projectTemplate.Others;
            project.Wages = projectTemplate.Wages;
            project.Subcontracts = projectTemplate.Subcontracts;
            project.IndirectCosts = projectTemplate.IndirectCosts;
            project.ProjectStatusId = 2;
            project.LastUpdate = DateTime.Now;

            // Guarda directamente — EF trackea el objeto y hace UPDATE
            await _context.SaveChangesAsync();

            TempData["Success"] = "Budget saved successfully.";
            return RedirectToAction(nameof(Page9), new { id = project.ProjectId });
        }

        #endregion

        #region Comments

        public async Task<IActionResult> Page10(int? id)
        {
            var permisos = permissionService.GetCurrentUserPermissions(User);

            ViewBag.Permissions = permisos;


            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }
            var rosters = _context.Rosters.ToList();
            _rosterItems = new List<SelectListItem>();
            foreach (var item in rosters)
            {
                _rosterItems.Add(new SelectListItem
                {
                    Text = item.RosterName,
                    Value = item.RosterId.ToString()
                });
            }
            ViewBag.rosterItems = _rosterItems;

            var project = await _context.Projects.FindAsync(id);
            if (project == null)
            {
                return NotFound();
            }

            var projectNotes = ( from pno in _context.ProjectNotes
                                 where pno.ProjectId == id
                                 select pno).ToList();

            var roles = _context.Roles.ToList();
            var _roleItems = new List<SelectListItem>();
            foreach (var item in roles) {
                _roleItems.Add(new SelectListItem
                {
                    Text = item.Rname,
                    Value = item.RolesId.ToString()



                });
                    
                    
                    
            }
            ViewBag.roleItems = _roleItems;
            ProjectFormView projectViewModel = new ProjectFormView() { 
                ProjectNumber = project.ProjectNumber, 
                projectNotes= projectNotes
                ,
                oProject = project


            };

            projectViewModel.ProjectId = id.Value;

            LoadPermissions();
            return View(projectViewModel);

        }

        [HttpPost]
        public async Task<IActionResult> Page10(int? id,  ProjectFormView projectForm)
        {
            if (ModelState.IsValid)
            {
                var email = HttpContext.User.FindAll(ClaimTypes.Email).Select(r => r.Value).FirstOrDefault();

                var roleId = int.Parse(projectForm.UserRole); 

                var selectedRole = await _context.Roles
                                   .Where(r => r.RolesId == roleId)
                                   .Select(r => r.Rname)
                                   .FirstOrDefaultAsync();


                ProjectNote notes = new ProjectNote()
                {
                    Comment = projectForm.Comment,
                    Username = User.Identity.Name,
                    Roles = HttpContext.User.FindAll(ClaimTypes.Role).Select(r => r.Value).FirstOrDefault(),
                    //UserRole = selectedRole,
                    LastUpdate = DateTime.Now,
                    ProjectId = id,
                    

                };
                _context.Add(notes);
                await _context.SaveChangesAsync();

                return RedirectToAction("Page10", new
                {
                    ID = id,
                    
                });


                

            



            }
            return View();
        }

        //Department Director Comments

        [HttpPost]
        public async Task<IActionResult> Page10DDPost(ProjectNotesVM projectNotesVM) {

            var datos = projectNotesVM;

            var query = (from p in _context.ProjectNotes
                         where p.ProjectNotesId == projectNotesVM.commentId
                         select p).FirstOrDefault();
            try {

                query.DepartmentDirectorComments = projectNotesVM.DepartmentDirector;
                _context.SaveChanges();





            } catch {
            
  
            
            }
      


            return Ok();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateNote(int projectNotesId, int projectId, string comment, string userRole)
        {
            // 1. Validar que el ID llegue correctamente
            if (projectNotesId <= 0)
                return Json(new { success = false, message = "Invalid note ID." });

            var note = await _context.ProjectNotes
                .FirstOrDefaultAsync(n => n.ProjectNotesId == projectNotesId && n.ProjectId == projectId);

            if (note == null)
                return Json(new { success = false, message = "Note not found." });

            // 2. Parsear el rol del PARÁMETRO que viene del form, no del note guardado
            string selectedRole = note.UserRole; // fallback al valor actual
            if (!string.IsNullOrEmpty(userRole) && int.TryParse(userRole, out int roleId))
            {
                selectedRole = await _context.Roles
                                   .Where(r => r.RolesId == roleId)
                                   .Select(r => r.Rname)
                                   .FirstOrDefaultAsync() ?? note.UserRole;
            }

            // 3. Actualizar los campos (EF Core trackea el objeto, SaveChanges hace el UPDATE)
            note.Comment = comment;
            note.UserRole = selectedRole;
            note.LastUpdate = DateTime.UtcNow;

            // 4. Explícitamente marcar como modificado (evita que EF Core lo ignore)
            _context.Entry(note).State = EntityState.Modified;

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Note updated successfully." });
        }


        [HttpPost]
        public async Task<IActionResult> Page10DCommentPost(ProjectNotesVM projectNotesVM)
        {

            var datos = projectNotesVM;

            var query = (from p in _context.ProjectNotes
                         where p.ProjectNotesId == projectNotesVM.commentId
                         select p).FirstOrDefault();
            try
            {

                query.DeanComments = projectNotesVM.DeanComments;
                _context.SaveChanges();





            }
            catch
            {
            }








            return Ok();
        }



        //Administrator Comments Page....

        public async Task<IActionResult> Page11(int? id) {

            var permisos = permissionService.GetCurrentUserPermissions(User);

            ViewBag.Permissions = permisos;



            if (id == null || _context.Projects == null)
            {
                return NotFound();
            }

            var project = await _context.Projects.FindAsync(id);
            if (project == null)
            {
                return NotFound();
            }


            var AdminNotes = (from ad in _context.AdminOfficerComments
                              where ad.ProjectId == id
                              select ad).ToList();

            var roles = _context.Roles.ToList();
            var _roleItems = new List<SelectListItem>();
            foreach (var item in roles)
            {
                _roleItems.Add(new SelectListItem
                {
                    Text = item.Rname,
                    Value = item.RolesId.ToString()



                });



            }

            ViewBag.roleItems = _roleItems;
            ProjectFormView projectFormView = new ProjectFormView
            {
                ProjectNumber = project.ProjectNumber,
                AdminOfficerComments = AdminNotes,
                oProject = project   
            };
            projectFormView.ProjectId = id.Value;


            LoadPermissions();
            return View(projectFormView);
        }


        [HttpPost]
        public async Task<IActionResult> Page11(int? id, ProjectFormView projectTemplate) {



            

            var roleId = int.Parse(projectTemplate.UserRole);

            var selectedRole = await _context.Roles
                               .Where(r => r.RolesId == roleId)
                               .Select(r => r.Rname)
                               .FirstOrDefaultAsync();


            if (ModelState.IsValid) {

                AdminOfficerComment Admin = new AdminOfficerComment()
                {
                    AdComments = projectTemplate.AdComments,
                    ProjectVigency = projectTemplate.ProjectVigency,
                    ReviewDate = projectTemplate.ReviewDate,
                    WorkplanQuantity= projectTemplate.WorkplanQuantity,
                    FundsComments= projectTemplate.FundsComments,
                    ProjectId= projectTemplate.ProjectId,
                    UserRole = selectedRole,
                    
                    
                    


                };

                _context.Add(Admin);
                await _context.SaveChangesAsync();
            }



            return View();
        }


        [HttpPost]
        public async Task<IActionResult> Page11Post(CommentsVM template)
        {
            int id = int.Parse(template.projectId);
            bool redirect = true;
            string url = Url.Action("Page11", "Projects", new { id = id });

            var roleId = int.Parse(template.userRole);

            var selectedRole = await _context.Roles
                               .Where(r => r.RolesId == roleId)
                               .Select(r => r.Rname)
                               .FirstOrDefaultAsync();

            try
            {
                AdminOfficerComment Comments = new AdminOfficerComment() { 
                
                    AdComments = template.adComments,
                    ProjectId = id
                    , ReviewDate = template.reviewDate,
                    ProjectVigency= template.projectVigency,
                    WorkplanQuantity = template.workplanQuantity,
                    FundsComments= template.fundsComments,
                    Username = User.Identity.Name,
                    UserRole= selectedRole




                };
                _context.Add(Comments);

                 _context.SaveChanges();

            }
            catch
            {

            }


            return Json(new { redirect = redirect, url = url });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateAdminNote(
             int adminOfficerCommentsId,
             int projectId,
             string adComments,
             string projectVigency,
             string reviewDate,
             string workplanQuantity,
             string fundsComments,
             string userRole)
        {

            var roleId = int.Parse(userRole);

            var selectedRole = await _context.Roles
                               .Where(r => r.RolesId == roleId)
                               .Select(r => r.Rname)
                               .FirstOrDefaultAsync();
            try
            {
                var note = await _context.AdminOfficerComments
                    .FirstOrDefaultAsync(n => n.AdminOfficerCommentsId == adminOfficerCommentsId
                                           && n.ProjectId == projectId);

                if (note == null)
                    return Json(new { redirect = false, message = $"Not found. ID={adminOfficerCommentsId}" });

                note.AdComments = adComments;
                note.WorkplanQuantity = workplanQuantity;
                note.FundsComments = fundsComments;
                note.UserRole = selectedRole;
                note.Username = User.Identity.Name;
                note.ProjectVigency = DateTime.TryParse(projectVigency, out var v) ? v : (DateTime?)null;
                note.ReviewDate = DateTime.TryParse(reviewDate, out var r) ? r : (DateTime?)null;

                _context.SaveChanges();
            }
            catch (Exception ex)
            {
                return Json(new { redirect = false, message = ex.Message });
            }
            string url = Url.Action("Page11", "Projects", new { id = projectId });
            return Json(new { redirect = true, url = url });
        }








        #endregion



        #region Reports

        public async Task<IActionResult> ProjectReview(int id)
        {
            if (_context.Projects == null)
                return NotFound();

            var project = await _context.Projects
                .Include(p => p.Comm)
                .Include(p => p.Department)
                .Include(p => p.FiscalYear)
                .Include(p => p.ProjectStatus)
                .Include(p => p.ProgramArea)
                .Include(p => p.Porganizations)
                .Include(p => p.Roster)
                .Include(p => p.SubStation)
                .Include(p => p.FundType)
                .Include(p => p.ProjectApprovalHistories)
                .Include(p=> p.ProjectNotes)
                .Include(p=> p.AdminOfficerComments)
                .FirstOrDefaultAsync(p => p.ProjectId == id);

            if (project == null)
                return NotFound();

            var template = new ProjectFormView
            {
                ProjectNumber = project.ProjectNumber,
                ProjectId = project.ProjectId,
                CommId = project.CommId,
                RosterId = project.RosterId,
                ProgramAreaId = project.ProgramAreaId,
                PorganizationsId = project.PorganizationsId,
                Roster = project.Roster,
                ContractNumber = project.ContractNumber,
                Orcid = project.Orcid,
                Substation = project.Substation,
                Projects = project,
                //projects = new List<Project> { project },
                ProjectTitle = project.ProjectTitle,
                ProjectApprovalHistories = project.ProjectApprovalHistories,
                projectNotes = project.ProjectNotes,
                AdminOfficerComments = project.AdminOfficerComments,
                Department = project.Department,
                fieldsWork = await _context.FieldWorks.
                Include( f => f.Fieldoption )
                .Include(f => f.Location)
                .Where(f => f.ProjectId == id).ToListAsync(),

                laboratories = await _context.Laboratories.Where(l => l.ProjectId == id).ToListAsync(),

                sciProjects = await _context.SciProjects
                .Include(s => s.Roster)
                .Include(s => s.SciRoles)
                .Where(s => s.ProjectId == id).ToListAsync(),

                otherPersonels = await _context.OtherPersonels
                .Include(op => op.Location)
                .Where(op => op.ProjectId == id).ToListAsync(),
                gradAsses = await _context.GradAsses
                .Include(g => g.Gradoption)
                .Include(g => g.ThesisProject)

                .Where(g => g.ProjectId == id).ToListAsync(),
                Fundss = await _context.Funds
                .Include(fu => fu.Substation)
                //.Include(fu => fu.Location)
                .Where(fu => fu.ProjectId == id).ToListAsync()
                
            };
            LoadPermissions();
            return View(template);
        }

        #endregion





        #region approve/reject

        //[HttpPost]
        //public async Task<IActionResult> SubmitForReview(int id)
        //{
        //    var project = await _context.Projects.FindAsync(id);

        //    if (project == null)
        //        return NotFound();

        //    // Solo Draft o Rejected pueden enviarse
        //    if (project.WorkflowStatus != ProjectWorkflowStatus.Draft &&
        //        project.WorkflowStatus != ProjectWorkflowStatus.Rejected)
        //        return Forbid();

        //    // 🔒 CAMBIO DE ESTADO (ACTIVA EL BLOQUEO GLOBAL)
        //    project.WorkflowStatus = ProjectWorkflowStatus.InReview;

        //    // 🧾 HISTORIAL
        //    _context.ProjectApprovalHistories.Add(new ProjectApprovalHistory
        //    {
        //        ProjectId = id,
        //        IdentityUserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
        //        UserName = User.Identity.Name,
        //        RoleName = User.FindFirstValue(ClaimTypes.Role),
        //        Action = ApprovalAction.Submitted,
        //        Comment = "Project submitted for approval",
        //        ActionDateUtc = DateTime.UtcNow
        //    });

        //    await _context.SaveChangesAsync();

        //    // 🔔 NOTIFICACIÓN (TEMPORAL - SOLO UNA VEZ)
        //    TempData["SuccessMessage"] = "El proyecto fue enviado a aprobación. Ya no puedes editarlo.";

        //    // 🚫 REDIRECCIÓN FORZADA
        //    return Json(new { redirect = true, url = Url.Action("Index", "Projects") });
        //}


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitForReview(int ProjectId)
        {
            var project = await _context.Projects
                .Include(p => p.ProjectApprovalHistories)
                .FirstOrDefaultAsync(p => p.ProjectId == ProjectId);

            if (project == null)
                return Json(new { redirect = false, error = "Project not found." });

            var allowedStatuses = new int?[] { 1, 2, 6, 10 };
            if (!allowedStatuses.Contains(project.ProjectStatusId))
                return Json(new { redirect = false, error = "Project cannot be submitted in its current status." });

            var userEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;
            var roleName = User.IsInRole("PI") ? "PI" : User.IsInRole("CO-PI") ? "CO-PI" : "PI";

            project.ProjectStatusId = 3;
            project.WorkflowStatus = ProjectWorkflowStatus.InReview;

            _approvalService.RecordHistory(
                project, ProjectId,
                "Project submitted for Department Director review.",
                roleName, 3,
                ProjectApprovalHistory.ApprovalAction.Submitted,
                User);

            await _context.SaveChangesAsync();

            return Json(new { redirect = true, url = Url.Action("Index", "Projects") });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int projectId, string comment)
        {
            var project = await _context.Projects
                .Include(p => p.ProjectApprovalHistories)
                .FirstOrDefaultAsync(p => p.ProjectId == projectId);

            if (project == null)
                return Json(new { success = false, message = "Project not found." });

            if (ProjectApprovalService.IsTerminalStatus(project.ProjectStatusId))
                return Json(new { success = false, message = "This project is already fully approved." });

            var stage = _approvalService.GetStageConfig(project.ProjectStatusId);
            if (stage == null)
                return Json(new { success = false, message = "Project is not in an approvable status." });

            // ── Role check ───────────────────────────────────────────────────────
            if (!_roleService.UserHasRole(User, stage.RequiredRole))
                return Json(new
                {
                    success = false,
                    message = $"Only '{stage.RequiredRole}' can approve at this stage.",
                    requiredRole = stage.RequiredRole,
                    currentRoles = _roleService.GetUserRoles(User)
                });

            // ── Block only if THIS user already approved this stage ──────────────
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var alreadyDone = await _approvalService.UserAlreadyProcessedStageAsync(
                projectId,
                currentUserId!,
                ProjectApprovalHistory.ApprovalAction.Approved,
                stage.ApproveStatusId);

            if (alreadyDone)
                return Json(new { success = false, message = "You have already approved this stage." });

            // ── Apply ────────────────────────────────────────────────────────────
            project.ProjectStatusId = stage.ApproveStatusId;
            project.WorkflowStatus = stage.ApproveWorkflowStatus;

            _approvalService.RecordHistory(
                project, projectId,
                comment ?? $"Approved by {stage.RequiredRole}.",
                stage.RequiredRole,
                stage.ApproveStatusId,
                ProjectApprovalHistory.ApprovalAction.Approved,
                User);

            await _context.SaveChangesAsync();

            var message = stage.ApproveStatusId switch
            {
                5 => "Stage 1 approved. Pending Research Program Officer review.",
                7 => "Stage 2 approved. Pending Research Director final review.",
                9 => "Project fully approved by all 3 stages!",
                _ => "Approved successfully."
            };

            return Json(new
            {
                success = true,
                fullyApproved = stage.ApproveStatusId == 9,
                message,
                approvedByRole = stage.RequiredRole
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int projectId, string comment)
        {
            // ── 1. Load project ──────────────────────────────────────────────────
            var project = await _context.Projects
                .Include(p => p.ProjectApprovalHistories)
                .FirstOrDefaultAsync(p => p.ProjectId == projectId);

            if (project == null)
                return Json(new { success = false, message = "Project not found." });

            // ── 2. Block if terminal ─────────────────────────────────────────────
            if (ProjectApprovalService.IsTerminalStatus(project.ProjectStatusId))
                return Json(new { success = false, message = "This project is already fully approved. No further actions are allowed." });

            // ── 3. Get stage config ──────────────────────────────────────────────
            var stage = _approvalService.GetStageConfig(project.ProjectStatusId);
            if (stage == null)
                return Json(new { success = false, message = "Project is not in a rejectable status." });

            // ── 4. Validate role ─────────────────────────────────────────────────
            if (!_roleService.UserHasRole(User, stage.RequiredRole))
                return Json(new
                {
                    success = false,
                    message = $"Only '{stage.RequiredRole}' can reject at this stage.",
                    requiredRole = stage.RequiredRole,
                    currentRoles = _roleService.GetUserRoles(User)
                });

            // ── 5. Block only if THIS user already rejected this stage ───────────
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var alreadyDone = await _approvalService.UserAlreadyProcessedStageAsync(
                projectId,
                currentUserId!,
                ProjectApprovalHistory.ApprovalAction.Rejected,
                stage.RejectStatusId);

            if (alreadyDone)
                return Json(new { success = false, message = "You have already rejected this stage." });

            // ── 6. Apply state change ────────────────────────────────────────────
            project.ProjectStatusId = stage.RejectStatusId;
            project.WorkflowStatus = stage.RejectWorkflowStatus;

            _approvalService.RecordHistory(
                project, projectId,
                comment ?? $"Rejected by {stage.RequiredRole}.",
                stage.RequiredRole,
                stage.RejectStatusId,
                ProjectApprovalHistory.ApprovalAction.Rejected,
                User);

            await _context.SaveChangesAsync();

            // ── 7. Response ──────────────────────────────────────────────────────
            var message = stage.RejectStatusId switch
            {
                6 => "Project rejected. PI can resubmit.",
                10 => "Project rejected at final stage. PI can resubmit.",
                _ => "Project rejected."
            };

            return Json(new
            {
                success = true,
                message,
                rejectedByRole = stage.RequiredRole
            });
        }
        private bool CanEditProject(Models.Project project)
        {
            return project.WorkflowStatus == ProjectWorkflowStatus.Draft ||
                   project.WorkflowStatus == ProjectWorkflowStatus.Rejected;
        }



        #endregion

        #region rolecheck
        private HashSet<string> GetCurrentUserRoles()
        {
            var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (User?.Claims == null)
                return roles;

            foreach (var claim in User.Claims)
            {
                if (claim.Type == ClaimTypes.Role || claim.Type == "role" || claim.Type == "roles")
                {
                    if (string.IsNullOrWhiteSpace(claim.Value))
                        continue;

                    var splitRoles = claim.Value
                        .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(r => r.Trim());

                    foreach (var role in splitRoles)
                    {
                        if (!string.IsNullOrWhiteSpace(role))
                            roles.Add(role);
                    }
                }
            }

            return roles;
        }

        private bool UserHasRequiredRole(string requiredRole)
        {
            if (string.IsNullOrWhiteSpace(requiredRole))
                return false;

            if (User.IsInRole(requiredRole))
                return true;

            var roles = GetCurrentUserRoles();
            return roles.Contains(requiredRole.Trim());
        }

        private void AddApprovalHistory(
            Models.Project project,
            int projectId,
            string actionComment,
            string roleName,
            int newProjectStatusId,
            string userId,
            string userEmail)
        {
            project.ProjectApprovalHistories ??= new List<ProjectApprovalHistory>();

            project.ProjectApprovalHistories.Add(new ProjectApprovalHistory
            {
                ProjectId = projectId,
                Action = ProjectApprovalHistory.ApprovalAction.Approved,
                Comment = actionComment,
                ActionDateUtc = DateTime.UtcNow,
                IdentityUserId = userId,
                UserName = User.Identity?.Name,
                UserEmail = userEmail,
                RoleName = roleName,
                ProjectStatusId = newProjectStatusId
            });
        }
        #endregion


        [HttpGet]
        public IActionResult DescargarManual()
        {
            // Obtiene la ruta física de wwwroot de forma dinámica
            string webRootPath = _hostEnvironment.WebRootPath;
            string fileName = "Instructivo_Plataforma_Workplan_v1.pdf";
            string filePath = Path.Combine(webRootPath, "docs", fileName);

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound("El manual no se encuentra en el servidor.");
            }

            // "application/pdf" es el tipo de archivo
            // El tercer parámetro es el nombre con el que se guardará en la PC del usuario
            return PhysicalFile(filePath, "application/pdf", "Manual_Usuario_WorkPlan_EEA.pdf");
        }

    }


}
