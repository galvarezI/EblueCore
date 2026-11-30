namespace EblueWorkPlan.Models.ViewModels
{
  
        
        public enum AccessDeniedReason
        {
            LockedInReview,       // PI intenta editar mientras está en revisión
            LockedApproved,       // PI intenta editar un proyecto ya aprobado
            ReviewerCannotEdit,   // Aprobador intenta hacer POST (editar)
            NotInReview           // Aprobador intenta acceder fuera de InReview
        }

        public class ProjectAccessDeniedVM
        {
            public int ProjectId { get; set; }
            public string ProjectTitle { get; set; } = "";
            public AccessDeniedReason Reason { get; set; }
        }
    }

