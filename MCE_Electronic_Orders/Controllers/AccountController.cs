using MCE_Electronic_Orders.Models;
using MCE_Electronic_Orders.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private UserManager<AppUser> userManager;
        private SignInManager<AppUser> signInManager;
        private readonly IConfiguration _configuration;
        private readonly IOtpService _otpService;
        private readonly EmailHelper _emailHelper;
        private readonly ILogger<AccountController> _logger;

        public AccountController(UserManager<AppUser> userMgr, SignInManager<AppUser> signinMgr, IConfiguration configuration, IOtpService otpService, EmailHelper emailHelper, ILogger<AccountController> logger)
        {
            userManager = userMgr;
            signInManager = signinMgr;
            _configuration = configuration;
            _otpService = otpService;
            _emailHelper = emailHelper;
            _logger = logger;
        }

        /// <summary>
        /// Check if user is an active employee in the payroll system
        /// Returns: 0 = not found, 1 = active employee, 2 = inactive employee
        /// </summary>
        private async Task<int> CheckActiveEmployeeAsync(string username)
        {
            try
            {
                using (var conn = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    await conn.OpenAsync();
                    
                    // First check if employee exists
                    using (var checkCmd = new OracleCommand(@"
                        SELECT COUNT(*) 
                        FROM EISPAY.PAY_PERSONNEL_INFO 
                        WHERE PPI_SCC_NO = CASE
                                               WHEN REGEXP_LIKE(:p_username, '^[0-9]+$')
                                               THEN TO_NUMBER(:p_username)
                                           END", conn))
                    {
                        checkCmd.Parameters.Add("p_username", OracleDbType.Varchar2).Value = username ?? (object)DBNull.Value;
                        var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                        
                        if (exists == 0)
                            return 0; // Employee not found
                    }
                    
                    // Check if employee is active
                    using (var activeCmd = new OracleCommand(@"
                        SELECT COUNT(*) 
                        FROM EISPAY.PAY_PERSONNEL_INFO 
                        WHERE PPI_SCC_NO = CASE
                                               WHEN REGEXP_LIKE(:p_username, '^[0-9]+$')
                                               THEN TO_NUMBER(:p_username)
                                           END
                          AND PPI_HRPPI_STATUS = 1", conn))
                    {
                        activeCmd.Parameters.Add("p_username", OracleDbType.Varchar2).Value = username ?? (object)DBNull.Value;
                        var isActive = Convert.ToInt32(await activeCmd.ExecuteScalarAsync());
                        
                        return isActive > 0 ? 1 : 2; // 1 = active, 2 = inactive
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking active employee status for username {Username}", username);
                return 0; // Treat errors as "not found" for security
            }
        }

        [AllowAnonymous]
        public IActionResult Login(string returnUrl)
        {
            Login login = new Login();
            login.ReturnUrl = returnUrl;

            return View(login);
        }

        //[AllowAnonymous]
        //public IActionResult ResetPassword()
        //{
        //    return View();
        //}

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(Login login)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    AppUser appUser = await userManager.FindByEmailAsync(login.Email);

                    if (appUser != null)
                    {
                        // Check if user is an active employee
                        var employeeStatus = await CheckActiveEmployeeAsync(appUser.UserName);
                        
                        if (employeeStatus == 0)
                        {
                            ModelState.AddModelError(nameof(login.Email), "موظف غير موجود  ");
                            return View(login);
                        }
                        else if (employeeStatus == 2)
                        {
                            ModelState.AddModelError(nameof(login.Email), "موظف غير فعال");
                            return View(login);
                        }

                        // التحقق من كلمة المرور أولاً
                        var passwordCheck = await userManager.CheckPasswordAsync(appUser, login.Password);
                        if (passwordCheck)
                        {
                            // تم تهميش كود OTP بناءً على طلب المستخدم للدخول المباشر
                            /*
                            // استثناء الأدمن (USERTYPE == 3) من الـ OTP
                            if (appUser.USERTYPE == 3)
                            {
                                await signInManager.SignOutAsync();
                                await signInManager.SignInAsync(appUser, login.RememberMe);
                                return Redirect(login.ReturnUrl ?? "/");
                            }

                            if (string.IsNullOrEmpty(appUser.PHONENUM))
                            {
                                // Redirect to update phone number page if not registered
                                return RedirectToAction("UpdatePhoneAndVerify", new { userId = appUser.Id, returnUrl = login.ReturnUrl, rememberMe = login.RememberMe });
                            }

                            // توليد وإرسال رمز OTP
                            var otpCode = _otpService.GenerateOtp();
                            await _otpService.StoreOtpAsync(appUser.Id, otpCode);
                            var smsResult = await _otpService.SendOtpSmsAsync(appUser.PHONENUM, otpCode);

                            if (smsResult.Success)
                            {
                                return RedirectToAction("LoginStep2", new { userId = appUser.Id, returnUrl = login.ReturnUrl, rememberMe = login.RememberMe });
                            }
                            else
                            {
                                ModelState.AddModelError("", "فشل إرسال رمز التحقق: " + smsResult.ErrorMessage);
                                return View(login);
                            }
                            */

                            // تسجيل الدخول المباشر لجميع المستخدمين
                            await signInManager.SignOutAsync();

                            // تأجيل تسجيل الدخول للأدمن حتى يختار السوق
                            if (appUser.USERTYPE == 3)
                            {
                                HttpContext.Session.SetString("PendingAdminId", appUser.Id);
                                HttpContext.Session.SetString("PendingAdminRememberMe", login.RememberMe.ToString());
                                return RedirectToAction("SelectMarket", new { returnUrl = login.ReturnUrl ?? "/" });
                            }
                            else
                            {
                                await signInManager.SignInAsync(appUser, login.RememberMe);
                                return Redirect(login.ReturnUrl ?? "/");
                            }
                        }
                    }

                    ModelState.AddModelError(nameof(login.Email), "خطأ في تسجيل الدخول:الايميل او كلمة المرور غير صحيحة");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login for email {Email}", login.Email);
                ModelState.AddModelError("", "حدث خطأ غير متوقع: " + ex.Message);
            }

            return View(login);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> UpdatePhoneAndVerify(string userId, string returnUrl, bool rememberMe)
        {
            if (string.IsNullOrEmpty(userId)) return RedirectToAction("Login");
            
            var user = await userManager.FindByIdAsync(userId);
            if (user == null) return RedirectToAction("Login");

            var model = new UpdatePhoneViewModel
            {
                UserId = userId,
                ReturnUrl = returnUrl,
                RememberMe = rememberMe
            };

            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePhoneAndVerify(UpdatePhoneViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await userManager.FindByIdAsync(model.UserId);
            if (user == null) return RedirectToAction("Login");

            // تأكد من أن الرقم غير مستخدم من قبل مستخدم آخر (اختياري، لكن مفضل)
            var existingUser = await userManager.Users.FirstOrDefaultAsync(u => u.PHONENUM == model.PhoneNumber && u.Id != user.Id);
            if (existingUser != null)
            {
                ModelState.AddModelError("PhoneNumber", "رقم الهاتف هذا مسجل لمستخدم آخر");
                return View(model);
            }

            // تحديث رقم الهاتف
            user.PHONENUM = model.PhoneNumber;
            var updateResult = await userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                ModelState.AddModelError("", "فشل تحديث رقم الهاتف. يرجى المحاولة لاحقاً.");
                return View(model);
            }

            // إرسال OTP بعد التحديث مباشرة
            var otpCode = _otpService.GenerateOtp();
            await _otpService.StoreOtpAsync(user.Id, otpCode);
            var smsResult = await _otpService.SendOtpSmsAsync(user.PHONENUM, otpCode);

            if (smsResult.Success)
            {
                return RedirectToAction("LoginStep2", new { userId = user.Id, returnUrl = model.ReturnUrl, rememberMe = model.RememberMe });
            }
            else
            {
                ModelState.AddModelError("", "تم تحديث الرقم ولكن فشل إرسال رمز التحقق: " + smsResult.ErrorMessage);
                return View(model);
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> LoginStep2(string userId, string returnUrl, bool rememberMe)
        {
            if (string.IsNullOrEmpty(userId)) return RedirectToAction("Login");

            var user = await userManager.FindByIdAsync(userId);
            if (user == null) return RedirectToAction("Login");

            var model = new LoginStep2ViewModel
            {
                UserId = userId,
                PhoneNumber = user.PHONENUM,
                ReturnUrl = returnUrl,
                RememberMe = rememberMe
            };

            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LoginStep2(LoginStep2ViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await userManager.FindByIdAsync(model.UserId);
            if (user == null) return RedirectToAction("Login");

            var isOtpValid = await _otpService.ValidateOtpAsync(user.Id, model.OtpCode);
            if (!isOtpValid)
            {
                ModelState.AddModelError("OtpCode", "رمز التحقق غير صحيح أو انتهت صلاحيته");
                model.PhoneNumber = user.PHONENUM;
                return View(model);
            }

            // تسجيل الدخول الفعلي بعد نجاح OTP
            await signInManager.SignOutAsync();
            await signInManager.SignInAsync(user, model.RememberMe);
            
            await _otpService.ResetFailedAttemptsAsync(user.Id);

            return Redirect(model.ReturnUrl ?? "/");
        }
        [HttpPost]

        public IActionResult ResetTimeout()
        {
            HttpContext.Session.SetInt32("SessionTimeout", 480); // إعادة ضبط الجلسة إلى 480 دقيقة
            return Json(new { timeout = 480 });
        }
        public async Task<IActionResult> Logout()
        {
            // تنظيف بيانات السوق من الجلسة في حال تسجيل الخروج
            HttpContext.Session.Remove("SelectedMarketId");
            HttpContext.Session.Remove("SelectedMarketName");
            HttpContext.Session.Remove("SelectedMarketIp");
            HttpContext.Session.Remove("SelectedMarketConnString");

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
                return Ok(new { status = "alive" });
            }
        }
        [AllowAnonymous]
        public async Task<IActionResult> LoginTwoStep(string email, string returnUrl)
        {
            var user = await userManager.FindByEmailAsync(email);

            var token = await userManager.GenerateTwoFactorTokenAsync(user, "Email");

            bool emailResponse = _emailHelper.SendEmailTwoFactorCode(user.Email, token);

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

            // التوجيه إلى صفحة إعادة تعيين كلمة المرور مع OTP
            return RedirectToAction("ResetPasswordWithOtp", new { userId = user.Id });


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

     //OTP
        [Authorize]
        public async Task<IActionResult> ChangePassword()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            var model = new ChangePasswordWithOtpViewModel
            {
                PhoneNumber = user.PHONENUM
            };

            return View(model);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> RequestOtp()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false, message = "المستخدم غير موجود" });
            }

            if (string.IsNullOrEmpty(user.PHONENUM))
            {
                return Json(new { success = false, message = "رقم الهاتف غير مسجل في النظام" });
            }

            var canRequest = await _otpService.CanRequestNewOtpAsync(user.Id);
            if (!canRequest)
            {
                return Json(new { success = false, message = "يرجى الانتظار دقيقة واحدة قبل طلب رمز جديد" });
            }

            var isBlocked = await _otpService.IsUserBlockedAsync(user.Id);
            if (isBlocked)
            {
                return Json(new { success = false, message = "تم حظر حسابك مؤقتاً بسبب المحاولات الفاشلة المتكررة. يرجى المحاولة بعد 15 دقيقة" });
            }

            var otpCode = _otpService.GenerateOtp();
            await _otpService.StoreOtpAsync(user.Id, otpCode);

            var smsResult = await _otpService.SendOtpSmsAsync(user.PHONENUM, otpCode);

            if (smsResult.Success)
            {
                return Json(new { 
                    success = true, 
                    message = "تم إرسال رمز التحقق إلى رقم هاتفك المسجل" 
                });
            }
            else
            {
                // إرجاع رسالة خطأ مفصلة
                return Json(new { 
                    success = false, 
                    message = $"فشل في مرحلة: {smsResult.Stage}",
                    errorDetails = smsResult.ErrorMessage,
                    technicalDetails = smsResult.TechnicalDetails,
                    httpStatusCode = smsResult.HttpStatusCode
                });
            }
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordWithOtpViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            var isBlocked = await _otpService.IsUserBlockedAsync(user.Id);
            if (isBlocked)
            {
                ModelState.AddModelError("", "تم حظر حسابك مؤقتاً بسبب المحاولات الفاشلة المتكررة. يرجى المحاولة بعد 15 دقيقة");
                return View(model);
            }

            var isOtpValid = await _otpService.ValidateOtpAsync(user.Id, model.OtpCode);
            if (!isOtpValid)
            {
                await _otpService.IncrementFailedAttemptsAsync(user.Id);
                var failedAttempts = await _otpService.GetFailedAttemptsAsync(user.Id);
                var remainingAttempts = 3 - failedAttempts;

                if (remainingAttempts > 0)
                {
                    ModelState.AddModelError("OtpCode", $"رمز التحقق غير صحيح. المحاولات المتبقية: {remainingAttempts}");
                }
                else
                {
                    ModelState.AddModelError("", "تم حظر حسابك مؤقتاً بسبب المحاولات الفاشلة المتكررة. يرجى المحاولة بعد 15 دقيقة");
                }

                model.PhoneNumber = user.PHONENUM;
                return View(model);
            }

            var passwordCheck = await userManager.CheckPasswordAsync(user, model.CurrentPassword);
            if (!passwordCheck)
            {
                ModelState.AddModelError("CurrentPassword", "كلمة المرور الحالية غير صحيحة");
                model.PhoneNumber = user.PHONENUM;
                return View(model);
            }

            var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (result.Succeeded)
            {
                await _otpService.ResetFailedAttemptsAsync(user.Id);
                await signInManager.RefreshSignInAsync(user);

                TempData["SuccessMessage"] = "تم تغيير كلمة المرور بنجاح";
                return RedirectToAction("Index", "Home");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            model.PhoneNumber = user.PHONENUM;
            return View(model);
        }
    


        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPasswordWithOtp(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login");
            }

            var user = await userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            var model = new ResetPasswordWithOtpViewModel
            {
                UserId = userId,
                PhoneNumber = user.PHONENUM
            };

            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> RequestResetOtp(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { success = false, message = "المستخدم غير موجود" });
            }

            var user = await userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Json(new { success = false, message = "المستخدم غير موجود" });
            }

            if (string.IsNullOrEmpty(user.PHONENUM))
            {
                return Json(new { success = false, message = "رقم الهاتف غير مسجل في النظام" });
            }

            var canRequest = await _otpService.CanRequestNewOtpAsync(user.Id);
            if (!canRequest)
            {
                return Json(new { success = false, message = "يرجى الانتظار دقيقة واحدة قبل طلب رمز جديد" });
            }

            var isBlocked = await _otpService.IsUserBlockedAsync(user.Id);
            if (isBlocked)
            {
                return Json(new { success = false, message = "تم حظر حسابك مؤقتاً بسبب المحاولات الفاشلة المتكررة. يرجى المحاولة بعد 15 دقيقة" });
            }

            var otpCode = _otpService.GenerateOtp();
            await _otpService.StoreOtpAsync(user.Id, otpCode);

            var smsResult = await _otpService.SendOtpSmsAsync(user.PHONENUM, otpCode);
            
            if (smsResult.Success)
            {
                return Json(new { 
                    success = true, 
                    message = "تم إرسال رمز التحقق إلى رقم هاتفك المسجل" 
                });
            }
            else
            {
                // إرجاع رسالة خطأ مفصلة
                return Json(new { 
                    success = false, 
                    message = $"فشل في مرحلة: {smsResult.Stage}",
                    errorDetails = smsResult.ErrorMessage,
                    technicalDetails = smsResult.TechnicalDetails,
                    httpStatusCode = smsResult.HttpStatusCode
                });
            }
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPasswordWithOtp(ResetPasswordWithOtpViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await userManager.FindByIdAsync(model.UserId);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            var isBlocked = await _otpService.IsUserBlockedAsync(user.Id);
            if (isBlocked)
            {
                ModelState.AddModelError("", "تم حظر حسابك مؤقتاً بسبب المحاولات الفاشلة المتكررة. يرجى المحاولة بعد 15 دقيقة");
                model.PhoneNumber = user.PHONENUM;
                return View(model);
            }

            var isOtpValid = await _otpService.ValidateOtpAsync(user.Id, model.OtpCode);
            if (!isOtpValid)
            {
                await _otpService.IncrementFailedAttemptsAsync(user.Id);
                var failedAttempts = await _otpService.GetFailedAttemptsAsync(user.Id);
                var remainingAttempts = 3 - failedAttempts;

                if (remainingAttempts > 0)
                {
                    ModelState.AddModelError("OtpCode", $"رمز التحقق غير صحيح. المحاولات المتبقية: {remainingAttempts}");
                }
                else
                {
                    ModelState.AddModelError("", "تم حظر حسابك مؤقتاً بسبب المحاولات الفاشلة المتكررة. يرجى المحاولة بعد 15 دقيقة");
                }
                
                model.PhoneNumber = user.PHONENUM;
                return View(model);
            }

            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var result = await userManager.ResetPasswordAsync(user, token, model.NewPassword);

            if (result.Succeeded)
            {
                await _otpService.ResetFailedAttemptsAsync(user.Id);
                TempData["SuccessMessage"] = "تم إعادة تعيين كلمة المرور بنجاح. يمكنك الآن تسجيل الدخول.";
                return RedirectToAction("Login");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            model.PhoneNumber = user.PHONENUM;
            return View(model);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");

            var model = new ProfileViewModel
            {
                UserName = user.UserName,
                FullName = await GetUserFullName(user.UserName),
                Email = user.Email,
                PhoneNumber = user.PHONENUM,
                BranchId = user.BRANCHID,
                BranchName = await GetBranchName(user.BRANCHID)
            };

            return View(model);
        }

        private async Task<string> GetUserFullName(string userName)
        {
            if (string.IsNullOrEmpty(userName) || !Regex.IsMatch(userName, @"^[0-9]+$")) 
                return userName;

            try
            {
                string connString = _configuration.GetConnectionString("DefaultConnection");
                using (var conn = new OracleConnection(connString))
                {
                    await conn.OpenAsync();
                    string sql = "SELECT PPI_ANAME FROM EISPAY.PAY_PERSONNEL_INFO WHERE PPI_SCC_NO = :userName";
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add(new OracleParameter("userName", userName));
                        var result = await cmd.ExecuteScalarAsync();
                        return result?.ToString() ?? userName;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching full name for user {UserName}", userName);
                return userName;
            }
        }

        private async Task<string> GetBranchName(string branchId)
        {
            if (string.IsNullOrEmpty(branchId)) return "غير محدد";

            try
            {
                string connString = _configuration.GetConnectionString("DefaultConnection");
                using (var conn = new OracleConnection(connString))
                {
                    await conn.OpenAsync();
                    // استخدام STORE_CODE في الربط كما هو متبع في شاشة المستخدمين
                    string sql = "SELECT MARKET_NAME FROM COMMDIV.MARKETS WHERE TO_CHAR(STORE_CODE) = :branchId";
                    using (var cmd = new OracleCommand(sql, conn))
                    {
                        cmd.Parameters.Add(new OracleParameter("branchId", branchId));
                        var result = await cmd.ExecuteScalarAsync();
                        return result?.ToString() ?? "فرع غير معروف";
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching branch name for ID {BranchId}", branchId);
                return "خطأ في جلب الاسم";
            }
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePhone(string phoneNumber)
        {
            if (string.IsNullOrEmpty(phoneNumber)) return Json(new { success = false, message = "رقم الهاتف مطلوب" });

            var user = await userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "المستخدم غير موجود" });

            // التاكد من ان الرقم غير مستخدم من قبل مستخدم اخر
            var existingUser = await userManager.Users.FirstOrDefaultAsync(u => u.PHONENUM == phoneNumber && u.Id != user.Id);
            if (existingUser != null)
            {
                return Json(new { success = false, message = "رقم الهاتف هذا مسجل لمستخدم آخر" });
            }

            user.PHONENUM = phoneNumber;
            var result = await userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                return Json(new { success = true, message = "تم تحديث رقم الهاتف بنجاح" });
            }

            return Json(new { success = false, message = "فشل تحديث البيانات في قاعدة البيانات" });
        }

        // ============================================================
        // 🏪 صفحة اختيار السوق للأدمن بعد تسجيل الدخول
        // ============================================================

        [AllowAnonymous]
        public async Task<IActionResult> SelectMarket(string returnUrl)
        {
            var pendingUserId = HttpContext.Session.GetString("PendingAdminId");
            if (string.IsNullOrEmpty(pendingUserId))
                return RedirectToAction("Login");

            var user = await userManager.FindByIdAsync(pendingUserId);
            if (user == null || user.USERTYPE != 3)
                return RedirectToAction("Login");

            var model = new SelectMarketViewModel
            {
                ReturnUrl = returnUrl ?? "/",
                Markets = await GetActiveMarketsAsync()
            };

            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SelectMarket(string selectedMarketId, string returnUrl)
        {
            var pendingUserId = HttpContext.Session.GetString("PendingAdminId");
            if (string.IsNullOrEmpty(pendingUserId))
                return RedirectToAction("Login");

            var user = await userManager.FindByIdAsync(pendingUserId);
            if (user == null || user.USERTYPE != 3)
                return RedirectToAction("Login");

            if (!string.IsNullOrEmpty(selectedMarketId))
            {
                var markets = await GetActiveMarketsAsync();
                var selected = markets.FirstOrDefault(m => m.MarketId == selectedMarketId);

                if (selected != null)
                {
                    // حفظ معلومات السوق المختار في الـ Session
                    HttpContext.Session.SetString("SelectedMarketId", selected.MarketId);
                    HttpContext.Session.SetString("SelectedMarketName", selected.MarketName);
                    HttpContext.Session.SetString("SelectedMarketIp", selected.IpAddress);

                    // بناء connection string من قالب DefaultConnection1 مع تعويض IP
                    string connTemplate = _configuration.GetConnectionString("DefaultConnection1");
                    string newConn = System.Text.RegularExpressions.Regex.Replace(
                        connTemplate,
                        @"HOST=([^)]+)",
                        $"HOST={selected.IpAddress}");
                    HttpContext.Session.SetString("SelectedMarketConnString", newConn);
                }
            }
            else
            {
                // إذا لم يختر سوقاً (اختار الدخول بدون سوق) -> مسح بيانات السوق من الـ Session للرجوع للمركزي
                HttpContext.Session.Remove("SelectedMarketId");
                HttpContext.Session.Remove("SelectedMarketName");
                HttpContext.Session.Remove("SelectedMarketIp");
                HttpContext.Session.Remove("SelectedMarketConnString");
            }

            // الآن نقوم بتسجيل الدخول الفعلي
            bool rememberMe = false;
            if (bool.TryParse(HttpContext.Session.GetString("PendingAdminRememberMe"), out bool parsed))
                rememberMe = parsed;

            await signInManager.SignInAsync(user, rememberMe);
            
            // تنظيف الـ Session
            HttpContext.Session.Remove("PendingAdminId");
            HttpContext.Session.Remove("PendingAdminRememberMe");

            return Redirect(returnUrl ?? "/");
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SkipMarketSelection(string returnUrl)
        {
            var pendingUserId = HttpContext.Session.GetString("PendingAdminId");
            if (string.IsNullOrEmpty(pendingUserId))
                return RedirectToAction("Login");

            var user = await userManager.FindByIdAsync(pendingUserId);
            if (user == null || user.USERTYPE != 3)
                return RedirectToAction("Login");

            // تخطي اختيار السوق -> مسح الجلسة للرجوع للإعدادات الافتراضية
            HttpContext.Session.Remove("SelectedMarketId");
            HttpContext.Session.Remove("SelectedMarketName");
            HttpContext.Session.Remove("SelectedMarketIp");
            HttpContext.Session.Remove("SelectedMarketConnString");

            // تسجيل الدخول الفعلي
            bool rememberMe = false;
            if (bool.TryParse(HttpContext.Session.GetString("PendingAdminRememberMe"), out bool parsed))
                rememberMe = parsed;

            await signInManager.SignInAsync(user, rememberMe);
            
            HttpContext.Session.Remove("PendingAdminId");
            HttpContext.Session.Remove("PendingAdminRememberMe");

            return Redirect(returnUrl ?? "/");
        }

        /// <summary>
        /// جلب قائمة الأسواق النشطة من البروسيجر COMMDIV.GET_ACTIVE_MARKETS_IP
        /// </summary>
        private async Task<List<MarketOption>> GetActiveMarketsAsync()
        {
            var list = new List<MarketOption>();
            try
            {
                string connString = _configuration.GetConnectionString("DefaultConnection");
                using (var conn = new OracleConnection(connString))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand("COMMDIV.GET_ACTIVE_MARKETS_IP", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        var cursorParam = cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor);
                        cursorParam.Direction = ParameterDirection.Output;

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                list.Add(new MarketOption
                                {
                                    MarketId = reader["MARKET_ID"].ToString(),
                                    MarketName = reader["MARKET_NAME"].ToString(),
                                    IpAddress = reader["IP_ADDRESS"].ToString().Trim()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching active markets from COMMDIV.GET_ACTIVE_MARKETS_IP");
            }
            return list;
        }
    }
}
