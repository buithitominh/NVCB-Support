using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using NVCBManagement.Services;

namespace NVCBManagement.TagHelpers
{
    [HtmlTargetElement("encrypted-anchor", Attributes = "asp-controller,asp-action")]
    public class EncryptedAnchorTagHelper : TagHelper
    {
        private readonly IUrlHelperFactory _urlHelperFactory;
        private readonly IUrlMappingService _mapping;

        public EncryptedAnchorTagHelper(IUrlHelperFactory urlHelperFactory, IUrlMappingService mapping)
        {
            _urlHelperFactory = urlHelperFactory;
            _mapping = mapping;
        }

        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext ViewContext { get; set; } = default!;

        [HtmlAttributeName("asp-controller")]
        public string Controller { get; set; } = null!;

        [HtmlAttributeName("asp-action")]
        public string Action { get; set; } = null!;

        [HtmlAttributeName("asp-area")]
        public string? Area { get; set; }

        [HtmlAttributeName(DictionaryAttributePrefix = "asp-route-")]
        public Dictionary<string, object> RouteValues { get; set; } = new();

        // tuỳ chọn: thời gian hết hạn, đơn vị phút
        [HtmlAttributeName("expires-minutes")]
        public int? ExpiresMinutes { get; set; }

        public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
        {
            var urlHelper = _urlHelperFactory.GetUrlHelper(ViewContext);

            var rv = new RouteValueDictionary();
            foreach (var kv in RouteValues) rv[kv.Key] = kv.Value;
            if (!string.IsNullOrEmpty(Area)) rv["area"] = Area;

            var real = urlHelper.Action(Action, Controller, rv) ?? "/";
            DateTimeOffset? expires = ExpiresMinutes.HasValue ? DateTimeOffset.UtcNow.AddMinutes(ExpiresMinutes.Value) : null;

            var code = await _mapping.CreateOrGetCodeAsync(real, expires);
            var href = $"/c/{code}";

            // biến thành thẻ <a>
            output.TagName = "a";
            output.Attributes.SetAttribute("href", href);

            // giữ nguyên các thuộc tính còn lại (class, id, target...) nếu người dùng đặt
            // thêm rel mặc định nếu chưa có
            if (!output.Attributes.ContainsName("rel"))
                output.Attributes.SetAttribute("rel", "nofollow");

            // giữ nguyên nội dung con
            await Task.CompletedTask;
        }
    }
}
