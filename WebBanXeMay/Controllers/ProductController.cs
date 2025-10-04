using Microsoft.AspNetCore.Mvc;

namespace WebBanXeMay.Controllers
{
    public class ProductController : Controller
    {
        public IActionResult Index()
        {
            // FE sẽ tự render từ mock JSON (chưa nối DB)
            return View();
        }
    }
}
