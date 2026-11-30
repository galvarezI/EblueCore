using System.Security.Claims;

namespace EblueWorkPlan.Services
{
    public class ApprovalRoleService : IApprovalRoleService
    {
        public HashSet<string> GetUserRoles(ClaimsPrincipal user)
        {
            var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (user?.Claims == null)
                return roles;

            foreach (var claim in user.Claims)
            {
                bool isRoleClaim =
                    claim.Type == ClaimTypes.Role ||
                    claim.Type == "role" ||
                    claim.Type == "roles";

                if (!isRoleClaim || string.IsNullOrWhiteSpace(claim.Value))
                    continue;

                var splitRoles = claim.Value
                    .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(r => r.Trim())
                    .Where(r => !string.IsNullOrWhiteSpace(r));

                foreach (var role in splitRoles)
                    roles.Add(role);
            }

            return roles;
        }

        public bool UserHasRole(ClaimsPrincipal user, string requiredRole)
        {
            if (user == null || string.IsNullOrWhiteSpace(requiredRole))
                return false;

            // Primary check: ASP.NET Identity's built-in method
            if (user.IsInRole(requiredRole))
                return true;

            // Fallback: manual claims inspection
            return GetUserRoles(user).Contains(requiredRole.Trim());
        }
    }
}