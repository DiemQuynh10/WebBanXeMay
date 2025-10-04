using Microsoft.AspNetCore.Mvc;

namespace WebBanXeMay.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
