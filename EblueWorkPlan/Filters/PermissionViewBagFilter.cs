using EblueWorkPlan.Models.ViewModels;
using EblueWorkPlan.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

public class PermissionViewBagFilter : IActionFilter
{
    private readonly PermissionService _permissionService;

    public PermissionViewBagFilter(PermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.Controller is Controller controller)
        {
            var user = context.HttpContext.User;

            if (user.Identity?.IsAuthenticated == true)
            {
                var permisos = _permissionService.GetCurrentUserPermissions(user);


                //  AQUÍ VA LA LÓGICA
                if (controller.ViewData.Model is BaseViewModel vm)
                {
                    vm.Permissions = permisos;
                }



                //  ESTA ES LA CLAVE
                controller.ViewBag.Permissions = permisos;
            }
        }
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
       
    }
}
