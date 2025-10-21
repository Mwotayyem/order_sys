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

                // 🔹 الطريقة 1: جلب اسم المستخدم من Windows مباشرة
                string windowsUserName = System.Security.Principal.WindowsIdentity.GetCurrent().Name;

                // سيعطي: MCE\mtaeem
                if (!string.IsNullOrEmpty(windowsUserName))
                {
                    if (windowsUserName.Contains("\\"))
                    {
                        // فصل الدومين عن اليوزر نيم
                        userName = windowsUserName.Split('\\')[1].ToLower(); // mtaeem
                    }
                    else
                    {
                        userName = windowsUserName.ToLower();
                    }
                }

                // 🔹 الطريقة 2: إذا فشلت الطريقة الأولى
                if (string.IsNullOrEmpty(userName))
                {
                    userName = Environment.UserName.ToLower();
                }

                // التحقق من وجود اسم المستخدم
                if (string.IsNullOrEmpty(userName))
                {
                    ViewBag.ErrorMessage = "❌ لا يمكن الحصول على اسم المستخدم";
                    return View("AccessDenied");
                }

                // 🔍 البحث عن المستخدم في قاعدة البيانات AspNetUsers
                // الطريقة 1: البحث بـ FindByNameAsync (يبحث في NormalizedUserName)
                AppUser appUser = await userManager.FindByNameAsync(userName);

                // الطريقة 2: إذا لم يجده، ابحث مباشرة في الجدول
                if (appUser == null)
                {
                    var dbContext = userManager.Users;
                    appUser = dbContext.FirstOrDefault(u =>
                        u.UserName.ToLower() == userName.ToLower() ||
                        u.NormalizedUserName.ToLower() == userName.ToLower());
                }

                // الطريقة 3: جرب مع الـ Domain
                if (appUser == null && !string.IsNullOrEmpty(windowsUserName))
                {
                    var dbContext = userManager.Users;
                    appUser = dbContext.FirstOrDefault(u =>
                        u.UserName.ToLower() == windowsUserName.ToLower());
                }

                if (appUser != null)
                {
                    // ✅ تسجيل الدخول
                    await signInManager.SignInAsync(appUser, isPersistent: false);
                    return Redirect(returnUrl ?? "/");
                }
                else
                {
                    // ❌ المستخدم غير موجود - جمع معلومات للتصحيح
                    var dbContext = userManager.Users;
                    var allUsers = dbContext.Select(u => u.UserName).Take(10).ToList();

                    ViewBag.ErrorMessage = $"المستخدم '{userName}' غير موجود في جدول AspNetUsers";
                    ViewBag.UserName = userName;
                    ViewBag.FullUserName = windowsUserName;
                    ViewBag.ExistingUsers = string.Join(", ", allUsers);
                    ViewBag.SqlQuery = $@"
-- تحقق من وجود المستخدم:
SELECT UserName, NormalizedUserName FROM AspNetUsers WHERE LOWER(UserName) = '{userName.ToLower()}';

-- لإضافة المستخدم:
INSERT INTO AspNetUsers (
    Id, UserName, NormalizedUserName, 
    PhoneNum, BranchId, UserType, 
    EmailConfirmed, PhoneNumberConfirmed, 
    TwoFactorEnabled, LockoutEnabled, AccessFailedCount
) VALUES (
    SYS_GUID(), 
    '{userName}', 
    '{userName.ToUpper()}', 
    '', '', 1, 
    0, 0, 0, 0, 0
);
COMMIT;";
                    return View("AccessDenied");
                }
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = $"❌ خطأ: {ex.Message}";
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