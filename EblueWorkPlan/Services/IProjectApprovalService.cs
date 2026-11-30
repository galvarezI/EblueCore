using EblueWorkPlan.Models;
using System.Security.Claims;

namespace EblueWorkPlan.Services
{
    public record ApprovalStageConfig(
        string RequiredRole,          // ← string simple, nombre exacto del rol
        int ApproveStatusId,
        int RejectStatusId,
        ProjectWorkflowStatus ApproveWorkflowStatus,
        ProjectWorkflowStatus RejectWorkflowStatus
    );

    public interface IProjectApprovalService
    {
        ApprovalStageConfig? GetStageConfig(int? projectStatusId);


        /// <summary>
        /// Returns true only if THIS user already approved/rejected this stage.
        /// Does NOT block other users with the same role.
        /// </summary>
        Task<bool> UserAlreadyProcessedStageAsync(
            int projectId,
            string identityUserId,
            ProjectApprovalHistory.ApprovalAction action,
            int targetStatusId);

        Task<bool> StageAlreadyProcessedAsync(
            int projectId,
            string roleName,
            ProjectApprovalHistory.ApprovalAction action,
            int targetStatusId);

        void RecordHistory(
            Models.Project project,
            int projectId,
            string comment,
            string roleName,
            int newStatusId,
            ProjectApprovalHistory.ApprovalAction action,
            ClaimsPrincipal user);
    }
}