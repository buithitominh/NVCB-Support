using NVCBManagement.Services;

namespace NVCBManagement.Common
{
    public class AutoEncryptMiddleware
    {
        private readonly RequestDelegate _next;
        public AutoEncryptMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext ctx, IUrlMappingService mapping)
        {
            var path = ctx.Request.Path.Value ?? string.Empty;

            bool isAjax = string.Equals(ctx.Request.Headers["X-Requested-With"], "XMLHttpRequest",
                                        StringComparison.OrdinalIgnoreCase);
            bool acceptJson = ctx.Request.Headers["Accept"].Any(a => a?.Contains("application/json") == true);

            // Bỏ qua static, api/json, endpoint DataTables...
            if (isAjax || acceptJson ||
                path.StartsWith("/api", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith("Data", StringComparison.OrdinalIgnoreCase) ||     // ví dụ HSNVData
                path.StartsWith("/Canbo/HSNVData", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/lib", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/css", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/js", StringComparison.OrdinalIgnoreCase))
            {
                await _next(ctx);
                return;
            }

            var isGetLike = HttpMethods.IsGet(ctx.Request.Method) || HttpMethods.IsHead(ctx.Request.Method);

            // Bỏ qua các trường hợp sau để tránh loop/ảnh hưởng file tĩnh:
            var skip =
                !isGetLike ||
                path.StartsWith("/c/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/_framework/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/lib/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/css/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/js/", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/images/", StringComparison.OrdinalIgnoreCase) ||
                path.Contains('.', StringComparison.OrdinalIgnoreCase); // .css, .js, .png...

            // Nếu request vốn dĩ đến từ /c/, KHÔNG ép 302 nữa
            if (ctx.Items.ContainsKey("__rewritten_from_c__")) skip = true;

            if (!skip)
            {
                // Tự động mã hoá chính URL hiện tại (path + query)
                var real = path + ctx.Request.QueryString; // local path
                if (real.StartsWith("/"))
                {
                    var code = await mapping.CreateOrGetCodeAsync(real);
                    ctx.Response.Redirect($"/c/{code}");
                    return; // dừng pipeline ở đây (302)
                }
            }

            await _next(ctx);
        }
    }

    public static class AutoEncryptExtensions
    {
        public static IApplicationBuilder UseAutoEncrypt(this IApplicationBuilder app)
            => app.UseMiddleware<AutoEncryptMiddleware>();
    }
}
