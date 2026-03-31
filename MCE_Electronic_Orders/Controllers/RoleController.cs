using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using MCE_Electronic_Orders.Auth;
using MCE_Electronic_Orders.Helpers;
using System.Linq;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]
    public class RoleController : Controller
    {
        private RoleManager<IdentityRole> roleManager;
        private UserManager<AppUser> userManager;
        private readonly IConfiguration _configuration;

        public RoleController(RoleManager<IdentityRole> roleMgr, UserManager<AppUser> userMrg, IConfiguration configuration)
        {
            roleManager = roleMgr;
            userManager = userMrg;
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            ViewBag.RoleScreenMap = RoleScreenMapping.GetRoleScreenMap();
            return View(roleManager.Roles);
        }

        private void Errors(IdentityResult result)
        {
            foreach (IdentityError error in result.Errors)
                ModelState.AddModelError("", error.Description);
        }

        public IActionResult Create() => View();

        [HttpPost]
        public async Task<IActionResult> Create([Required] string name)
        {
            if (ModelState.IsValid)
            {
                IdentityResult result = await roleManager.CreateAsync(new IdentityRole(name));
                if (result.Succeeded)
                    return RedirectToAction("Index");
                else
                    Errors(result);
            }
            return View(name);
        }

        public async Task<IActionResult> Update(string id)
        {
            IdentityRole role = await roleManager.FindByIdAsync(id);
            List<AppUser> members = new List<AppUser>();
            List<AppUser> nonMembers = new List<AppUser>();
            foreach (AppUser user in userManager.Users)
            {
                var list = await userManager.IsInRoleAsync(user, role.Name) ? members : nonMembers;
                list.Add(user);
            }
            return View(new RoleEdit
            {
                Role = role,
                Members = members,
                NonMembers = nonMembers
            });
        }

        [HttpPost]
        public async Task<IActionResult> Update(RoleModification model)
        {
            IdentityResult result;
            if (ModelState.IsValid)
            {
                foreach (string userId in model.AddIds ?? new string[] { })
                {
                    AppUser user = await userManager.FindByIdAsync(userId);
                    if (user != null)
                    {
                        result = await userManager.AddToRoleAsync(user, model.RoleName);
                        if (!result.Succeeded)
                            Errors(result);
                    }
                }
                foreach (string userId in model.DeleteIds ?? new string[] { })
                {
                    AppUser user = await userManager.FindByIdAsync(userId);
                    if (user != null)
                    {
                        result = await userManager.RemoveFromRoleAsync(user, model.RoleName);
                        if (!result.Succeeded)
                            Errors(result);
                    }
                }
            }

            if (ModelState.IsValid)
                return RedirectToAction(nameof(Index));
            else
                return await Update(model.RoleId);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            IdentityRole role = await roleManager.FindByIdAsync(id);
            if (role != null)
            {
                IdentityResult result = await roleManager.DeleteAsync(role);
                if (result.Succeeded)
                    return RedirectToAction("Index");
                else
                    Errors(result);
            }
            else
                ModelState.AddModelError("", "No role found");
            return View("Index", roleManager.Roles);
        }

        [HttpGet]
        public async Task<IActionResult> BulkAssign(int userType = 1)
        {
            var users = new List<UserViewModel>();
            string connString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (var conn = new OracleConnection(connString))
                {
                    await conn.OpenAsync();

                    string query = @"
                        SELECT 
                            U.""Id"",
                            U.PHONENUM,
                            U.BRANCHID,
                            M.MARKET_NAME,
                            U.USERTYPE,
                            U.""UserName"",
                            U.""Email"",
                            P.PPI_ANAME
                        FROM COMMDIV.""AspNetUsers"" U
                        LEFT JOIN COMMDIV.MARKETS M 
                            ON U.BRANCHID = TO_CHAR(M.STORE_CODE)
                        LEFT JOIN EISPAY.PAY_PERSONNEL_INFO P
                            ON P.PPI_SCC_NO =
                               CASE
                                   WHEN REGEXP_LIKE(U.""UserName"", '^[0-9]+$')
                                   THEN TO_NUMBER(U.""UserName"")
                               END
                        WHERE U.USERTYPE = :userType
                        ORDER BY U.""UserName""";

                    using (var cmd = new OracleCommand(query, conn))
                    {
                        cmd.Parameters.Add(new OracleParameter("userType", userType));
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                users.Add(new UserViewModel
                                {
                                    Id = reader["Id"]?.ToString(),
                                    PhoneNum = reader["PHONENUM"]?.ToString(),
                                    BranchId = reader["BRANCHID"]?.ToString(),
                                    MarketName = reader["MARKET_NAME"]?.ToString() ?? "غير محدد",
                                    UserType = reader["USERTYPE"] == DBNull.Value ? 0 : Convert.ToInt32(reader["USERTYPE"]),
                                    UserName = reader["UserName"]?.ToString(),
                                    Email = reader["Email"]?.ToString(),
                                    ArabicName = reader["PPI_ANAME"]?.ToString() ?? "-"
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "حدث خطأ أثناء جلب بيانات المستخدمين: " + ex.Message;
            }

            ViewBag.RoleScreenMap = RoleScreenMapping.GetRoleScreenMap();

            var viewModel = new BulkRoleAssignViewModel
            {
                SelectedUserType = userType,
                Roles = roleManager.Roles.ToList(),
                Users = users
            };
            return View(viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> BulkAssign(BulkRoleAssignViewModel model)
        {
            int successCount = 0;
            if (model.SelectedUserIds != null && model.SelectedUserIds.Count > 0 && !string.IsNullOrEmpty(model.SelectedRole))
            {
                foreach (var userId in model.SelectedUserIds)
                {
                    var user = await userManager.FindByIdAsync(userId);
                    if (user != null)
                    {
                        if (!await userManager.IsInRoleAsync(user, model.SelectedRole))
                        {
                            var result = await userManager.AddToRoleAsync(user, model.SelectedRole);
                            if (result.Succeeded) successCount++;
                        }
                    }
                }
                TempData["Message"] = $"تم بنجاح إضافة الصلاحية '{model.SelectedRole}' لعدد {successCount} مستخدم(ين).";
            }
            else
            {
                TempData["Error"] = "الرجاء اختيار مستخدم واحد على الأقل وتحديد الصلاحية.";
            }

            return RedirectToAction("BulkAssign", new { userType = model.SelectedUserType });
        }
    }
}
