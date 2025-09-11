using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private UserManager<AppUser> userManager;
        private SignInManager<AppUser> signInManager;

        public AccountController(UserManager<AppUser> userMgr, SignInManager<AppUser> signinMgr)
        {
            userManager = userMgr;
            signInManager = signinMgr;
        }

        // تسجيل الدخول مع كشف المستخدم في بيئة Docker/Kubernetes
        [AllowAnonymous]
        public async Task<IActionResult> Login(string returnUrl)
        {
            if (User.Identity.IsAuthenticated)
            {
                return Redirect(returnUrl ?? "/");
            }

            try
            {
                string userName = null;
                string clientInfo = "";
                var debugInfo = new Dictionary<string, string>();

                // الحصول على IP العميل الحقيقي
                var clientIP = GetRealClientIP();
                debugInfo.Add("ClientIP", clientIP);

                // الطريقة الأولى: من الـ Headers المُمررة من Load Balancer/Proxy
                var forwardedHeaders = new[]
                {
                    "X-Forwarded-User",
                    "X-Remote-User",
                    "X-Authenticated-User",
                    "X-User-Name",
                    "REMOTE_USER",
                    "AUTH_USER",
                    "LOGON_USER",
                    "X-MS-CLIENT-PRINCIPAL-NAME"  // Azure AD
                };

                foreach (var header in forwardedHeaders)
                {
                    if (HttpContext.Request.Headers.ContainsKey(header))
                    {
                        var value = HttpContext.Request.Headers[header].ToString();
                        debugInfo.Add(header, value);

                        if (string.IsNullOrEmpty(userName) && !string.IsNullOrEmpty(value))
                        {
                            userName = ExtractUserName(value);
                            clientInfo = $"من {header}: {value}";
                        }
                    }
                    else
                    {
                        debugInfo.Add(header, "غير متوفر");
                    }
                }

                // الطريقة الثانية: من Claims إذا كان متاحاً
                if (HttpContext.User?.Identity?.IsAuthenticated == true)
                {
                    var claims = HttpContext.User.Claims.ToList();
                    debugInfo.Add("Claims_Count", claims.Count.ToString());

                    foreach (var claim in claims)
                    {
                        debugInfo.Add($"Claim_{claim.Type}", claim.Value);

                        if (string.IsNullOrEmpty(userName) &&
                            (claim.Type == ClaimTypes.Name ||
                             claim.Type == ClaimTypes.NameIdentifier ||
                             claim.Type == "preferred_username" ||
                             claim.Type == "upn"))
                        {
                            userName = ExtractUserName(claim.Value);
                            clientInfo = $"من Claims {claim.Type}: {claim.Value}";
                        }
                    }
                }

                // الطريقة الثالثة: من IP Address lookup (إذا كان لديك جدول IP -> User mapping)
                if (string.IsNullOrEmpty(userName))
                {
                    userName = await GetUserFromIPMapping(clientIP);
                    if (!string.IsNullOrEmpty(userName))
                    {
                        clientInfo = $"من IP Mapping: {clientIP} -> {userName}";
                    }
                }

                // الطريقة الرابعة: استخدام نموذج تسجيل دخول يدوي
                if (string.IsNullOrEmpty(userName))
                {
                    ViewBag.ShowManualLogin = true;
                    ViewBag.ErrorMessage = "لا يمكن كشف المستخدم تلقائياً في بيئة Docker/Kubernetes";
                    ViewBag.ClientIP = clientIP;
                    ViewBag.ServerInfo = $"Server: {Environment.MachineName}, User: {Environment.UserName}";
                    ViewBag.DebugInfo = string.Join(", ", debugInfo.Select(x => $"{x.Key}: {x.Value}"));
                    ViewBag.SuggestedSolution = "استخدم تسجيل الدخول اليدوي أو تأكد من تمرير معلومات المستخدم عبر Headers";
                    return View("AccessDenied");
                }

                debugInfo.Add("ExtractedUserName", userName);
                debugInfo.Add("ClientInfo", clientInfo);

                // البحث عن المستخدم في قاعدة البيانات
                AppUser appUser = await userManager.FindByNameAsync(userName);

                if (appUser != null)
                {
                    await signInManager.SignInAsync(appUser, isPersistent: false);
                    return Redirect(returnUrl ?? "/");
                }
                else
                {
                    ViewBag.ErrorMessage = $"المستخدم '{userName}' غير موجود في قاعدة البيانات";
                    ViewBag.UserName = userName;
                    ViewBag.ClientInfo = clientInfo;
                    ViewBag.ClientIP = clientIP;
                    ViewBag.DebugInfo = string.Join(", ", debugInfo.Select(x => $"{x.Key}: {x.Value}"));
                    ViewBag.ShowManualLogin = true;
                    return View("AccessDenied");
                }
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = $"خطأ في تسجيل الدخول: {ex.Message}";
                ViewBag.TechnicalInfo = ex.StackTrace;
                ViewBag.ShowManualLogin = true;
                return View("AccessDenied");
            }
        }

        // دخول يدوي للمستخدم
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ManualLogin(string username, string returnUrl)
        {
            if (string.IsNullOrEmpty(username))
            {
                ViewBag.ErrorMessage = "يرجى إدخال اسم المستخدم";
                ViewBag.ShowManualLogin = true;
                return View("AccessDenied");
            }

            try
            {
                // تنظيف اسم المستخدم
                username = ExtractUserName(username.Trim());

                AppUser appUser = await userManager.FindByNameAsync(username);

                if (appUser != null)
                {
                    // تسجيل النشاط
                    LogUserActivity(username, GetRealClientIP(), "Manual Login");

                    await signInManager.SignInAsync(appUser, isPersistent: false);
                    return Redirect(returnUrl ?? "/");
                }
                else
                {
                    ViewBag.ErrorMessage = $"المستخدم '{username}' غير موجود في قاعدة البيانات";
                    ViewBag.UserName = username;
                    ViewBag.ShowManualLogin = true;
                    return View("AccessDenied");
                }
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = $"خطأ في تسجيل الدخول: {ex.Message}";
                ViewBag.ShowManualLogin = true;
                return View("AccessDenied");
            }
        }

        // صفحة لعرض جميع المستخدمين المتاحين (للمطورين فقط)
        [AllowAnonymous]
        public async Task<IActionResult> ShowAvailableUsers()
        {
            try
            {
                var users = userManager.Users.Select(u => new { u.UserName, u.Email }).Take(50).ToList();
                ViewBag.AvailableUsers = users;
                ViewBag.ShowManualLogin = true;
                return View("AccessDenied");
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = $"خطأ في جلب قائمة المستخدمين: {ex.Message}";
                return View("AccessDenied");
            }
        }

        // الحصول على IP العميل الحقيقي
        private string GetRealClientIP()
        {
            // ترتيب الأولوية للـ Headers
            var headerKeys = new[]
            {
                "X-Forwarded-For",
                "X-Real-IP",
                "X-Client-IP",
                "X-Cluster-Client-IP",
                "CF-Connecting-IP",  // Cloudflare
                "True-Client-IP",
                "HTTP_X_FORWARDED_FOR",
                "HTTP_CLIENT_IP"
            };

            foreach (var key in headerKeys)
            {
                if (HttpContext.Request.Headers.ContainsKey(key))
                {
                    var value = HttpContext.Request.Headers[key].ToString();
                    if (!string.IsNullOrEmpty(value))
                    {
                        // أخذ أول IP في حالة وجود قائمة
                        var ip = value.Split(',')[0].Trim();
                        if (IsValidIP(ip))
                        {
                            return ip;
                        }
                    }
                }
            }

            // الافتراضي
            return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        }

        // استخراج اسم المستخدم من النص
        private string ExtractUserName(string input)
        {
            if (string.IsNullOrEmpty(input))
                return null;

            // إزالة الدومين إذا كان موجوداً
            if (input.Contains("\\"))
            {
                return input.Split('\\').Last();
            }
            else if (input.Contains("@"))
            {
                return input.Split('@')[0];
            }

            return input.Trim();
        }

        // البحث عن المستخدم من جدول IP mapping (إذا كان متاحاً)
        private async Task<string> GetUserFromIPMapping(string clientIP)
        {
            try
            {
                // هنا يمكنك إضافة منطق للبحث في جدول يحتوي على 
                // IP Address -> UserName mapping
                // مثال:
                // var mapping = await dbContext.IPUserMappings
                //                   .Where(x => x.IPAddress == clientIP)
                //                   .FirstOrDefaultAsync();
                // return mapping?.UserName;

                return null; // عدم وجود mapping حالياً
            }
            catch
            {
                return null;
            }
        }

        // التحقق من صحة IP
        private bool IsValidIP(string ip)
        {
            return IPAddress.TryParse(ip, out _);
        }

        // تسجيل نشاط المستخدم
        private void LogUserActivity(string username, string clientIP, string action)
        {
            try
            {
                // هنا يمكنك إضافة كود لتسجيل النشاط في قاعدة البيانات
                Console.WriteLine($"User Activity - User: {username}, IP: {clientIP}, Action: {action}, Time: {DateTime.Now}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error logging activity: {ex.Message}");
            }
        }

        [AllowAnonymous]
        public IActionResult TestEnvironment()
        {
            var envInfo = new Dictionary<string, object>
            {
                ["IsDocker"] = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true",
                ["IsKubernetes"] = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("KUBERNETES_SERVICE_HOST")),
                ["MachineName"] = Environment.MachineName,
                ["UserName"] = Environment.UserName,
                ["OSVersion"] = Environment.OSVersion.ToString(),
                ["ClientIP"] = GetRealClientIP(),
                ["Headers"] = HttpContext.Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString()),
                ["EnvironmentVariables"] = Environment.GetEnvironmentVariables()
                    .Cast<System.Collections.DictionaryEntry>()
                    .Take(20)
                    .ToDictionary(x => x.Key.ToString(), x => x.Value.ToString())
            };

            ViewBag.EnvironmentInfo = envInfo;
            return View("AccessDenied");
        }

        // باقي الدوال كما هي...
        [HttpPost]
        public IActionResult ResetTimeout()
        {
            HttpContext.Session.SetInt32("SessionTimeout", 480);
            return Json(new { timeout = 480 });
        }

        public async Task<IActionResult> Logout()
        {
            await signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}