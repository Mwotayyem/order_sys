using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using MCE_Electronic_Orders.Models;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "material_entry,enter_materials,admin")]
    public class MaterialEntryController : Controller
    {
        private readonly ModelContext _context;
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;

        // وصف الخيار "غير معرف" في جداول المستويات — يُستبعد دائماً من قوائم المستوى 1/2/3
        private const string UndefinedGroupDesc = "غير معرف";

        public MaterialEntryController(ModelContext context, IConfiguration configuration, IWebHostEnvironment environment)
        {
            _context = context;
            _configuration = configuration;
            _environment = environment;
        }

        public IActionResult Index()
        {
            var vm = new MaterialEntryViewModel();
            LoadLookups(vm);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(MaterialEntryViewModel vm)
        {
            // الصورة مطلوبة فقط عند إضافة مادة جديدة. في وضع التعديل تبقى اختيارية
            // (إن لم يرفع المستخدم صورة جديدة تبقى الصورة القديمة كما هي).
            if (!vm.IsEditMode && (vm.ItemImage == null || vm.ItemImage.Length == 0))
            {
                ModelState.AddModelError(nameof(vm.ItemImage), "صورة المادة مطلوبة");
            }

            if (!IsAllowedImage(vm.ItemImage))
            {
                ModelState.AddModelError(nameof(vm.ItemImage), "يرجى اختيار ملف صورة صالح");
            }

            // المستويات 1/2/3 إجبارية ولا يُسمح بأن تكون "غير معرف"
            ValidateRequiredGroups(vm);

            // في وضع التعديل: رقم المادة لا يجوز تغييره عن الرقم الأصلي المجلوب،
            // حتى لا يُنشأ مادة جديدة بالخطأ بدل تعديل المادة القائمة.
            if (vm.IsEditMode)
            {
                var original = (vm.OriginalItemCode ?? "").Trim();
                var current = (vm.ItemCode ?? "").Trim();
                if (string.IsNullOrEmpty(original))
                {
                    ModelState.AddModelError(nameof(vm.ItemCode), "يجب جلب بيانات المادة أولاً قبل الحفظ في وضع التعديل");
                }
                else if (!string.Equals(original, current, StringComparison.Ordinal))
                {
                    ModelState.AddModelError(nameof(vm.ItemCode), "لا يمكن تغيير رقم المادة في وضع التعديل. استخدم «جلب مادة أخرى» لتعديل مادة مختلفة.");
                }
            }

            if (!ModelState.IsValid)
            {
                LoadLookups(vm);
                return View(vm);
            }

            try
            {
                await SaveByProcedureAsync(vm);
            }
            catch (Exception ex)
            {
                vm.Result = 0;
                vm.Message = ex.Message;
            }

            ModelState.Clear();
            LoadLookups(vm);
            return View(vm);
        }

        [HttpGet]
        public IActionResult Image(string itemCode)
        {
            if (string.IsNullOrWhiteSpace(itemCode))
            {
                return NotFound();
            }

            using var con = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
            using var cmd = con.CreateCommand();
            con.Open();
            cmd.BindByName = true;
            cmd.CommandText = "SELECT IMG FROM COMMDIV.ITEMS WHERE ITEM_CODE = :itemCode AND IMG IS NOT NULL";
            cmd.Parameters.Add("itemCode", OracleDbType.Varchar2).Value = itemCode.Trim();

            var value = cmd.ExecuteScalar();
            if (value == null || value == DBNull.Value)
            {
                return NotFound();
            }

            return File((byte[])value, "image/jpeg");
        }

        [HttpGet]
        public IActionResult GetItem(string itemCode)
        {
            if (string.IsNullOrWhiteSpace(itemCode))
            {
                return Json(new { found = false, message = "يرجى إدخال رقم المادة" });
            }

            itemCode = itemCode.Trim();

            using var con = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
            con.Open();

            object item = null;
            using (var cmd = con.CreateCommand())
            {
                cmd.BindByName = true;
                cmd.CommandText = @"
                    SELECT ITEM_CODE, MAIN_GROUP, SUB_GROUP,
                           GROUP_1, GROUP_2, GROUP_3,
                           BRAND_CODE, FALVOR_CODE, COUNTRY_CODE,
                           VOLUME_CODE, VOLUME_CAPICITY, PACK_CODE,
                           PURCHASE_UNIT, ISSUE_UNIT, ITEM_DESCE,
                           FULL_NAME, SHORT_NAME, STATUS,
                           OFFER_CHECK, CHECK_INVEST, APP_ITEM, ITEM_MAX_SALE,
                           CASE WHEN IMG IS NULL THEN 0 ELSE 1 END AS HAS_IMAGE
                      FROM COMMDIV.ITEMS
                     WHERE ITEM_CODE = :itemCode";
                cmd.Parameters.Add("itemCode", OracleDbType.Varchar2).Value = itemCode;

                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    return Json(new { found = false, message = "رقم المادة غير موجود" });
                }

                decimal? Num(string col) => reader[col] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(reader[col]);
                string Str(string col) => reader[col] == DBNull.Value ? null : reader[col].ToString();

                item = new
                {
                    found = true,
                    itemCode = Str("ITEM_CODE"),
                    mainGroup = Num("MAIN_GROUP"),
                    subGroup = Num("SUB_GROUP"),
                    group1 = Num("GROUP_1"),
                    group2 = Num("GROUP_2"),
                    group3 = Num("GROUP_3"),
                    brandCode = Num("BRAND_CODE"),
                    falvorCode = Num("FALVOR_CODE"),
                    countryCode = Num("COUNTRY_CODE"),
                    volumeCode = Num("VOLUME_CODE"),
                    volumeCapicity = Num("VOLUME_CAPICITY"),
                    packCode = Num("PACK_CODE"),
                    purchaseUnit = Num("PURCHASE_UNIT"),
                    issueUnit = Num("ISSUE_UNIT"),
                    itemDesce = Str("ITEM_DESCE"),
                    fullName = Str("FULL_NAME"),
                    shortName = Str("SHORT_NAME"),
                    status = Num("STATUS"),
                    offerCheck = Num("OFFER_CHECK"),
                    checkInvest = Num("CHECK_INVEST"),
                    appItem = Num("APP_ITEM"),
                    itemMaxSale = Num("ITEM_MAX_SALE"),
                    hasImage = Convert.ToInt32(reader["HAS_IMAGE"]) == 1
                };
            }

            string flavCode = null;
            string flavDesc = null;
            using (var cmd = con.CreateCommand())
            {
                cmd.BindByName = true;
                cmd.CommandText = @"
                    SELECT ITEM_MASTER_CODE, ITEM_DESC
                      FROM COMMDIV.ITEM_MASTER
                     WHERE ITEM_CODE = :itemCode
                       AND ROWNUM = 1";
                cmd.Parameters.Add("itemCode", OracleDbType.Varchar2).Value = itemCode;
                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    flavCode = reader["ITEM_MASTER_CODE"] == DBNull.Value ? null : reader["ITEM_MASTER_CODE"].ToString();
                    flavDesc = reader["ITEM_DESC"] == DBNull.Value ? null : reader["ITEM_DESC"].ToString();
                }
            }

            return Json(new
            {
                item,
                flavCode,
                flavDesc
            });
        }

        [HttpGet]
        public IActionResult GetSubGroups(decimal mainGroup)
        {
            var data = _context.ItemSubGroupCodes
                .Where(x => x.Status == 1 && x.CMainGroup == mainGroup && x.CCode != 0)
                .OrderBy(x => x.CDesc)
                .Select(x => new { value = x.CCode, text = x.CDesc, cValue = x.CValue })
                .ToList();

            return Json(data);
        }

        [HttpGet]
        public IActionResult GetGroup2(decimal group1)
        {
            var data = _context.ItemGroup2s
                .Where(x => x.Group1 == group1 && x.GroupDesc != UndefinedGroupDesc)
                .OrderBy(x => x.GroupDesc)
                .Select(x => new { value = x.Group2, text = x.GroupDesc })
                .ToList();

            return Json(data);
        }

        [HttpGet]
        public IActionResult GetGroup3(decimal group2)
        {
            var data = _context.ItemGroup3s
                .Where(x => x.Group2 == group2 && x.GroupDesc != UndefinedGroupDesc)
                .OrderBy(x => x.GroupDesc)
                .Select(x => new { value = x.Group3, text = x.GroupDesc })
                .ToList();

            return Json(data);
        }

        [HttpGet]
        public IActionResult GetFlavorMasterDesc(string flavCode)
        {
            if (string.IsNullOrWhiteSpace(flavCode))
            {
                return Json(new { text = "" });
            }

            string desc = null;
            using (var con = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
            using (var cmd = con.CreateCommand())
            {
                con.Open();
                cmd.BindByName = true;
                cmd.CommandText = @"
                    SELECT MIN(TRIM(ITEM_DESC))
                    FROM COMMDIV.ITEM_MASTER
                    WHERE ITEM_MASTER_CODE = :flavCode";
                cmd.Parameters.Add("flavCode", OracleDbType.Varchar2).Value = flavCode.Trim();
                desc = cmd.ExecuteScalar()?.ToString();
            }

            return Json(new { text = desc ?? "" });
        }

        private async Task SaveByProcedureAsync(MaterialEntryViewModel vm)
        {
            // في وضع التعديل قد لا يرفع المستخدم صورة جديدة، فنبقي الصورة القديمة.
            var imageBytes = (vm.ItemImage != null && vm.ItemImage.Length > 0)
                ? await ReadImageAsync(vm.ItemImage)
                : null;
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            using var con = new OracleConnection(connectionString);
            await con.OpenAsync();

            using var cmd = new OracleCommand("COMMDIV.SP_SAVE_ITEM_FROM_FORM_DEV", con)
            {
                BindByName = true,
                CommandType = CommandType.StoredProcedure
            };

            var itemCode = new OracleParameter("p_item_code", OracleDbType.Varchar2, 40)
            {
                Direction = ParameterDirection.InputOutput,
                Value = DbValue(vm.ItemCode)
            };

            cmd.Parameters.Add(itemCode);
            cmd.Parameters.Add("p_user_name", OracleDbType.Varchar2, 500).Value = DbValue(GetOracleUserName());
            cmd.Parameters.Add("p_tran_user", OracleDbType.Int32).Value = GetUserId();
            cmd.Parameters.Add("p_barcodes", OracleDbType.Varchar2, 1500).Value = DBNull.Value;
            cmd.Parameters.Add("p_main_group", OracleDbType.Decimal).Value = DbValue(vm.MainGroup);
            cmd.Parameters.Add("p_sub_group", OracleDbType.Decimal).Value = DbValue(vm.SubGroup);
            cmd.Parameters.Add("p_group_1", OracleDbType.Decimal).Value = DbValue(vm.Group1);
            cmd.Parameters.Add("p_group_2", OracleDbType.Decimal).Value = DbValue(vm.Group2);
            cmd.Parameters.Add("p_group_3", OracleDbType.Decimal).Value = DbValue(vm.Group3);
            cmd.Parameters.Add("p_brand_code", OracleDbType.Decimal).Value = DbValue(vm.BrandCode);
            cmd.Parameters.Add("p_falvor_code", OracleDbType.Decimal).Value = DbValue(vm.FalvorCode);
            cmd.Parameters.Add("p_country_code", OracleDbType.Decimal).Value = DbValue(vm.CountryCode);
            cmd.Parameters.Add("p_volume_code", OracleDbType.Decimal).Value = DbValue(vm.VolumeCode);
            cmd.Parameters.Add("p_volume_capicity", OracleDbType.Decimal).Value = DbValue(vm.VolumeCapicity);
            cmd.Parameters.Add("p_pack_code", OracleDbType.Decimal).Value = DbValue(vm.PackCode);
            cmd.Parameters.Add("p_purchase_unit", OracleDbType.Decimal).Value = DbValue(vm.PurchaseUnit);
            cmd.Parameters.Add("p_issue_unit", OracleDbType.Decimal).Value = DbValue(vm.IssueUnit);
            cmd.Parameters.Add("p_item_desce", OracleDbType.Varchar2, 500).Value = DbValue(vm.ItemDesce);
            cmd.Parameters.Add("p_full_name", OracleDbType.Varchar2, 500).Value = DbValue(vm.FullName);
            cmd.Parameters.Add("p_short_name", OracleDbType.Varchar2, 500).Value = DbValue(vm.ShortName);
            cmd.Parameters.Add("p_status", OracleDbType.Int32).Value = vm.Status;
            cmd.Parameters.Add("p_offer_check", OracleDbType.Int32).Value = vm.OfferCheck;
            cmd.Parameters.Add("p_check_invest", OracleDbType.Int32).Value = vm.CheckInvest;
            cmd.Parameters.Add("p_app_item", OracleDbType.Int32).Value = vm.AppItem;
            cmd.Parameters.Add("p_item_max_sale", OracleDbType.Decimal).Value = DbValue(vm.ItemMaxSale);
            cmd.Parameters.Add("p_group_4", OracleDbType.Int32).Value = vm.Group4;
            cmd.Parameters.Add("p_flav_code", OracleDbType.Varchar2, 100).Value = DbValue(vm.FlavCode);
            cmd.Parameters.Add("p_flav_desc", OracleDbType.Varchar2, 500).Value = DbValue(vm.FlavDesc);

            var result = new OracleParameter("p_result", OracleDbType.Int32) { Direction = ParameterDirection.Output };
            var message = new OracleParameter("p_msg", OracleDbType.Varchar2, 4000) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(result);
            cmd.Parameters.Add(message);

            await cmd.ExecuteNonQueryAsync();

            vm.ItemCode = itemCode.Value?.ToString();
            vm.Result = ToNullableInt(result.Value);

            if (vm.Result == 1)
            {
                if (imageBytes != null && imageBytes.Length > 0 && !string.IsNullOrEmpty(vm.ItemCode))
                {
                    using var updateCmd = new OracleCommand("UPDATE COMMDIV.ITEMS SET IMG = :img WHERE ITEM_CODE = :itemCode", con);
                    updateCmd.Parameters.Add("img", OracleDbType.Blob).Value = imageBytes;
                    updateCmd.Parameters.Add("itemCode", OracleDbType.Varchar2).Value = vm.ItemCode;
                    var updatedImages = await updateCmd.ExecuteNonQueryAsync();
                    if (updatedImages == 0)
                    {
                        throw new InvalidOperationException($"تم حفظ بيانات المادة رقم {vm.ItemCode}، لكن لم يتم تحديث الصورة. لم يتم العثور على صف مطابق في COMMDIV.ITEMS.");
                    }

                    using var commitCmd = new OracleCommand("COMMIT", con);
                    await commitCmd.ExecuteNonQueryAsync();
                }

                vm.Message = vm.IsEditMode
                    ? $"تم تعديل المادة بنجاح  رقم المادة: {vm.ItemCode} اسم المادة: {vm.FullName}"
                    : $"تم حفظ المادة الجديدة بنجاح  رقم المادة: {vm.ItemCode} اسم المادة: {vm.FullName}";
            }
            else
            {
                vm.Message = message.Value?.ToString();
            }
        }

        private void LoadLookups(MaterialEntryViewModel vm)
        {
            vm.MainGroups = ToSelectList(_context.ItemMainGroupCodes
                .Where(x => x.Status == 1 && x.CCode != 0)
                .OrderBy(x => x.CDesc)
                .Select(x => new LookupItem(x.CCode, x.CDesc)).ToList(), vm.MainGroup);

            vm.SubGroups = ToSelectList(_context.ItemSubGroupCodes
                .Where(x => x.Status == 1 && x.CCode != 0 && (!vm.MainGroup.HasValue || x.CMainGroup == vm.MainGroup))
                .OrderBy(x => x.CDesc)
                .Select(x => new LookupItem(x.CCode, x.CDesc)).ToList(), vm.SubGroup);

            vm.Group1List = ToSelectList(_context.ItemGroup1s
                .Where(x => x.GroupDesc != UndefinedGroupDesc)
                .OrderBy(x => x.GroupDesc)
                .Select(x => new LookupItem(x.Group1, x.GroupDesc)).ToList(), vm.Group1);

            vm.Group2List = ToSelectList(_context.ItemGroup2s
                .Where(x => (!vm.Group1.HasValue || x.Group1 == vm.Group1) && x.GroupDesc != UndefinedGroupDesc)
                .OrderBy(x => x.GroupDesc)
                .Select(x => new LookupItem(x.Group2, x.GroupDesc)).ToList(), vm.Group2);

            vm.Group3List = ToSelectList(_context.ItemGroup3s
                .Where(x => (!vm.Group2.HasValue || x.Group2 == vm.Group2) && x.GroupDesc != UndefinedGroupDesc)
                .OrderBy(x => x.GroupDesc)
                .Select(x => new LookupItem(x.Group3, x.GroupDesc)).ToList(), vm.Group3);

            vm.BrandCodes = ToSelectList(_context.ItemBrandCodes
                .Where(x => x.Status == 1 && x.CCode != 0)
                .OrderBy(x => x.CDesc)
                .Select(x => new LookupItem(x.CCode, x.CDesc)).ToList(), vm.BrandCode);

            vm.FlavorCodes = ToSelectList(_context.ItemFlavorCodes
                .Where(x => x.Status == 1 && x.CCode != 0)
                .OrderBy(x => x.CDesc)
                .Select(x => new LookupItem(x.CCode, x.CDesc)).ToList(), vm.FalvorCode);

            vm.CountryCodes = ToSelectList(_context.ItemCountryCodes
                .Where(x => x.Status == 1 && x.CCode != 0)
                .OrderBy(x => x.CDesc)
                .Select(x => new LookupItem(x.CCode, x.CDesc)).ToList(), vm.CountryCode);

            vm.VolumeCodes = ToSelectList(_context.ItemVolumeCodes
                .Where(x => x.Status == 1 && x.CCode != 0)
                .OrderBy(x => x.CDesc)
                .Select(x => new LookupItem(x.CCode, x.CDesc)).ToList(), vm.VolumeCode);

            vm.PackCodes = ToSelectList(_context.ItemPackCodes
                .Where(x => x.Status == 1 && x.CCode != 0)
                .OrderBy(x => x.CDesc)
                .Select(x => new LookupItem(x.CCode, x.CDesc)).ToList(), vm.PackCode);

            vm.MeasurementCodes = ToSelectList(_context.ItemMeasurementCodes
                .Where(x => x.Status == 1)
                .OrderBy(x => x.CDesc)
                .Select(x => new LookupItem(x.CCode, x.CDesc)).ToList(), null);

            LoadRecentItems(vm);
        }

        // المستوى الأول/الثاني/الثالث إجبارية، ولا يُسمح بقيمة "غير معرف"
        private void ValidateRequiredGroups(MaterialEntryViewModel vm)
        {
            if (!vm.Group1.HasValue
                || _context.ItemGroup1s.Any(x => x.Group1 == vm.Group1 && x.GroupDesc == UndefinedGroupDesc))
            {
                ModelState.AddModelError(nameof(vm.Group1), "يجب اختيار المستوى الأول (لا يُسمح بـ «غير معرف»)");
            }

            if (!vm.Group2.HasValue
                || _context.ItemGroup2s.Any(x => x.Group2 == vm.Group2 && x.GroupDesc == UndefinedGroupDesc))
            {
                ModelState.AddModelError(nameof(vm.Group2), "يجب اختيار المستوى الثاني (لا يُسمح بـ «غير معرف»)");
            }

            if (!vm.Group3.HasValue
                || _context.ItemGroup3s.Any(x => x.Group3 == vm.Group3 && x.GroupDesc == UndefinedGroupDesc))
            {
                ModelState.AddModelError(nameof(vm.Group3), "يجب اختيار المستوى الثالث (لا يُسمح بـ «غير معرف»)");
            }
        }

        private void LoadRecentItems(MaterialEntryViewModel vm)
        {
            vm.RecentItems = new List<MaterialEntryRecentItem>();
            using var con = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
            using var cmd = con.CreateCommand();
            con.Open();
            cmd.CommandText = @"
                SELECT ITEM_CODE,
                       FULL_NAME,
                       SHORT_NAME,
                       STATUS,
                       CASE WHEN IMG IS NULL THEN 0 ELSE 1 END AS HAS_IMAGE
                  FROM (
                        SELECT ITEM_CODE, FULL_NAME, SHORT_NAME, STATUS, IMG
                          FROM COMMDIV.ITEMS
                         ORDER BY ITEM_CODE DESC
                       )
                 WHERE ROWNUM <= 20";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                vm.RecentItems.Add(new MaterialEntryRecentItem
                {
                    ItemCode = reader["ITEM_CODE"]?.ToString(),
                    FullName = reader["FULL_NAME"]?.ToString(),
                    ShortName = reader["SHORT_NAME"]?.ToString(),
                    Status = reader["STATUS"] == DBNull.Value ? null : (decimal?)Convert.ToDecimal(reader["STATUS"]),
                    HasImage = reader["HAS_IMAGE"] != DBNull.Value && Convert.ToInt32(reader["HAS_IMAGE"]) == 1
                });
            }
        }

        private int GetUserId()
        {
            if (HttpContext.Session.GetInt32("UserId").HasValue)
                return HttpContext.Session.GetInt32("UserId").Value;

            var userId = User.FindFirst("UserId")?.Value;
            return int.TryParse(userId, out var parsed) ? parsed : 1;
        }

        private string GetOracleUserName()
        {
            var name = User.Identity?.Name;
            if (string.IsNullOrWhiteSpace(name))
                return null;

            var slashIndex = name.LastIndexOf('\\');
            if (slashIndex >= 0 && slashIndex < name.Length - 1)
                name = name.Substring(slashIndex + 1);

            var atIndex = name.IndexOf('@');
            if (atIndex > 0)
                name = name.Substring(0, atIndex);

            return name.ToUpperInvariant();
        }

        private static async Task<byte[]> ReadImageAsync(IFormFile file)
        {
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            return stream.ToArray();
        }

        private static bool IsAllowedImage(IFormFile file)
        {
            if (file == null)
            {
                return true;
            }

            return !string.IsNullOrWhiteSpace(file.ContentType)
                && file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);
        }

        private static object DbValue(object value)
        {
            if (value == null)
                return DBNull.Value;

            if (value is string text && string.IsNullOrWhiteSpace(text))
                return DBNull.Value;

            return value;
        }

        private static int? ToNullableInt(object value)
        {
            if (value == null || value == DBNull.Value)
                return null;

            return int.TryParse(value.ToString(), out var parsed) ? parsed : (int?)null;
        }

        private static List<SelectListItem> ToSelectList(IEnumerable<LookupItem> rows, decimal? selected)
        {
            var selectedValue = selected?.ToString(CultureInfo.InvariantCulture);
            return rows.Select(x => new SelectListItem
            {
                Value = x.Value.ToString(CultureInfo.InvariantCulture),
                Text = x.Text,
                Selected = selectedValue == x.Value.ToString(CultureInfo.InvariantCulture)
            }).ToList();
        }

        private class LookupItem
        {
            public LookupItem(decimal value, string text)
            {
                Value = value;
                Text = text;
            }

            public decimal Value { get; }
            public string Text { get; }
        }
    }
}
