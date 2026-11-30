using EblueWorkPlan.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace EblueWorkPlan.Services
{
    public class PermissionService
    {
        private readonly WorkplandbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public PermissionService(
            WorkplandbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // 1. RoleId del usuario Identity actual
        //public string? GetCurrentUserRoleId(ClaimsPrincipal user)
        //{
        //    var userId = _userManager.GetUserId(user);

        //    if (userId == null) return null;

        //    return _context.UserRoles
        //        .Where(x => x.UserId == userId)
        //        .Select(x => x.RoleId)
        //        .FirstOrDefault();
        //}


        public List<string> GetCurrentUserRoleIds(ClaimsPrincipal user)
        {
            var userId = _userManager.GetUserId(user);

            if (userId == null)
                return new List<string>();

            return _context.UserRoles
                .Where(x => x.UserId == userId)
                .Select(x => x.RoleId)
                .ToList();
        }

        // 2. Permisos del rol (tabla Permissions)
        public Permissions GetPermissionsForRole(string? roleId)
        {
            if (string.IsNullOrEmpty(roleId))
                return new Permissions(); // vacío

            return _context.Permissions
                       .FirstOrDefault(p => p.RoleId == roleId)
                   ?? new Permissions();
        }

        // 3. RosterId asociado al usuario Identity (por Email)
        //public int? GetRosterIdForIdentity(ClaimsPrincipal user)
        //{
        //    var identityUser = _userManager.GetUserAsync(user).Result;
        //    if (identityUser == null) return null;

        //    var email = identityUser.Email;
        //    if (string.IsNullOrEmpty(email)) return null;

        //    return _context.Rosters
        //        .Where(r => r.Email == email)
        //        .Select(r => (int?)r.RosterId)
        //        .FirstOrDefault();
        //}
        public Permissions GetCurrentUserPermissions(ClaimsPrincipal user)
        {
            var roleIds = GetCurrentUserRoleIds(user);

            if (!roleIds.Any())
                return new Permissions();

            var permisosRoles = _context.Permissions
                .Where(p => roleIds.Contains(p.RoleId))
                .ToList();

            var permisosFinal = new Permissions();

            foreach (var p in permisosRoles)
            {
                permisosFinal.PuedeCrear |= p.PuedeCrear;
                permisosFinal.PuedeEditar |= p.PuedeEditar;
                permisosFinal.PuedeEliminar |= p.PuedeEliminar;
                permisosFinal.PuedeVer |= p.PuedeVer;
                permisosFinal.PuedeAprobar |= p.PuedeAprobar;
                permisosFinal.PuedeRechazar |= p.PuedeRechazar;
                permisosFinal.PuedeComentar |= p.PuedeComentar;
                permisosFinal.PuedeAsignarRoles |= p.PuedeAsignarRoles;
                permisosFinal.PuedeAdministrarTodo |= p.PuedeAdministrarTodo;
                permisosFinal.PuedeReenviar |= p.PuedeReenviar;
                permisosFinal.PuedeModificarTrasRechazo |= p.PuedeModificarTrasRechazo;
            }

            return permisosFinal;
        }




        public int? GetRosterIdForIdentity(ClaimsPrincipal user)
        {
            var email = _userManager.GetEmailAsync(
                            _userManager.GetUserAsync(user).Result).Result;

            return _context.Rosters
                .Where(r => r.Email == email)
                .Select(r => (int?)r.RosterId)
                .FirstOrDefault();
        }


        // 4. Verifica si el usuario está en SciProjects (Page5)
        public bool HasSciAccess(int projectId, ClaimsPrincipal user)
        {
            var rosterId = GetRosterIdForIdentity(user);
            if (rosterId == null) return false;

            return _context.SciProjects
                .Any(sp => sp.ProjectId == projectId && sp.RosterId == rosterId);
        }

        // 5. Verifica si es PI del proyecto (Project.RosterId)
        public bool IsProjectPI(int projectId, ClaimsPrincipal user)
        {
            var rosterId = GetRosterIdForIdentity(user);
            if (rosterId == null) return false;

            var project = _context.Projects
                .FirstOrDefault(p => p.ProjectId == projectId);

            if (project == null) return false;

            return project.RosterId == rosterId;
        }

        // 6. Regla central de acceso para un proyecto
        public bool CanViewProject(int projectId, ClaimsPrincipal user)
        {

            // 1. Roles administrativos siempre pueden ver
            if (user.IsInRole("Research Director or Representative") ||
                user.IsInRole("Research Substation Administrator") ||
                user.IsInRole("Department Director") ||
                user.IsInRole("Research Program Officer"))
                return true;



            // 1. Verificar si es PI del proyecto
            if (IsProjectPI(projectId, user))
                return true;

            // 2. Verificar si fue asignado en Page5 (SciProjects)
            if (HasSciAccess(projectId, user))
                return true;

            // 3. En cualquier otro caso, NO TIENE PERMISO
            return false;
        }

        public async Task<int?> GetDepartmentIdForIdentityAsync(ClaimsPrincipal user)
        {
            var identityUser = await _userManager.GetUserAsync(user);
            var email = identityUser?.Email;
            if (string.IsNullOrEmpty(email)) return null;

            return await _context.Rosters
                .Where(r => r.Email == email)
                .Select(r => (int?)r.DepartmentId)
                .FirstOrDefaultAsync();
        }

        public async Task<(bool IsDirector, int? DepartmentId)> GetDirectorDepartmentAsync(ClaimsPrincipal user)
        {
            var identityUser = await _userManager.GetUserAsync(user);
            if (identityUser == null)
                return (false, null);

            var roleNames = await _userManager.GetRolesAsync(identityUser);

            const string suffix = "(Department Director)";

            var departmentRoleName = roleNames.FirstOrDefault(r =>
                r.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));

            if (departmentRoleName == null)
                return (false, null); // no tiene ningún rol de este tipo

            var departmentName = departmentRoleName
                .Substring(0, departmentRoleName.Length - suffix.Length)
                .Trim();

            var departmentId = _context.Departments
                .Where(d => d.DepartmentName == departmentName)
                .Select(d => (int?)d.DepartmentId)
                .FirstOrDefault();

            return (true, departmentId); // es director; departmentId puede ser null si el nombre no coincide con ningún Department
        }

        private async Task<List<string>> GetLinkedEntityNamesByRoleAsync(ClaimsPrincipal user, string baseRole)
        {
            if (!user.IsInRole(baseRole))
                return new List<string>();

            var identityUser = await _userManager.GetUserAsync(user);
            if (identityUser == null)
                return new List<string>();

            var roleNames = await _userManager.GetRolesAsync(identityUser);
            var suffix = $" {baseRole}";

            return roleNames
                .Where(r => !string.Equals(r, baseRole, StringComparison.OrdinalIgnoreCase)
                         && r.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                .Select(r => r.Substring(0, r.Length - suffix.Length).Trim())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToList();
        }

        // Punto de entrada específico para Research Substation Administrator.
        // Devuelve TODOS los nombres de substation que administra (puede ser más de uno).
        public async Task<List<string>> GetAdministratorSubstationNamesAsync(ClaimsPrincipal user)
        {
            var identityUser = await _userManager.GetUserAsync(user);
            if (identityUser == null) return new List<string>();

            var roleNames = await _userManager.GetRolesAsync(identityUser);

            // Acepta "Nombre (Research Substation Administrator)" y "Nombre Research Substation Administrator"
            var pattern = new Regex(
                @"^(?<name>.+?)\s*\(?\s*Research\s*Substation\s*Administrator\s*\)?\s*$",
                RegexOptions.IgnoreCase);

            return roleNames
                .Select(r => pattern.Match(r))
                .Where(m => m.Success)
                .Select(m => m.Groups["name"].Value.Trim())
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .ToList();
        }

        public async Task<List<int>> GetProjectIdsForSubstationsAsync(List<string> substationNames)
        {
            var normalizedNames = (substationNames ?? new List<string>())
                .Select(n => n.Trim())
                .Where(n => !string.IsNullOrEmpty(n))
                .ToList();

            if (normalizedNames.Count == 0)
                return new List<int>();

            var candidates = await _context.Projects
                .Where(p => p.Substation != null && p.Substation != "")
                .Select(p => new { p.ProjectId, p.Substation })
                .ToListAsync();

            return candidates
                .Where(c => c.Substation
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Any(s => normalizedNames.Contains(s, StringComparer.OrdinalIgnoreCase)))
                .Select(c => c.ProjectId)
                .ToList();
        }


    }
}
