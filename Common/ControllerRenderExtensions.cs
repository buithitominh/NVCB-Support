using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc;

namespace NVCBManagement.Common
{
    public static class ControllerRenderExtensions
    {
        public static async Task<string> RenderViewAsync(this Controller controller, string viewName, object model, bool partial = false)
        {
            controller.ViewData.Model = model;
            var serviceProvider = controller.HttpContext.RequestServices;
            var engine = (ICompositeViewEngine)serviceProvider.GetService(typeof(ICompositeViewEngine))!;

            var viewResult = engine.FindView(controller.ControllerContext, viewName, !partial);
            if (!viewResult.Success)
            {
                var searched = string.Join(", ", viewResult.SearchedLocations ?? new string[0]);
                throw new FileNotFoundException($"View '{viewName}' not found. Searched: {searched}");
            }

            await using var sw = new StringWriter();
            var viewCtx = new ViewContext(
                controller.ControllerContext,
                viewResult.View,
                controller.ViewData,
                controller.TempData,
                sw,
                new HtmlHelperOptions()
            );

            await viewResult.View.RenderAsync(viewCtx);
            return sw.ToString();
        }
    }
}
