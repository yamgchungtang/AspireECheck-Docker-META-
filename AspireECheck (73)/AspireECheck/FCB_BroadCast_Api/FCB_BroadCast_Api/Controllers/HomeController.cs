using Microsoft.AspNetCore.Mvc;

namespace FCB_BroadCast_Api.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            //ViewBag.wwwroot = @"/broadcast";
            ViewBag.wwwroot = @"";
            return View();
        }
    }
}
