using MCE_Electronic_Orders.Auth;
using MCE_Electronic_Orders.Models;
using MCE_Electronic_Orders.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]
    public class AdminController : Controller
    {
        private UserManager<AppUser> userManager;
        private RoleManager<IdentityRole> roleManager;
        private IPasswordHasher<AppUser> passwordHasher;
        private SignInManager<AppUser> signInManager;
        private readonly IConfiguration _configuration;

        public ModelContext _context = new ModelContext();
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();

        public AdminController(UserManager<AppUser> usrMgr, RoleManager<IdentityRole> roleMgr, IPasswordHasher<AppUser> passwordHash,
            SignInManager<AppUser> signinMgr, ModelContext Commdiv, AppIdentityDbContext iden, IConfiguration configuration)
        {
            userManager = usrMgr;
            roleManager = roleMgr;
            passwordHasher = passwordHash;
            signInManager = signinMgr;
            _context = Commdiv;
            _contextUsers = iden;
            _configuration = configuration;
        }

        // ✅ Method لاستدعاء البروسيجر وجلب الأسواق
        private List<SelectListItem> GetMarketsFromProcedure()
        {
            var marketsList = new List<SelectListItem>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (var connection = new OracleConnection(connectionString))
            {
                connection.Open();
                using (var command = new OracleCommand("COMMDIV.GET_MARKETS_LIST", connection))
                {
                    command.CommandType = System.Data.CommandType.StoredProcedure;

                    var outputParam = new OracleParameter("P_RESULT", OracleDbType.RefCursor)
                    {
                        Direction = System.Data.ParameterDirection.Output
                    };
                    command.Parameters.Add(outputParam);

                    command.ExecuteNonQuery();

                    using (var reader = ((OracleRefCursor)outputParam.Value).GetDataReader())
                    {
                        while (reader.Read())
                        {
                            string storeCode = reader["STORE_CODE"].ToString();
                            string marketName = reader["MARKET_NAME"].ToString();

                            marketsList.Add(new SelectListItem
                            {
                                Value = storeCode,  // ✅ هذا هو ما سيتم تخزينه
                                Text = $"{marketName} ({storeCode})"  // ✅ هذا ما سيظهر للمستخدم
                            });
                        }
                    }
                }
            }

            return marketsList;
        }

        public IActionResult Index()
        {
            return View(userManager.Users);
        }


        public IActionResult Create()
        {
            // جلب الشركات
            var _Companies2 = _context.CommdivViews
                .Select(o => new { o.CompName, o.AgrmntCompCode })
                .OrderBy(v => v.CompName)
                .Distinct();
            //ViewBag.CompNo = new SelectList(_Companies2, "AgrmntCompCode", "CompName");

            // ✅ جلب الأسواق من البروسيجر
            ViewBag.CompName = GetMarketsFromProcedure();

            return View();
        }


        [HttpPost]
        public async Task<IActionResult> Create(User user)
        {
            // ✅ Helper method لإعادة تحميل القوائم
            void ReloadDropdowns()
            {
                var _Companies2 = _context.CommdivViews
                    .Select(o => new { o.CompName, o.AgrmntCompCode })
                    .OrderBy(v => v.CompName)
                    .Distinct();
                ViewBag.CompNo = new SelectList(_Companies2, "AgrmntCompCode", "CompName");

                ViewBag.CompName = GetMarketsFromProcedure();
            }

            if (ModelState.IsValid)
            {
                // ✅ التحقق من BRANCHID فقط إذا كان نوع المستخدم يحتاج إلى اختيار (سوق أو شركة)
                var UserBranchNo = user.BRANCHID;//.Trim();

                // ✅ التحقق فقط إذا كان المستخدم من نوع سوق (1) أو شركة (2)
                if (user.USERTYPE == 1 || user.USERTYPE == 2)
                {
                    //if (string.IsNullOrWhiteSpace(UserBranchNo) ||
                    //    UserBranchNo == "--أختر--" ||
                    //    UserBranchNo == "--اختر--" ||
                    //    UserBranchNo == "")
                    //{
                    //    ModelState.AddModelError("BRANCHID", "يجب اختيار السوق أو الشركة");
                    //    ReloadDropdowns();
                    //    return View(user);
                    //}

                    if (user.BRANCHID == null || user.BRANCHID == 0)
                    {
                        ModelState.AddModelError("BRANCHID", "يجب اختيار السوق أو الشركة");
                        ReloadDropdowns();
                        return View(user);
                    }
                }
                else
                {
                    // ✅ للأنواع الأخرى، نضع قيمة افتراضية
                    UserBranchNo = UserBranchNo ?? 0;
                }

                // ✅ إنشاء المستخدم
                AppUser appUser = new AppUser
                {
                    UserName = user.Name,
                    Email = user.Email,
                    BRANCHID = UserBranchNo.ToString(),  // ✅ سيحفظ STORE_CODE
                    PHONENUM = user.PHONENUM,
                    USERTYPE = user.USERTYPE,
                    //STORE_ID = 0//user.STORE_ID
                };

                IdentityResult result;
                var EmailExist = await userManager.FindByEmailAsync(appUser.Email);

                if (EmailExist != null)
                {
                    ModelState.AddModelError("Error", "هذا المستخدم موجود مسبقاً");
                    ReloadDropdowns();
                    return View(user);
                }

                result = await userManager.CreateAsync(appUser, user.Password);

                if (result.Succeeded)
                {
                    var userid1 = _contextUsers.Users
                        .Where(m => m.Email == user.Email)
                        .Select(o => new { o.Id, o.Email })
                        .SingleOrDefault();

                    AppUser user2 = await userManager.FindByIdAsync(userid1.Id);

                    if (user2 != null)
                    {
                        string roleName = user.USERTYPE switch
                        {
                            1 => "market",
                            2 => "comp",
                            3 => "admin",
                            4 => "trade",
                            5 => "fin",
                            6 => "supply_inv",
                            7 => "superviser_store",
                            8 => "examin_comm",
                            9 => "store",
                            10 => "div_head",
                            11 => "encoding",
                            _ => null
                        };

                        if (roleName != null)
                        {
                            if (!await roleManager.RoleExistsAsync(roleName))
                            {
                                await roleManager.CreateAsync(new IdentityRole(roleName));
                            }
                            result = await userManager.AddToRoleAsync(user2, roleName);
                            if (!result.Succeeded)
                                Errors(result);
                        }
                    }

                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    foreach (IdentityError error in result.Errors)
                        ModelState.AddModelError("", error.Description);

                    ReloadDropdowns();
                }

                return View(user);
            }
            else
            {
                ReloadDropdowns();
                return View(user);
            }
        }

        public async Task<IActionResult> Update(string id)
        {
            AppUser user = await userManager.FindByIdAsync(id);
            if (user != null)
            {
                // Load markets for dropdown
                ViewBag.Markets = GetMarketsFromProcedure();
                return View(user);
            }
            else
                return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Update(string id, string email, string password, string phoneNum, string userName, string branchId, int? userType)
        {
            AppUser user = await userManager.FindByIdAsync(id);
            if (user != null)
            {
                bool hasChanges = false;
                int? oldUserType = user.USERTYPE;

                // Update Email
                if (!string.IsNullOrEmpty(email) && email != user.Email)
                {
                    user.Email = email;
                    hasChanges = true;
                }

                // Update Password
                if (!string.IsNullOrEmpty(password))
                {
                    user.PasswordHash = passwordHasher.HashPassword(user, password);
                    hasChanges = true;
                }

                // Update Phone Number
                if (!string.IsNullOrEmpty(phoneNum) && phoneNum != user.PHONENUM)
                {
                    user.PHONENUM = phoneNum;
                    hasChanges = true;
                }

                // Update UserName
                if (!string.IsNullOrEmpty(userName) && userName != user.UserName)
                {
                    user.UserName = userName;
                    hasChanges = true;
                }

                // Update Branch ID
                if (!string.IsNullOrEmpty(branchId) && branchId != user.BRANCHID)
                {
                    user.BRANCHID = branchId;
                    hasChanges = true;
                }

                // Update User Type
                if (userType.HasValue && userType.Value != user.USERTYPE)
                {
                    user.USERTYPE = userType.Value;
                    hasChanges = true;
                }

                if (hasChanges)
                {
                    IdentityResult result = await userManager.UpdateAsync(user);
                    if (result.Succeeded)
                    {
                        // Handle role changes if user type changed
                        if (userType.HasValue && oldUserType != userType.Value)
                        {
                            // Remove old role
                            var oldRoleName = oldUserType switch
                            {
                                1 => "market",
                                2 => "comp",
                                3 => "admin",
                                4 => "trade",
                                5 => "fin",
                                6 => "supply_inv",
                                7 => "superviser_store",
                                8 => "examin_comm",
                                9 => "store",
                                10 => "div_head",
                                11 => "encoding",
                                _ => null
                            };

                            if (oldRoleName != null)
                            {
                                var userRoles = await userManager.GetRolesAsync(user);
                                if (userRoles.Contains(oldRoleName))
                                {
                                    await userManager.RemoveFromRoleAsync(user, oldRoleName);
                                }
                            }

                            // Add new role
                            var newRoleName = userType.Value switch
                            {
                                1 => "market",
                                2 => "comp",
                                3 => "admin",
                                4 => "trade",
                                5 => "fin",
                                6 => "supply_inv",
                                7 => "superviser_store",
                                8 => "examin_comm",
                                9 => "store",
                                10 => "div_head",
                                11 => "encoding",
                                _ => null
                            };

                            if (newRoleName != null)
                            {
                                if (!await roleManager.RoleExistsAsync(newRoleName))
                                {
                                    await roleManager.CreateAsync(new IdentityRole(newRoleName));
                                }
                                await userManager.AddToRoleAsync(user, newRoleName);
                            }

                            // ✅ إبطال الـ Cookie القديم للمستخدم فوراً
                            // بدون هذا السطر يظل المستخدم يعمل بالصلاحيات القديمة حتى 30 دقيقة
                            await userManager.UpdateSecurityStampAsync(user);
                        }

                        return RedirectToAction("Index");
                    }
                    else
                    {
                        Errors(result);
                    }
                }
                else
                {
                    ModelState.AddModelError("", "لم يتم إجراء أي تغييرات");
                }
            }
            else
            {
                ModelState.AddModelError("", "User Not Found");
            }

            // Reload markets for dropdown in case of error
            ViewBag.Markets = GetMarketsFromProcedure();
            return View(user);
        }


        [Authorize(Roles = "admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPasswords_ForType1_PwdZero()
        {
            string defaultPassword = "P@ssw0rd";
            int updatedCount = 0;

            var users = userManager.Users
                        .Where(u => u.USERTYPE == 1 && (u.PasswordHash == "0" || u.PasswordHash == null || u.PasswordHash == ""))
                        .ToList();

            foreach (var user in users)
            {
                user.PasswordHash = passwordHasher.HashPassword(user, defaultPassword);
                var result = await userManager.UpdateAsync(user);
                if (result.Succeeded)
                    updatedCount++;
            }

            TempData["SuccessMessage"] = $"✅ تم تحديث كلمة المرور لـ {updatedCount} مستخدمين (USERTYPE=1, PasswordHash=0)";

            // إعادة التوجيه للـ Index لعرض الرسالة
            return RedirectToAction("Index");
        }



        private void Errors(IdentityResult result)
        {
            foreach (IdentityError error in result.Errors)
                ModelState.AddModelError("", error.Description);
        }

        // عرض صلاحيات مستخدم معين
        public async Task<IActionResult> ManageUserRoles(string id)
        {
            var user = await userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var userRoles = await userManager.GetRolesAsync(user);
            var roleScreenMap = RoleScreenMapping.GetRoleScreenMap();
            
            var model = new UserRolesViewModel
            {
                UserId = user.Id,
                UserName = user.UserName,
                UserRoles = userRoles.Select(r => new UserRoleItem
                {
                    RoleName = r,
                    ScreenName = roleScreenMap.ContainsKey(r) ? roleScreenMap[r] : r
                }).ToList(),
                AvailableRoles = roleScreenMap
                    .Where(kvp => !userRoles.Contains(kvp.Key))
                    .Select(kvp => new UserRoleItem
                    {
                        RoleName = kvp.Key,
                        ScreenName = kvp.Value
                    })
                    .OrderBy(r => r.ScreenName)
                    .ToList()
            };

            return View(model);
        }

        // تحديث بصمة الأمان للمستخدم بعد تعديل أدواره.
        // إذا كان المستخدم المُعدَّل هو الأدمن الحالي نفسه، نُعيد بناء كوكيه بالبصمة الجديدة
        // (RefreshSignInAsync) بدل تركه يُبطَل فيُسجَّل خروجاً في منتصف العملية (ويسبب 405 عند إعادة الطلب).
        private async Task RefreshUserSecurityStamp(AppUser user)
        {
            try
            {
                await userManager.UpdateSecurityStampAsync(user);

                var currentUserId = userManager.GetUserId(User);
                if (!string.IsNullOrEmpty(currentUserId) && currentUserId == user.Id)
                {
                    await signInManager.RefreshSignInAsync(user);
                }
            }
            catch
            {
                // عدم كسر العملية الأساسية إذا فشل تحديث البصمة
            }
        }

        // إضافة صلاحية لمستخدم
        // نقبل GET أيضاً حتى لا تظهر شاشة 405 إذا أعاد المتصفح طلب الـ POST كـ GET بعد إعادة تسجيل الدخول
        [HttpPost]
        [HttpGet]
        public async Task<IActionResult> AddUserRole(string userId, string roleName)
        {
            var user = await userManager.FindByIdAsync(userId);
            if (user != null && !string.IsNullOrEmpty(roleName))
            {
                // التحقق من وجود الصلاحية في قاعدة البيانات، وإذا لم تكن موجودة يتم إنشاؤها
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }

                var result = await userManager.AddToRoleAsync(user, roleName);
                if (result.Succeeded)
                {
                    // تحديث بصمة الأمان حتى تنعكس إضافة الصلاحية على جلسة المستخدم خلال ثوانٍ
                    await RefreshUserSecurityStamp(user);
                    TempData["SuccessMessage"] = $"تم إضافة الصلاحية '{roleName}' للمستخدم '{user.UserName}' بنجاح";
                }
                else
                {
                    TempData["ErrorMessage"] = "فشل في إضافة الصلاحية: " + string.Join(", ", result.Errors.Select(e => e.Description));
                }
            }
            return RedirectToAction("ManageUserRoles", new { id = userId });
        }

        // إزالة صلاحية من مستخدم
        // نقبل GET أيضاً حتى لا تظهر شاشة 405 إذا أعاد المتصفح طلب الـ POST كـ GET بعد إعادة تسجيل الدخول
        [HttpPost]
        [HttpGet]
        public async Task<IActionResult> RemoveUserRole(string userId, string roleName)
        {
            var user = await userManager.FindByIdAsync(userId);
            if (user != null)
            {
                var result = await userManager.RemoveFromRoleAsync(user, roleName);
                if (result.Succeeded)
                {
                    // تحديث بصمة الأمان حتى تنعكس إزالة الصلاحية على جلسة المستخدم خلال ثوانٍ
                    await RefreshUserSecurityStamp(user);
                    TempData["SuccessMessage"] = $"تم إزالة الصلاحية '{roleName}' من المستخدم '{user.UserName}' بنجاح";
                }
                else
                {
                    TempData["ErrorMessage"] = "فشل في إزالة الصلاحية";
                }
            }
            return RedirectToAction("ManageUserRoles", new { id = userId });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            AppUser user = await userManager.FindByIdAsync(id);
            if (user != null)
            {
                IdentityResult result = await userManager.DeleteAsync(user);
                if (result.Succeeded)
                    return RedirectToAction("Index");
                else
                    Errors(result);
            }
            else
                ModelState.AddModelError("", "User Not Found");
            return View("Index", userManager.Users);
        }
    }
}