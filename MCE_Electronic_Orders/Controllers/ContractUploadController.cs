using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class ContractUploadController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
