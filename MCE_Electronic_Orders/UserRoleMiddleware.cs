using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders
{
    // You may need to install the Microsoft.AspNetCore.Http.Abstractions package into your project
    public class UserRoleMiddleware
    {
        private readonly RequestDelegate _next;

        public UserRoleMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext httpContext, IClaimsTransformation _claim)
        {
            httpContext.User = await _claim.TransformAsync(httpContext.User);
            await _next(httpContext);
        }
    }

    // Extension method used to add the middleware to the HTTP request pipeline.
    public static class UserRoleMiddlewareExtensions
    {
        public static IApplicationBuilder UseUserRoleMiddleware(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<UserRoleMiddleware>();
        }
    }
}
