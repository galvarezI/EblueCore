using System.Security.Claims;

namespace EblueWorkPlan.Services
{
    public interface IApprovalRoleService
    {
        /// <summary>
        /// Returns all roles from the current user's claims,
        /// handling comma/semicolon-separated values and multiple claim types.
        /// </summary>
        HashSet<string> GetUserRoles(ClaimsPrincipal user);

        /// <summary>
        /// Returns true if the user has the required role,
        /// using both IsInRole and claims inspection.
        /// </summary>
        bool UserHasRole(ClaimsPrincipal user, string requiredRole);
    }
}
