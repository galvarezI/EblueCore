using EblueWorkPlan.Models;
using EblueWorkPlan.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EblueWorkPlan.Services
{
    public interface IProjectFilterService
    {
        IQueryable<Project> GetFilteredProjects(ClaimsPrincipal user, ProjectFilterRequest filter);
    }

    public class ProjectFilterService : IProjectFilterService
    {
        private readonly WorkplandbContext _context;
        private readonly PermissionAccessService _accessService;

        public ProjectFilterService(WorkplandbContext context, PermissionAccessService accessService)
        {
            _context = context;
            _accessService = accessService;
        }

        public IQueryable<Project> GetFilteredProjects(ClaimsPrincipal user, ProjectFilterRequest filter)
        {
            // 1. Empezamos con la base de seguridad que ya tienes
            var query = _accessService.FilterProjectsForUser(user);

            // 2. REGLA: No ocultar proyectos "Submitted" (ProjectStatusId == 3)
            // Modificamos la lógica para que ignore el bloqueo de "InReview" si es Status 3
            query = query.Where(p =>
                p.ProjectStatusId == 3 || p.ProjectStatusId >= 3 || // Siempre visible si es Submitted
                p.WorkflowStatus != ProjectWorkflowStatus.InReview ||
                user.IsInRole("Research Director or Representative") ||
                user.IsInRole("Research Substation Administrator") ||
                user.IsInRole("Department Director") ||
                user.IsInRole("Research Program Officer")
            );

            // 3. REGLA: Filtro por Departamento para "Department Director" desde Roster
            if (user.IsInRole("Department Director"))
            {
                var userEmail = user.FindFirstValue(ClaimTypes.Email) ?? user.Identity.Name;

                // Buscamos los departamentos asociados a este usuario en el Roster
                var allowedDepartmentIds = _context.Rosters
                    .Where(r => r.Email == userEmail && r.DepartmentId.HasValue)
                    .Select(r => r.DepartmentId.Value)
                    .ToList();

                if (allowedDepartmentIds.Any())
                {
                    query = query.Where(p => p.DepartmentId.HasValue && allowedDepartmentIds.Contains(p.DepartmentId.Value));
                }
                else
                {
                    // Si es Director pero no tiene Dept asigando, no ve nada o solo lo suyo
                    // Por seguridad, limitamos a lista vacía si no hay relación en Roster
                    query = query.Where(p => false);
                }
            }

            // 4. Filtros opcionales del formulario (SI seleccionó algo en la UI)
            if (!string.IsNullOrEmpty(filter.SearchTerm))
            {
                query = query.Where(p => p.ProjectTitle.Contains(filter.SearchTerm) || p.ProjectNumber.Contains(filter.SearchTerm));
            }

            if (filter.StatusId.HasValue)
            {
                query = query.Where(p => p.ProjectStatusId == filter.StatusId);
            }

            if (filter.FiscalYearId.HasValue)
            {
                query = query.Where(p => p.FiscalYearId == filter.FiscalYearId);
            }

            // Retornamos el query con los Includes necesarios para la vista Index
            return query
                .Include(p => p.Department)
                .Include(p => p.ProjectStatus)
                .Include(p => p.FiscalYear)
                .Include(p => p.Roster);
        }
    }
}