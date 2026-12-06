using GymWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GymWeb.Helpers;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequireModuleAttribute : Attribute, IAsyncAuthorizationFilter
{
    private readonly string _module;

    public RequireModuleAttribute(string module)
    {
        _module = module;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var moduleLicenses = context.HttpContext.RequestServices.GetRequiredService<ModuleLicenseService>();
        if (await moduleLicenses.IsEnabledAsync(_module)) return;

        bool isAjax = context.HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
                      context.HttpContext.Request.Headers.Accept.ToString().Contains("application/json");

        if (isAjax)
        {
            context.Result = new ObjectResult(new
            {
                ok = false,
                module = ModuleLicenseService.NormalizeModule(_module),
                msg = "Este módulo no está autorizado en el equipo."
            })
            { StatusCode = 403 };
        }
        else
        {
            context.Result = new RedirectToActionResult(
                "Index",
                "Configuracion",
                new { tab = "modulos", module = ModuleLicenseService.NormalizeModule(_module) });
        }
    }
}
