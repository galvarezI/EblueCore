using EblueWorkPlan.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using static EblueWorkPlan.Models.ProjectApprovalHistory;
namespace EblueWorkPlan.Services
{
    public class ProjectApprovalService : IProjectApprovalService
    {
        private readonly WorkplandbContext _context;

        private static readonly Dictionary<int, ApprovalStageConfig> _stageMap = new()
        {
            [3] = new ApprovalStageConfig(
                RequiredRole: "Department Director",
                ApproveStatusId: 5,
                RejectStatusId: 6,
                ApproveWorkflowStatus: ProjectWorkflowStatus.InReview,
                RejectWorkflowStatus: ProjectWorkflowStatus.Rejected),

            [5] = new ApprovalStageConfig(
                RequiredRole: "Research Program Officer",
                ApproveStatusId: 7,
                RejectStatusId: 6,
                ApproveWorkflowStatus: ProjectWorkflowStatus.InReview,
                RejectWorkflowStatus: ProjectWorkflowStatus.Rejected),

            [7] = new ApprovalStageConfig(
                RequiredRole: "Research Director or Representative", // ← rol exacto, un solo string
                ApproveStatusId: 9,
                RejectStatusId: 10,
                ApproveWorkflowStatus: ProjectWorkflowStatus.Approved,
                RejectWorkflowStatus: ProjectWorkflowStatus.Rejected),
        };

        private static readonly HashSet<int> _terminalStatuses = new() { 9 };

        public ProjectApprovalService(WorkplandbContext context)
        {
            _context = context;
        }

        public ApprovalStageConfig? GetStageConfig(int? projectStatusId)
        {
            if (projectStatusId == null) return null;
            _stageMap.TryGetValue(projectStatusId.Value, out var config);
            return config;
        }

        /// <summary>
        /// Blocks only if THIS specific user already processed this stage.
        /// Other users with the same role can still approve/reject freely.
        /// </summary>
        public async Task<bool> StageAlreadyProcessedAsync(
            int projectId,
            string roleName,
            ProjectApprovalHistory.ApprovalAction action,
            int targetStatusId)
        {
            // NOTE: This method now receives the current user's IdentityUserId
            // to check per-user, not per-role. See overload below.
            // Kept for interface compatibility — checks by role+status only
            // (used when userId is not available).
            return await _context.ProjectApprovalHistories.AnyAsync(h =>
                h.ProjectId == projectId &&
                h.Action == action &&
                h.ProjectStatusId == targetStatusId &&
                h.RoleName == roleName);
        }

        /// <summary>
        /// Blocks only if THIS specific user (by IdentityUserId) already
        /// approved/rejected this stage. Other users with same role can act.
        /// </summary>
        public async Task<bool> UserAlreadyProcessedStageAsync(
            int projectId,
            string identityUserId,
            ProjectApprovalHistory.ApprovalAction action,
            int targetStatusId)
        {
            return await _context.ProjectApprovalHistories.AnyAsync(h =>
                h.ProjectId == projectId &&
                h.IdentityUserId == identityUserId &&
                h.Action == action &&
                h.ProjectStatusId == targetStatusId);
        }

        public void RecordHistory(
            Models.Project project,
            int projectId,
            string comment,
            string roleName,
            int newStatusId,
            ProjectApprovalHistory.ApprovalAction action,
            ClaimsPrincipal user)
        {
            project.ProjectApprovalHistories ??= new List<ProjectApprovalHistory>();

            project.ProjectApprovalHistories.Add(new ProjectApprovalHistory
            {
                ProjectId = projectId,
                Action = action,
                Comment = comment,
                ActionDateUtc = DateTime.UtcNow,
                IdentityUserId = user.FindFirstValue(ClaimTypes.NameIdentifier),
                UserName = user.Identity?.Name,
                UserEmail = user.FindFirstValue(ClaimTypes.Email)
                                  ?? user.Identity?.Name ?? "",
                RoleName = roleName,
                ProjectStatusId = newStatusId
            });
        }

        public static bool IsTerminalStatus(int? statusId) =>
            statusId.HasValue && _terminalStatuses.Contains(statusId.Value);
    }
}