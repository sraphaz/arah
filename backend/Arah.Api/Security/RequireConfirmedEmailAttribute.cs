using Arah.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Arah.Api.Security;

/// <summary>
/// Ações que expõem a pessoa a outras (publicar, vender, pedir residência, fundar): conta com senha precisa
/// ter confirmado o e-mail (auditoria 08/12, M6). Sem login, a própria ação responde 401.
/// Resposta: 403 com <c>code = email_not_confirmed</c>, que o app usa para oferecer o reenvio do link.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class RequireConfirmedEmailAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var services = context.HttpContext.RequestServices;
        var confirmation = services.GetService<EmailConfirmationService>();
        var accessor = services.GetService<CurrentUserAccessor>();
        if (confirmation is not null && accessor is not null)
        {
            var user = await accessor.GetAsync(context.HttpContext.Request, context.HttpContext.RequestAborted);
            if (user.Status == TokenStatus.Valid && user.User is not null &&
                !await confirmation.IsAllowedAsync(user.User.Id, context.HttpContext.RequestAborted))
            {
                context.Result = new ObjectResult(new
                {
                    error = "Confirm your email before doing this.",
                    code = EmailConfirmationService.NotConfirmedCode
                })
                { StatusCode = StatusCodes.Status403Forbidden };
                return;
            }
        }

        await next();
    }
}
