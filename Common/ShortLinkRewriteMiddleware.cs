using NVCBManagement.Services;

namespace NVCBManagement.Common
{
    public class ShortLinkRewriteMiddleware
    {
        private readonly RequestDelegate _next;
        public ShortLinkRewriteMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context, IUrlMappingService mapping)
        {
            var path = context.Request.Path;
            if (path.StartsWithSegments("/c", out var remain))
            {
                var code = remain.Value?.TrimStart('/');
                if (!string.IsNullOrEmpty(code))
                {
                    var m = await mapping.ResolveAsync(code, countClick: true);
                    if (m is null || !IsLocalPath(m.RealPath))
                    {
                        context.Response.StatusCode = StatusCodes.Status404NotFound;
                        await context.Response.WriteAsync("Link not found.");
                        return;
                    }

                    // rewrite nội bộ
                    var uri = new Uri("http://localhost" + m.RealPath);
                    context.Request.Path = uri.AbsolutePath;
                    context.Request.QueryString = QueryString.FromUriComponent(uri.Query);

                    // đánh dấu: request này đến từ /c/{code}
                    context.Items["__rewritten_from_c__"] = true;
                }
            }
            await _next(context);
        }

        private static bool IsLocalPath(string p)
            => !string.IsNullOrWhiteSpace(p) && p.StartsWith('/') && !p.StartsWith("//") && !p.Contains("://");
    }

    public static class ShortLinkRewriteExtensions
    {
        public static IApplicationBuilder UseShortLinkRewrite(this IApplicationBuilder app)
            => app.UseMiddleware<ShortLinkRewriteMiddleware>();
    }
}
