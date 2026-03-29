using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]
    public class ContractUploadController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
