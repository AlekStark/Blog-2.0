using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Blog.Filters
{
    public class CustomForbidFilter : IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            // Если результат уже установлен (например, ForbidResult от [Authorize])
            if (context.Result is ForbidResult)
            {
                context.Result = new ObjectResult(new { message = "Доступ запрещён" })
                {
                    StatusCode = 403
                };
            }
        }
    }
}