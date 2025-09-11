using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Threading.Tasks;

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

        // تسجيل الدخول التلقائي باستخدام اسم المستخدم من الدومين (بدون اسم الدومين)
        // تسجيل الدخول التلقائي مع Debug للتحقق من المشكلة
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
                // جلب معلومات المستخدم من الدومين
                string computerName = Environment.MachineName;
                string fullDomainUserName = Environment.UserDomainName + "\\" + Environment.UserName;
                string userName = Environment.UserName; // الجزء بعد الـ \ فقط

                // Debug: تسجيل القيم للتحقق
                ViewBag.DebugInfo = $"Computer: {computerName}, Full: {fullDomainUserName}, UserName: {userName}";

                // البحث عن المستخدم باستخدام userName فقط (الجزء بعد \)
                AppUser appUser = await userManager.FindByNameAsync(userName);

                if (appUser != null)
                {
                    // Debug: التحقق من تطابق الأسماء
                    if (appUser.UserName.Equals(userName, StringComparison.Ordinal))
                    {
                        // تسجيل الدخول التلقائي
                        await signInManager.SignInAsync(appUser, isPersistent: false);

                        // إعادة التوجيه للصفحة المطلوبة أو الرئيسية
                        return Redirect(returnUrl ?? "/");
                    }
                    else
                    {
                        // عدم تطابق الأسماء
                        ViewBag.ErrorMessage = $"عدم تطابق الأسماء! المطلوب: '{userName}' الموجود: '{appUser.UserName}'";
                        ViewBag.ComputerName = computerName;
                        ViewBag.FullDomainUser = fullDomainUserName;
                        ViewBag.UserName = userName;
                        ViewBag.DatabaseUserName = appUser.UserName;
                        return View("AccessDenied");
                    }
                }
                else
                {
                    // رفض تسجيل الدخول - المستخدم غير موجود
                    ViewBag.ErrorMessage = $"تم رفض تسجيل الدخول. المستخدم '{userName}' غير موجود في قاعدة البيانات.";
                    ViewBag.ComputerName = computerName;
                    ViewBag.FullDomainUser = fullDomainUserName;
                    ViewBag.UserName = userName;
                    return View("AccessDenied");
                }
            }
            catch (Exception ex)
            {
                // في حالة حدوث خطأ
                ViewBag.ErrorMessage = $"حدث خطأ في تسجيل الدخول: {ex.Message}";
                ViewBag.ComputerName = Environment.MachineName;
                ViewBag.FullDomainUser = Environment.UserDomainName + "\\" + Environment.UserName;
                ViewBag.UserName = Environment.UserName;
                return View("AccessDenied");
            }
        }

        // أضف هذا في AccountController للاختبار
        [AllowAnonymous]
        public IActionResult TestDebug()
        {
            ViewBag.IsAuthenticated = User.Identity.IsAuthenticated;
            ViewBag.CurrentUser = User.Identity.Name;
            ViewBag.ComputerName = Environment.MachineName;
            ViewBag.FullDomainUser = Environment.UserDomainName + "\\" + Environment.UserName;
            ViewBag.UserName = Environment.UserName;

            return View("AccessDenied");
        }
        // إزالة دالة Login POST لأننا لا نحتاجها بعد الآن
        // [HttpPost] Login method removed

        [HttpPost]
        public IActionResult ResetTimeout()
        {
            HttpContext.Session.SetInt32("SessionTimeout", 480); // إعادة ضبط الجلسة إلى 480 دقيقة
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

        [Route("api/[controller]")]
        [ApiController]
        [Authorize]
        public class HeartbeatController : ControllerBase
        {
            [HttpGet]
            public IActionResult Get()
            {
                // يمكن إضافة أي منطق إضافي هنا مثل تسجيل آخر نشاط للمستخدم
                return Ok(new { status = "alive" });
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
}