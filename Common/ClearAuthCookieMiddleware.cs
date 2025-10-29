using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;

namespace NVCBManagement.Common
{
    public class ClearAuthCookieMiddleware
    {
        private readonly RequestDelegate _next;

        public ClearAuthCookieMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Kiểm tra nếu cookie "NVCBAuth" tồn tại
            if (context.Request.Cookies.ContainsKey("NVCBAuth"))
            {
                // Xóa cookie
                context.Response.Cookies.Delete("NVCBAuth");
            }

            // Tiếp tục xử lý request
            await _next(context);
        }
    }
}
