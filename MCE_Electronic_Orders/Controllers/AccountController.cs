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

        [AllowAnonymous]
        public async Task<IActionResult> Login(string returnUrl)
        {
            // التحقق من أن المستخدم غير مسجل دخول مسبقاً
            if (User.Identity.IsAuthenticated)
            {
                return Redirect(returnUrl ?? "/");
            }

            try
            {
                string userName = null;

                // 🔹 الطريقة 1: جلب اسم المستخدم من Environment
                userName = Environment.UserName?.ToLower();

                // 🔹 الطريقة 2: جلب اسم المستخدم من Headers (إذا كان المتصفح يرسله)
                if (string.IsNullOrEmpty(userName))
                {
                    // محاولة الحصول على اسم المستخدم من الـ Headers
                    if (HttpContext.Request.Headers.ContainsKey("REMOTE_USER"))
                    {
                        userName = HttpContext.Request.Headers["REMOTE_USER"].ToString()?.ToLower();
                    }
                }

                // 🔹 الطريقة 3: جلب من Machine Name
                if (string.IsNullOrEmpty(userName))
                {
                    userName = Environment.MachineName?.ToLower();
                }

                // 🔹 الطريقة 4: جلب من User Identity (للاحتياط)
                if (string.IsNullOrEmpty(userName) && User?.Identity?.Name != null)
                {
                    string fullName = User.Identity.Name;
                    if (fullName.Contains("\\"))
                    {
                        userName = fullName.Split('\\')[1].ToLower();
                    }
                    else if (fullName.Contains("@"))
                    {
                        userName = fullName.Split('@')[0].ToLower();
                    }
                    else
                    {
                        userName = fullName.ToLower();
                    }
                }

                // التحقق من وجود اسم المستخدم
                if (string.IsNullOrEmpty(userName))
                {
                    ViewBag.ErrorMessage = "❌ لا يمكن الحصول على اسم المستخدم من النظام";
                    ViewBag.DebugInfo = new
                    {
                        EnvironmentUserName = Environment.UserName ?? "null",
                        MachineName = Environment.MachineName ?? "null",
                        UserIdentityName = User?.Identity?.Name ?? "null",
                        RemoteUser = HttpContext.Request.Headers.ContainsKey("REMOTE_USER")
                            ? HttpContext.Request.Headers["REMOTE_USER"].ToString()
                            : "null"
                    };
                    return View("AccessDenied");
                }

                // 🔍 البحث عن المستخدم في قاعدة البيانات AspNetUsers
                AppUser appUser = await userManager.FindByNameAsync(userName);

                // البحث بطرق بديلة في جدول AspNetUsers
                if (appUser == null)
                {
                    appUser = userManager.Users.FirstOrDefault(u =>
                        u.UserName.ToLower() == userName.ToLower() ||
                        u.NormalizedUserName.ToLower() == userName.ToUpper());
                }

                if (appUser != null)
                {
                    // ✅ تسجيل الدخول تلقائياً
                    await signInManager.SignInAsync(appUser, isPersistent: false);
                    return Redirect(returnUrl ?? "/");
                }
                else
                {
                    // ❌ المستخدم غير موجود في الجدول
                    var allUsers = userManager.Users
                        .Select(u => u.UserName)
                        .Take(10)
                        .ToList();

                    ViewBag.ErrorMessage = $"❌ المستخدم '{userName}' غير موجود في جدول AspNetUsers";
                    ViewBag.SearchedUserName = userName;
                    ViewBag.ExistingUsers = allUsers.Count > 0
                        ? string.Join(", ", allUsers)
                        : "لا يوجد مستخدمين في الجدول";

                    ViewBag.SqlQuery = $@"
-- ✅ للتحقق من وجود المستخدم في Oracle:
SELECT ""UserName"", ""NormalizedUserName"", ""UserType"" 
FROM ""AspNetUsers"" 
WHERE LOWER(""UserName"") = LOWER('{userName}');

-- ✅ لإضافة المستخدم في Oracle:
INSERT INTO ""AspNetUsers"" (
    ""Id"", 
    ""UserName"", 
    ""NormalizedUserName"", 
    ""PhoneNum"", 
    ""BranchId"", 
    ""UserType"", 
    ""EmailConfirmed"", 
    ""PhoneNumberConfirmed"", 
    ""TwoFactorEnabled"", 
    ""LockoutEnabled"", 
    ""AccessFailedCount""
) VALUES (
    SYS_GUID(), 
    '{userName}', 
    '{userName.ToUpper()}', 
    '', 
    '', 
    1, 
    0, 
    0, 
    0, 
    0, 
    0
);
COMMIT;

-- ✅ للتحقق من جميع المستخدمين:
SELECT ""UserName"" FROM ""AspNetUsers"";";

                    return View("AccessDenied");
                }
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = $"❌ خطأ: {ex.Message}";
                ViewBag.StackTrace = ex.StackTrace;
                return View("AccessDenied");
            }
        }

        // دالة للاختبار والتحقق من معلومات المستخدم
        [AllowAnonymous]
        public IActionResult TestDebug()
        {
            var debugInfo = new Dictionary<string, object>();

            // معلومات الهوية
            debugInfo.Add("User.Identity.IsAuthenticated", User.Identity.IsAuthenticated);
            debugInfo.Add("User.Identity.Name", User.Identity.Name ?? "null");
            debugInfo.Add("User.Identity.AuthenticationType", User.Identity.AuthenticationType ?? "null");
            debugInfo.Add("User.Identity.Type", User.Identity.GetType().Name);

            // معلومات Windows Identity
            try
            {
                if (User.Identity is System.Security.Principal.WindowsIdentity winId)
                {
                    debugInfo.Add("WindowsIdentity.Name", winId.Name ?? "null");
                    debugInfo.Add("WindowsIdentity.IsAuthenticated", winId.IsAuthenticated);
                    debugInfo.Add("WindowsIdentity.AuthenticationType", winId.AuthenticationType ?? "null");
                    debugInfo.Add("IsWindowsIdentity", true);
                }
                else
                {
                    debugInfo.Add("IsWindowsIdentity", false);
                }
            }
            catch (Exception ex)
            {
                debugInfo.Add("WindowsIdentity_Error", ex.Message);
            }

            // معلومات الـ Headers
            var headers = new Dictionary<string, string>();
            var headerKeys = new[] { "REMOTE_USER", "AUTH_USER", "LOGON_USER", "X-FORWARDED-USER", "X-USER" };

            foreach (var key in headerKeys)
            {
                if (HttpContext.Request.Headers.ContainsKey(key))
                {
                    headers.Add(key, HttpContext.Request.Headers[key].ToString());
                }
                else
                {
                    headers.Add(key, "not found");
                }
            }
            debugInfo.Add("Headers", headers);

            // معلومات Server Variables
            try
            {
                var serverVars = new Dictionary<string, string>();
                var serverVariables = HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IServerVariablesFeature>();
                if (serverVariables != null)
                {
                    var varKeys = new[] { "REMOTE_USER", "AUTH_USER", "LOGON_USER", "SERVER_NAME", "HTTP_HOST" };
                    foreach (var key in varKeys)
                    {
                        try
                        {
                            serverVars.Add(key, serverVariables[key] ?? "null");
                        }
                        catch
                        {
                            serverVars.Add(key, "not available");
                        }
                    }
                }
                else
                {
                    serverVars.Add("ServerVariables", "Feature not available");
                }
                debugInfo.Add("ServerVariables", serverVars);
            }
            catch (Exception ex)
            {
                debugInfo.Add("ServerVariables_Error", ex.Message);
            }

            // معلومات Claims
            var claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList();
            debugInfo.Add("Claims", claims);

            // معلومات Environment (السيرفر)
            debugInfo.Add("Environment", new
            {
                MachineName = Environment.MachineName,
                UserName = Environment.UserName,
                UserDomainName = Environment.UserDomainName,
                OSVersion = Environment.OSVersion.ToString()
            });

            // معلومات الاتصال
            debugInfo.Add("Connection", new
            {
                RemoteIpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "null",
                LocalIpAddress = HttpContext.Connection.LocalIpAddress?.ToString() ?? "null"
            });

            ViewBag.DebugInfo = Newtonsoft.Json.JsonConvert.SerializeObject(debugInfo, Newtonsoft.Json.Formatting.Indented);
            ViewBag.AuthInfo = debugInfo;

            return View("AccessDenied");
        }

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

        // باقي الدوال كما هي...
        [AllowAnonymous]
        public IActionResult GoogleLogin()
        {
            string redirectUrl = Url.Action("GoogleResponse", "Account");
            var properties = signInManager.ConfigureExternalAuthenticationProperties("Google", redirectUrl);
            return new ChallengeResult("Google", properties);
        }

        [AllowAnonymous]
        public async Task<IActionResult> GoogleResponse()
        {
            ExternalLoginInfo info = await signInManager.GetExternalLoginInfoAsync();
            if (info == null)
                return RedirectToAction(nameof(Login));

            var result = await signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, false);
            string[] userInfo = { info.Principal.FindFirst(ClaimTypes.Name).Value, info.Principal.FindFirst(ClaimTypes.Email).Value };
            if (result.Succeeded)
                return View(userInfo);
            else
            {
                AppUser user = new AppUser
                {
                    Email = info.Principal.FindFirst(ClaimTypes.Email).Value,
                    UserName = info.Principal.FindFirst(ClaimTypes.Email).Value
                };

                IdentityResult identResult = await userManager.CreateAsync(user);
                if (identResult.Succeeded)
                {
                    identResult = await userManager.AddLoginAsync(user, info);
                    if (identResult.Succeeded)
                    {
                        await signInManager.SignInAsync(user, false);
                        return View(userInfo);
                    }
                }
                return AccessDenied();
            }
        }

        [AllowAnonymous]
        public async Task<IActionResult> LoginTwoStep(string email, string returnUrl)
        {
            var user = await userManager.FindByEmailAsync(email);
            var token = await userManager.GenerateTwoFactorTokenAsync(user, "Email");
            EmailHelper emailHelper = new EmailHelper();
            bool emailResponse = emailHelper.SendEmailTwoFactorCode(user.Email, token);
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> LoginTwoStep(TwoFactor twoFactor, string returnUrl)
        {
            if (!ModelState.IsValid)
            {
                return View(twoFactor.TwoFactorCode);
            }

            var result = await signInManager.TwoFactorSignInAsync("Email", twoFactor.TwoFactorCode, false, false);
            if (result.Succeeded)
            {
                return Redirect(returnUrl ?? "/");
            }
            else
            {
                ModelState.AddModelError("", "Invalid Login Attempt");
                return View();
            }
        }

        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([Required] string email)
        {
            if (!ModelState.IsValid)
                return View(email);

            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                ModelState.AddModelError("Error", "اسم المستخدم غير موجود في قاعدة البيانات");
                return View();
            }

            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var link = Url.Action("ResetPassword", "Account", new { token, email = user.Email }, Request.Scheme);

            EmailHelper emailHelper = new EmailHelper();
            bool emailResponse = emailHelper.SendEmailPasswordReset(user.Email, link);

            if (emailResponse)
                return RedirectToAction("ForgotPasswordConfirmation");
            else
            {
                ModelState.AddModelError("Error", "يوجد خلل في رسال الرابط");
            }
            return View(email);
        }

        [AllowAnonymous]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        [AllowAnonymous]
        public IActionResult ResetPassword(string token, string email)
        {
            var model = new ResetPassword { Token = token, Email = email };
            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword(ResetPassword resetPassword)
        {
            if (!ModelState.IsValid)
                return View(resetPassword);

            var user = await userManager.FindByEmailAsync(resetPassword.Email);
            if (user == null)
                RedirectToAction("ResetPasswordConfirmation");

            var resetPassResult = await userManager.ResetPasswordAsync(user, resetPassword.Token, resetPassword.Password);
            if (!resetPassResult.Succeeded)
            {
                foreach (var error in resetPassResult.Errors)
                    ModelState.AddModelError(error.Code, error.Description);
                return View();
            }

            return RedirectToAction("ResetPasswordConfirmation");
        }

        public IActionResult ResetPasswordConfirmation()
        {
            return View();
        }
    }

    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class HeartbeatController : ControllerBase
    {
        [HttpGet]
        public IActionResult Get()
        {
            return Ok(new { status = "alive" });
        }
    }
}