using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SLib23t1020077.WebApp.Controllers
{
    [Authorize]
    public class ReturnController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
