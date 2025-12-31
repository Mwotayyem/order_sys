using MCE_Electronic_Orders.Auth;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize] // إضافة Authorize للـ Controller بالكامل
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            // تسجيل معلومات المستخدم الحالي للتأكد من عمل التسجيل التلقائي
            _logger.LogInformation($"المستخدم الحالي: {User.Identity.Name}");
            _logger.LogInformation($"اسم الكمبيوتر: {Environment.MachineName}");

            // الحصول على إصدار التطبيق
            var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "غير محدد";
            ViewData["AppVersion"] = version;

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(string message)
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier, Message = message });
        }
    }
}