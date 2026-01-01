using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.AspNetCore.Identity;
using MCE_Electronic_Orders.Models;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class PosController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly UserManager<AppUser> _userManager;

        public PosController(IConfiguration configuration, UserManager<AppUser> userManager)
        {
            _configuration = configuration;
            _userManager = userManager;
        }

        private static readonly Dictionary<int, string> _markets = new Dictionary<int, string>
        {
            { 437, "سوق العدنانية التجاري" },
            { 234, "مجمع شفابدران التجاري" },
            { 888, "سوق الاقساط" },
            { 237, "مجمع مرج الحمام الجديد" },
            { 990, "مستودعات المؤسسة الاستهلاكية" },
            { 233, "مجمع طارق التجاري جديد" },
            { 361, "سوق الروابي التجاري" },
            { 211, "سوق ماركا التجاري" },
            { 998, "سوق المعارض" },
            { 600, "سوق الكريمة التجاري" },
            { 213, "سوق السلام التجاري" },
            { 3, "سوق طارق التجاري" },
            { 2, "سوق الكرامة التجاري" },
            { 204, "سوق صويلح التجاري" },
            { 205, "سوق مرج الحمام التجاري" },
            { 228, "سوق ام البساتين التجاري" },
            { 206, "سوق المدينة الطبية التجاري" },
            { 7, "سوق راس العين التجاري" },
            { 221, "سوق الحزام التجاري" },
            { 210, "سوق سحاب التجاري" },
            { 229, "سوق الشهيد سحاب التجاري" },
            { 212, "سوق الموقر التجاري" },
            { 223, "سوق الفيصلية التجاري" },
            { 231, "سوق بدر التجاري" },
            { 203, "سوق سلاح الجو التجاري" },
            { 220, "سوق الجيزة التجاري" },
            { 200, "سوق السلط التجاري" },
            { 602, "سوق الشونة الجنوبية التجاري" },
            { 603, "سوق ديرعلا التجاري" },
            { 230, "سوق السرو التجاري" },
            { 224, "سوق الصبيحي التجاري" },
            { 227, "سوق علان التجاري" },
            { 208, "سوق مادبا التجاري" },
            { 215, "سوق عبدالله الرواحنة التجاري" },
            { 417, "سوق مليح التجاري" },
            { 207, "سوق ام العمد التجاري" },
            { 4, "سوق خالد التجاري" },
            { 130, "سوق راشد الزيود التجاري" },
            { 126, "سوق الهاشمية التجاري" },
            { 102, "سوق عوجان التجاري" },
            { 8, "سوق ياجوز التجاري" },
            { 107, "سوق الازرق التجاري" },
            { 305, "سوق الخالدية التجاري" },
            { 301, "سوق اربد الشمالي التجاري" },
            { 314, "سوق الاشرفية التجاري" },
            { 351, "سوق الباعج التجاري" },
            { 311, "سوق الحصن التجاري" },
            { 299, "سوق الرابية التجاري" },
            { 310, "سوق الرمثا التجاري" },
            { 113, "سوق السعيديه التجاري" },
            { 601, "سوق الشونة الشمالية التجاري" },
            { 324, "سوق جديتا التجاري" },
            { 317, "سوق الصديق التجاري" },
            { 139, "سوق المدينة التدريبية التجاري" },
            { 319, "سوق الطره التجاري" },
            { 315, "سوق الطيبة التجاري" },
            { 318, "سوق الفاروق التجاري" },
            { 320, "سوق المزار الشمالي التجاري" },
            { 112, "سوق المنارة التجاري" },
            { 352, "سوق المنصورة التجاري" },
            { 335, "سوق الوسطية التجاري" },
            { 321, "سوق برما التجاري" },
            { 125, "سوق بلعما التجاري" },
            { 302, "سوق بني كنانة التجاري" },
            { 304, "سوق دير ابي سعيد التجاري" },
            { 115, "سوق رحاب المفرق التجاري" },
            { 326, "سوق ساكب التجاري" },
            { 360, "سوق سما السرحان التجاري" },
            { 309, "سوق سوف التجاري" },
            { 350, "سوق صبحا التجاري" },
            { 307, "سوق عجلون التجاري" },
            { 323, "سوق عنجره التجاري" },
            { 308, "سوق كفرنجة التجاري" },
            { 303, "سوق كفريوبا التجاري" },
            { 312, "سوق مثلث رحابا التجاري" },
            { 103, "سوق قاعدة الصفاوي التجاري" },
            { 313, "سوق مرصع التجاري" },
            { 300, "سوق الشهيد وصفي التل التجاري" },
            { 110, "سوق المفرق التجاري" },
            { 325, "سوق عروس الشمال التجاري" },
            { 403, "سوق أيل التجاري" },
            { 416, "سوق الحارث بن عمير الأزدي التجاري" },
            { 405, "سوق الحسا التجاري" },
            { 434, "سوق الريشه التجاري" },
            { 425, "سوق الشهيد النقيب الطيار معاذ الكساسبة التجاري" },
            { 404, "سوق الشوبك التجاري" },
            { 401, "سوق الطفيله التجاري" },
            { 507, "سوق العقبه التجاري" },
            { 432, "سوق العيص التجاري" },
            { 418, "سوق القادسية التجاري" },
            { 435, "سوق القريقرة التجاري" },
            { 406, "سوق القصر التجاري" },
            { 415, "سوق القويره التجاري" },
            { 433, "سوق المزار الجنوبي التجاري" },
            { 409, "سوق النشامى التجاري" },
            { 412, "سوق اهل العزم التجاري" },
            { 411, "سوق اهل الهمه التجاري" },
            { 413, "سوق زيد بن حارثه التجاري" },
            { 419, "سوق طيبة البتراء التجاري" },
            { 431, "سوق عبد الله بن رواحة التجاري" },
            { 604, "سوق غور الصافي التجاري" },
            { 420, "سوق فقوع التجاري" },
            { 410, "سوق مؤته التجاري" },
            { 422, "سوق محي التجاري" },
            { 436, "سوق الوفاء معان التجاري" },
            { 430, "سوق مغير الكرك التجاري" },
            { 407, "سوق وادي موسى التجاري" },
            { 423, "سوق الشهيد هزاع المجالي التجاري" },
            { 424, "سوق اذرح  التجاري" },
            { 414, "سوق جعفر الطيار التجاري" },
            { 421, "سوق القطرانة التجاري" },
            { 232, "مجمع المقابلين التجاري" },
            { 140, "سوق منشية بني حسن التجاري" },
            { 999, "سوق الطوارئ" },
            { 605, "LOCAL" }
        };

        private string GetConnectionString()
        {
            return _configuration.GetConnectionString("DefaultConnection1");
        }

        public async Task<IActionResult> Index(string searchTerm)
        {
            var posList = await GetPosData(searchTerm);
            ViewBag.SearchTerm = searchTerm;
            return View(posList);
        }

        [HttpGet]
        public async Task<IActionResult> SearchPos(string searchTerm)
        {
            var posList = await GetPosData(searchTerm);
            return PartialView("_PosListPartial", posList);
        }

        private async Task<List<PosViewModel>> GetPosData(string searchTerm)
        {
            var posList = new List<PosViewModel>();
            
            // Get Current User
            AppUser currentUser = await _userManager.GetUserAsync(HttpContext.User);
            bool isMarketUser = currentUser.USERTYPE == 1;

            using (var conn = new OracleConnection(GetConnectionString()))
            {
                await conn.OpenAsync();

                // Base query on ORION.IN_POS only
                string query = @"
                    SELECT 
                        POS_NO,
                        BRANCHNO,
                        POS_VERSION
                    FROM ORION.IN_POS 
                    WHERE 1=1";

                var parameters = new List<OracleParameter>();

                // 1. Filter by User Type
                if (isMarketUser)
                {
                    query += " AND BRANCHNO = :userBranch";
                    parameters.Add(new OracleParameter("userBranch", currentUser.BRANCHID));
                }

                // 2. Filter by Search Term
                if (!string.IsNullOrEmpty(searchTerm))
                {
                    // Find all Market IDs where the name matches the search term
                    var matchingMarketIds = _markets.Where(m => m.Value.Contains(searchTerm))
                                                    .Select(m => m.Key)
                                                    .ToList();

                    string searchCondition = " AND (";

                    // Search by POS_NO (cast to string)
                    searchCondition += " CAST(POS_NO AS VARCHAR2(20)) LIKE :searchTerm";

                    // Search by BRANCHNO (cast to string)
                    searchCondition += " OR CAST(BRANCHNO AS VARCHAR2(20)) LIKE :searchTerm";

                    // Search by POS_VERSION (if column available)
                    searchCondition += " OR POS_VERSION LIKE :searchTerm";

                    // Search by Market Name matches (ID list)
                    if (matchingMarketIds.Any())
                    {
                        string idList = string.Join(",", matchingMarketIds);
                        searchCondition += $" OR BRANCHNO IN ({idList})";
                    }

                    searchCondition += " )";

                    query += searchCondition;
                    parameters.Add(new OracleParameter("searchTerm", OracleDbType.Varchar2) { Value = $"%{searchTerm}%" });
                }

                query += " ORDER BY BRANCHNO, POS_NO";

                using (var cmd = new OracleCommand(query, conn))
                {
                    foreach (var param in parameters)
                    {
                        cmd.Parameters.Add(param);
                    }

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var bNo = reader["BRANCHNO"] != DBNull.Value ? Convert.ToInt32(reader["BRANCHNO"]) : 0;
                            
                            // Resolve Name from Dictionary
                            string bName = _markets.ContainsKey(bNo) ? _markets[bNo] : "غير معروف";

                            posList.Add(new PosViewModel
                            {
                                PosNo = reader["POS_NO"] != DBNull.Value ? Convert.ToInt32(reader["POS_NO"]) : 0,
                                BranchNo = bNo,
                                BranchName = bName,
                                PosVersion = reader["POS_VERSION"]?.ToString()
                            });
                        }
                    }
                }
            }
            return posList;
        }
    }
}
