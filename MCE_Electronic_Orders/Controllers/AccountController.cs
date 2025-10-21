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

        // تسجيل الدخول التلقائي مع طرق متعددة للحصول على اسم المستخدم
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
                string domainName = null;
                string fullUserName = null;
                var debugInfo = new Dictionary<string, string>();

                // الطريقة الأولى: من HttpContext.User
                if (HttpContext.User?.Identity?.IsAuthenticated == true)
                {
                    fullUserName = HttpContext.User.Identity.Name;
                    debugInfo.Add("HttpContext.User.Identity.Name", fullUserName ?? "null");
                }

                // الطريقة الثانية: من Server Variables عبر Request.ServerVariables (إذا كان متاحاً)
                try
                {
                    var serverVariables = HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IServerVariablesFeature>();
                    if (serverVariables != null)
                    {
                        var remoteUser = serverVariables["REMOTE_USER"];
                        var authUser = serverVariables["AUTH_USER"];
                        var logonUser = serverVariables["LOGON_USER"];

                        debugInfo.Add("REMOTE_USER", remoteUser ?? "null");
                        debugInfo.Add("AUTH_USER", authUser ?? "null");
                        debugInfo.Add("LOGON_USER", logonUser ?? "null");

                        if (string.IsNullOrEmpty(fullUserName))
                        {
                            fullUserName = remoteUser ?? authUser ?? logonUser;
                        }
                    }
                }
                catch (Exception ex)
                {
                    debugInfo.Add("ServerVariables_Error", ex.Message);
                }

                // الطريقة الثالثة: من Headers
                var headers = HttpContext.Request.Headers;
                var headerKeys = new[] { "REMOTE_USER", "AUTH_USER", "LOGON_USER", "X-FORWARDED-USER", "X-USER" };

                foreach (var key in headerKeys)
                {
                    if (headers.ContainsKey(key) && headers[key].Count > 0)
                    {
                        var value = headers[key].ToString();
                        debugInfo.Add($"Header_{key}", value);
                        if (string.IsNullOrEmpty(fullUserName) && !string.IsNullOrEmpty(value))
                        {
                            fullUserName = value;
                        }
                    }
                    else
                    {
                        debugInfo.Add($"Header_{key}", "not found");
                    }
                }

                // الطريقة الرابعة: من Windows Identity (إذا كان متاحاً)
                try
                {
                    if (HttpContext.User.Identity is System.Security.Principal.WindowsIdentity windowsId)
                    {
                        debugInfo.Add("WindowsIdentity.Name", windowsId.Name ?? "null");
                        debugInfo.Add("WindowsIdentity.AuthenticationType", windowsId.AuthenticationType ?? "null");

                        if (string.IsNullOrEmpty(fullUserName))
                        {
                            fullUserName = windowsId.Name;
                        }
                    }
                }
                catch (Exception ex)
                {
                    debugInfo.Add("WindowsIdentity_Error", ex.Message);
                }

                // الطريقة الخامسة: من Environment كحل أخير (سيعطي معلومات السيرفر)
                if (string.IsNullOrEmpty(fullUserName))
                {
                    fullUserName = $"{Environment.UserDomainName}\\{Environment.UserName}";
                    debugInfo.Add("Environment_Warning", "استخدام معلومات السيرفر - قد لا تكون دقيقة");
                }

                debugInfo.Add("Final_FullUserName", fullUserName ?? "null");

                // تحليل اسم المستخدم
                if (!string.IsNullOrEmpty(fullUserName))
                {
                    if (fullUserName.Contains("\\"))
                    {
                        var parts = fullUserName.Split('\\');
                        domainName = parts[0];
                        userName = parts[1];
                    }
                    else if (fullUserName.Contains("@"))
                    {
                        var parts = fullUserName.Split('@');
                        userName = parts[0];
                        domainName = parts.Length > 1 ? parts[1] : "";
                    }
                    else
                    {
                        userName = fullUserName;
                    }
                }

                // معلومات إضافية للتصحيح
                ViewBag.DebugInfo = string.Join(", ", debugInfo.Select(kv => $"{kv.Key}: {kv.Value}"));
                ViewBag.ServerVariables = debugInfo;

                if (string.IsNullOrEmpty(userName))
                {
                    ViewBag.ErrorMessage = "لا يمكن الحصول على معلومات المستخدم من أي مصدر متاح";
                    ViewBag.TechnicalInfo = "جرب الحلول التالية:\n1. تفعيل Windows Authentication في IIS\n2. التأكد من انضمام الكمبيوتر للدومين\n3. استخدام Internet Explorer";
                    return View("AccessDenied");
                }

                // البحث عن المستخدم في قاعدة البيانات
                AppUser appUser = await userManager.FindByNameAsync(userName);

                if (appUser != null)
                {
                    if (appUser.UserName.Equals(userName, StringComparison.OrdinalIgnoreCase))
                    {
                        await signInManager.SignInAsync(appUser, isPersistent: false);
                        return Redirect(returnUrl ?? "/");
                    }
                    else
                    {
                        ViewBag.ErrorMessage = $"عدم تطابق الأسماء! المطلوب: '{userName}' الموجود: '{appUser.UserName}'";
                        ViewBag.UserName = userName;
                        ViewBag.DatabaseUserName = appUser.UserName;
                        ViewBag.FullDomainUser = fullUserName;
                        ViewBag.DomainName = domainName;
                        ViewBag.ComputerName = Environment.MachineName;
                        return View("AccessDenied");
                    }
                }
                else
                {
                    ViewBag.ErrorMessage = $"المستخدم '{userName}' غير موجود في قاعدة البيانات";
                    ViewBag.UserName = userName;
                    ViewBag.FullDomainUser = fullUserName;
                    ViewBag.DomainName = domainName;
                    ViewBag.ComputerName = Environment.MachineName;
                    return View("AccessDenied");
                }
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = $"حدث خطأ في تسجيل الدخول: {ex.Message}";
                ViewBag.TechnicalInfo = ex.StackTrace;
                ViewBag.ComputerName = Environment.MachineName;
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