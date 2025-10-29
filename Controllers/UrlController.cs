using Microsoft.AspNetCore.Mvc;
using NVCBManagement.Services;

namespace NVCBManagement.Controllers
{
    public class UrlController : Controller
    {
        private readonly UrlMappingService _urlMap;
        public UrlController(UrlMappingService urlMap) { _urlMap = urlMap; }

    }
}
