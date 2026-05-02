using Microsoft.AspNetCore.Mvc;

namespace RedisDemo.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
