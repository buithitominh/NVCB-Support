using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.Routing;
using NVCBManagement.Services;

[HtmlTargetElement("encrypted-anchor", Attributes = "asp-action")]
public class EncryptedAnchorTagHelper : TagHelper
{
    private readonly IUrlHelperFactory _urlHelperFactory;
    private readonly IUrlMappingService _urlMappingService;

    public EncryptedAnchorTagHelper(IUrlHelperFactory urlHelperFactory, IUrlMappingService urlMappingService)
    {
        _urlHelperFactory = urlHelperFactory;
        _urlMappingService = urlMappingService;
    }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    public string AspAction { get; set; } = default!;
    public string? AspController { get; set; }
    public string? AspArea { get; set; }

    [HtmlAttributeName(DictionaryAttributePrefix = "asp-route-")]
    public Dictionary<string, object?> RouteValues { get; set; } = new();

    public string? Target { get; set; }
    public string? Class { get; set; }
    public string? Rel { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "a";
        output.TagMode = TagMode.StartTagAndEndTag;

        var urlHelper = _urlHelperFactory.GetUrlHelper(ViewContext);

        var rvd = new RouteValueDictionary();
        foreach (var kv in RouteValues)
        {
            if (kv.Value is null) continue;
            if (kv.Value is string s && string.IsNullOrWhiteSpace(s)) continue;
            rvd[kv.Key] = kv.Value!;
        }
        if (!string.IsNullOrEmpty(AspArea))
            rvd["area"] = AspArea;

        var real = urlHelper.Action(AspAction, AspController, rvd);

        string href = real ?? "#";
        try
        {
            var codePath = await _urlMappingService.CreateOrGetCodeAsync(
                real ?? "",
                null,
                ViewContext?.HttpContext?.User?.Identity?.Name
            );
            if (!string.IsNullOrWhiteSpace(codePath))
                href = codePath!;
        }
        catch
        {
            // fallback giữ href = real
        }

        output.Attributes.SetAttribute("href", href);
        if (!string.IsNullOrWhiteSpace(Target)) output.Attributes.SetAttribute("target", Target);
        if (!string.IsNullOrWhiteSpace(Rel)) output.Attributes.SetAttribute("rel", Rel);
        if (!string.IsNullOrWhiteSpace(Class)) output.Attributes.SetAttribute("class", Class);

        var child = await output.GetChildContentAsync();
        output.Content.SetHtmlContent(child.GetContent());
    }
}
