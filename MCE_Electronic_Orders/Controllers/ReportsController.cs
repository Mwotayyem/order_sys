using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Auth;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNet.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Oracle.ManagedDataAccess.Client;

using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin,follow_supply_materials")]
    public class ReportsController : Controller
    {
        private readonly ModelContext _context;
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();
        private readonly IConfiguration _configuration;
        public ReportsController(ModelContext context, AppIdentityDbContext iden, IConfiguration configuration)
        {
            _context = context;
            _contextUsers = iden;
            _configuration = configuration;
        }
        // GET: ReportsController
        //public ActionResult Index()
        //{
        //    return View();
        //}

        // GET: ReportsController/Details/5
        private string connectionString = "DefaultConnection"; // ضع هنا سلسلة الاتصال الخاصة بك

        public ActionResult GetHijriYear()
        {
            string hijriYear = "";

            // استخدم ADO.NET للاتصال بقاعدة البيانات
            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                connection.Open();

                string query = "SELECT TO_CHAR(SYSDATE, 'YYYY', 'NLS_CALENDAR=''ARABIC hijrah''') AS hijri_year FROM dual";

                using (OracleCommand command = new OracleCommand(query, connection))
                {
                    // تنفيذ الاستعلام وجلب النتيجة
                    OracleDataReader reader = command.ExecuteReader();
                    if (reader.Read())
                    {
                        hijriYear = reader["hijri_year"].ToString();
                    }
                }
            }

            // تمرير السنة الهجرية إلى العرض (View)
            ViewBag.HijriYear = hijriYear;

            return View();
        }

        public IActionResult Spend_Income_MixedStoreOrders_RPT(string no, StoresMixedViews sm)
        {
            //ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");

            var header = _context.OrdersStorsHds.Where(d => d.OrdersReqNo == int.Parse(no)).ToList();
            var details = _context.OrdersStoreDtls.Where(d => d.OrderDtlNo == int.Parse(no)).ToList();
            var Price = _context.CommdivViews.ToList();
            var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 1 && a.Code == details[0].DtlItemstatus).ToList();
            var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).Where(v => v.StoreCode == header[0].OrdersMarketid).Distinct().SingleOrDefault();
            details[0].DtlItItemStatus2 = itm_status[0].Descertion;
            header[0].OrderMarketName = _market1.MarketName;
            var tables = new StoresMixedViews
            {
                OrdersStorsHds = header,
                OrdersStoreDtls = details,
                OrdersMarket = _context.OrdersMarkets.ToList(),
                OrdersLookupTable = _context.OrdersLookupTables.ToList(),
                CommdivViews = Price
            };

            return View(tables);

        }

        public IActionResult Spend_Income_Orders_RPT(string no, Mixed sm)
        {
            var header = _context.MarketBranchHds.Where(d => d.OrderNo == int.Parse(no) && d.Status == 2).ToList();
            if (header.Count > 0)
            {

                var details = _context.MarketBranchDtls.Where(d => d.OrderNo == int.Parse(no)).ToList();
                var Price = _context.CommdivViews.ToList();
                var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 1 && a.Code == details[0].ItemStatus).ToList();
                var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).Where(v => v.StoreCode == header[0].BranchNo).Distinct().SingleOrDefault();
                header[0].StatusName = itm_status[0].Descertion;
                header[0].MarketName = _market1.MarketName;

                var tables = new Mixed
                {
                    MarketBranchDtls = details,

                    MarketBranchHds = header,

                    OrdersMarket = _context.OrdersMarkets.ToList(),

                    OrdersLookupTable = _context.OrdersLookupTables.ToList(),
                    CommdivViews = Price

                };


                return View(tables);
            }
            else
            {
                return View();

            }

        }
        //لا تنسى تعدل تقرير الاسواق زي ركن التزويد

        public IActionResult Spend_Income_EL_Orders_Supply_RPT(string no)
        {
            var tables = new Mixed_Dstp_HD_DTL();
            List<ElDstpOrderDtl> details = new List<ElDstpOrderDtl>();

            var header = _context.ElDstpOrderHds.Where(d => d.DstpSrl == int.Parse(no)).ToList();

            details = _context.ElDstpOrderDtls.Where(d => d.DstpDtlSer == int.Parse(no)).ToList();

            if (details.Count > 0)
            {
                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.CompName }).Where(m => m.ItemCode == header[0].DstpItemsNo.ToString()).FirstOrDefault();
                var Price = _context.CommdivViews.ToList();
                var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 10 && a.Code == header[0].Status).ToList();
                var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).Where(v => v.StoreCode == details[0].DstpDtlMarketId).Distinct().SingleOrDefault();

                header[0].Status_name = itm_status[0].Descertion;

                tables = new Mixed_Dstp_HD_DTL
                {
                    ElD_HD_Collection = header,
                    ElD_DTL_Collection = details.OrderBy(f => f.DstpDtlMarketId),
                    Market_Collection = _context.OrdersMarkets.ToList(),
                    OrdersLookupTable = _context.OrdersLookupTables.ToList(),
                    CommdivViews = Price
                };

                return View(tables);
            }
            else
            {
                return RedirectToAction("Edit_check_flag2", "ElDstpOrderHds", new { cap = int.Parse(no) });
            }
        }

        public IActionResult Spend_Income_EL_Orders_Markets_RPT(string no, Mixed sm)
        {
            var tables = new Mixed_Dstp_HD_DTL();


            var header = _context.ElDstpOrderHds.Where(d => d.DstpSrl == int.Parse(no)).ToList();
            var details = _context.ElDstpOrderDtls.Where(d => d.DstpDtlSer == int.Parse(no) && d.Flag == 1 && d.DstpDtlMarketId == GetUserBranch()).OrderBy(r => r.DstpDtlMarketId).ToList();
            if (details.Count > 0)
            {


                //var details = _context.ElDstpOrderDtls.Where(d => d.DstpDtlSer == int.Parse(no) && d.DstpDtlMarketId == GetUserBranch()).ToList();

                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.CompName }).Where(m => m.ItemCode == header[0].DstpItemsNo.ToString()).FirstOrDefault();


                var Price = _context.CommdivViews.ToList();
                var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 10 && a.Code == header[0].Status).ToList();
                var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).Where(v => v.StoreCode == details[0].DstpDtlMarketId).Distinct().SingleOrDefault();
                header[0].Status_name = itm_status[0].Descertion;
                details[0].CompName = _AggNo.CompName;
                header[0].Market_name = _market1.MarketName;

                tables = new Mixed_Dstp_HD_DTL
                {
                    ElD_HD_Collection = header,

                    ElD_DTL_Collection = details,

                    Market_Collection = _context.OrdersMarkets.ToList(),

                    OrdersLookupTable = _context.OrdersLookupTables.ToList(),
                    CommdivViews = Price

                };

                return View(tables);
            }
            else
            {
                return Json(new { message = "يرجى ترحيل التوزيعة للاسواق المحددة اولاً" });

            }
            //return new JsonResult(new { Url = "Reports/Spend_Income_EL_Orders_Markets_RPT" },tables);



        }




        public IActionResult Spend_Income_Inv_Supply_RPT(string no, Mixed sm)
        {
            var header = _context.StoreCheckItemsHds.Where(d => d.Captureno == int.Parse(no) && d.Flag == 1).ToList();
            if (header.Count > 0)
            {
                var Received_qty = _context.StoreCheckItemsReceivedDtls.Select(r => new { r.SeqDtl, r.CaptureNo, r.ReceivedQty }).Where(d => d.CaptureNo == int.Parse(no)).Sum(c => c.ReceivedQty);

                var details = _context.StoreCheckItemsDtls.Where(d => d.Captureno == int.Parse(no)).ToList();

                details[0].Itemqty = Received_qty;



                var CommdivViews = _context.CommdivViews.ToList();
                var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 3 && a.Code == header[0].Status).ToList();
                header[0].StatusName = itm_status[0].Descertion;

                var tables = new Mixed_Check_Hd_Dtl
                {
                    DTLS_Collection = details,

                    HdR_Collection = header,


                    OrdersLookupTables = _context.OrdersLookupTables.ToList(),
                    CommdivViews = CommdivViews

                };


                return View(tables);
            }
            else
            {
                return View();

            }

        }
        // التعديل في Controller  
        //        [HttpPost]
        //        public IActionResult Goods_Inspection_Form(
        //[FromForm] string[] itemNos,
        //[FromForm] string[] batchNos,
        //[FromForm] decimal? captureNo)
        //        {
        //            try
        //            {
        //                List<VStoreCheckItem> header = new List<VStoreCheckItem>();

        //                if (itemNos?.Length > 0 && batchNos?.Length > 0)
        //                {
        //                    for (int i = 0; i < itemNos.Length; i++)
        //                    {
        //                        string itemNo = itemNos[i];
        //                        string batchNo = batchNos[i];

        //                        // البحث عن كل عنصر باستخدام itemNo + batchNo + captureNo
        //                        var result = _context.VStoreCheckItems
        //                            .Where(d =>
        //                                d.Itemno == itemNo &&
        //                                d.BatchNoH == batchNo &&
        //                                d.CapturenoH == captureNo)
        //                            .ToList();

        //                        header.AddRange(result);
        //                    }

        //                    // إزالة التكرار باستخدام المقارن المخصص
        //                    header = header
        //                        .AsEnumerable()
        //                        .Distinct(new VStoreCheckItemComparer())
        //                        .ToList();
        //                }

        //                // جلب التفاصيل الإضافية
        //                if (header.Any())
        //                {
        //                    foreach (var item in header)
        //                    {
        //                        var notes = _context.StoreCheckItemsCheckDtls
        //                            .Where(d => d.CaptureNo == item.CapturenoH && d.SeqDtl == item.SeqD)
        //                            .Select(d => d.CheckNotes)
        //                            .ToList();

        //                        item.CheckNotes = string.Join(", ", notes);

        //                        var dates = _context.StoreCheckItemsCheckDtls
        //                            .Where(d => d.CaptureNo == item.CapturenoH && d.SeqDtl == item.SeqD)
        //                            .Select(d => new { d.StartDate, d.EndDate, d.CaretedDate })
        //                            .FirstOrDefault();

        //                        if (dates != null)
        //                        {
        //                            item.StartDateCd = dates.StartDate;
        //                            item.EndDateCd = dates.EndDate;
        //                            item.CaretedDateCd = dates.CaretedDate;
        //                        }

        //                        item.CheckQty = _context.StoreCheckItemsCheckDtls
        //                            .Where(d => d.CaptureNo == item.CapturenoH && d.SeqDtl == item.SeqD)
        //                            .Select(d => d.CheckQty)
        //                            .FirstOrDefault();
        //                    }

        //                    return View(new VStoreCheckItem
        //                    {
        //                        View_Collection = header
        //                    });
        //                }

        //                return View(new VStoreCheckItem
        //                {
        //                    View_Collection = Enumerable.Empty<VStoreCheckItem>()
        //                });
        //            }
        //            catch (Exception ex)
        //            {
        //                // تسجيل الخطأ
        //                return View(new VStoreCheckItem
        //                {
        //                    View_Collection = Enumerable.Empty<VStoreCheckItem>()
        //                });
        //            }
        //        }

        [HttpPost]
        [Authorize(Roles = "admin,follow_supply_materials")]
        public IActionResult Goods_Inspection_Form(
            [FromForm] string[] itemNos,
            [FromForm] string[] batchNos,
            [FromForm] decimal? captureNo)
        {
            try
            {
                if (itemNos == null || batchNos == null || itemNos.Length == 0 || batchNos.Length == 0 || captureNo == null)
                {
                    return View(new VStoreCheckItem { View_Collection = Enumerable.Empty<VStoreCheckItem>() });
                }

                // 1. جلب البيانات الأساسية دفعة واحدة للمستند بالكامل
                var requestedPairs = new HashSet<string>();
                for (int i = 0; i < itemNos.Length; i++)
                {
                    requestedPairs.Add($"{itemNos[i]}_{batchNos[i]}");
                }

                var allItemsInCapture = _context.VStoreCheckItems
                    .Where(d => d.CapturenoH == captureNo && itemNos.Contains(d.Itemno))
                    .ToList();

                var header = allItemsInCapture
                    .Where(d => requestedPairs.Contains($"{d.Itemno}_{d.BatchNoH}"))
                    .Distinct(new VStoreCheckItemComparer())
                    .ToList();

                if (header.Any())
                {
                    // 2. جلب أحدث تواريخ الاتفاقيات دفعة واحدة
                    var uniqueItemCodes = header.Select(h => h.Itemno).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();
                    var uniqueBarcodes = header.Select(h => h.Barcode).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();

                    var commdivData = _context.CommdivViews
                        .Where(c => uniqueItemCodes.Contains(c.ItemCode) || uniqueBarcodes.Contains(c.Barcode))
                        .Select(c => new CommdivView
                        {
                            ItemCode = c.ItemCode,
                            Barcode = c.Barcode,
                            AgrmntEndDate = c.AgrmntEndDate,
                            CompName = c.CompName
                        })
                        .ToList();

                    var latestAgreementsMap = commdivData
                        .GroupBy(c => c.ItemCode ?? c.Barcode)
                        .ToDictionary(
                            g => g.Key,
                            g => g.OrderByDescending(c => c.AgrmntEndDate).FirstOrDefault()
                        );

                    // 3. جلب تفاصيل المعاينة دفعة واحدة
                    var seqs = header.Select(h => h.SeqD).ToList();
                    var checkDetails = _context.StoreCheckItemsCheckDtls
                        .Where(d => d.CaptureNo == (long?)captureNo && seqs.Contains(d.SeqDtl))
                        .ToList();

                    var detailsMap = checkDetails
                        .GroupBy(d => d.SeqDtl)
                        .ToDictionary(g => g.Key, g => g.ToList());

                    // 4. ربط البيانات
                    foreach (var item in header)
                    {
                        string lookupKey = item.Itemno ?? item.Barcode;
                        if (lookupKey != null && latestAgreementsMap.TryGetValue(lookupKey, out var latestAgrmnt))
                        {
                            item.CommdivData = latestAgrmnt;
                        }

                        if (item.SeqD.HasValue && detailsMap.TryGetValue((long)item.SeqD.Value, out var itemDetails))
                        {
                            item.CheckNotes = string.Join(", ", itemDetails.Select(d => d.CheckNotes).Where(n => !string.IsNullOrEmpty(n)));
                            var firstDetail = itemDetails.FirstOrDefault();
                            if (firstDetail != null)
                            {
                                item.StartDateCd = firstDetail.StartDate;
                                item.EndDateCd = firstDetail.EndDate;
                                item.CaretedDateCd = firstDetail.CaretedDate;
                                item.CheckQty = firstDetail.CheckQty;
                            }
                        }
                    }
                    return View(new VStoreCheckItem { View_Collection = header });
                }
                return View(new VStoreCheckItem { View_Collection = Enumerable.Empty<VStoreCheckItem>() });
            }
            catch (Exception ex)
            {
                return View(new VStoreCheckItem { View_Collection = Enumerable.Empty<VStoreCheckItem>() });
            }
        }

        public class VStoreCheckItemComparer : IEqualityComparer<VStoreCheckItem>
        {
            public bool Equals(VStoreCheckItem x, VStoreCheckItem y)
            {
                return x.Itemno == y.Itemno &&
                       x.BatchNoH == y.BatchNoH &&
                       x.CapturenoH == y.CapturenoH;
            }

            public int GetHashCode(VStoreCheckItem obj)
            {
                return obj.Itemno.GetHashCode() ^
                       obj.BatchNoH.GetHashCode() ^
                       obj.CapturenoH.GetHashCode();
            }
        }


        /// <summary>
        /// GET: نموذج معاينة مباشر — يُستخدم من شاشة DocumentList بدلاً من InspectItem
        /// يجلب raqm الدفعة من SP ثم يعيد نفس بيانات VStoreCheckItems مع نفس التخصيب
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Goods_Inspection_Form_Direct(string itemNum, int docNum)
        {
            try
            {
                var connectionString = _configuration.GetConnectionString("DefaultConnection");

                // 1) جلب أرقام الدفعات المرتبطة بهذا المستند والمادة عبر الـ SP
                var batchNos = new List<string>();
                using (var conn = new OracleConnection(connectionString))
                {
                    await conn.OpenAsync();
                    using var cmd = new OracleCommand("ARMYINV.GET_INSPECT_ITEM_DTLS", conn);
                    cmd.CommandType = System.Data.CommandType.StoredProcedure;
                    cmd.Parameters.Add(new OracleParameter("p_doc_num", OracleDbType.Decimal) { Value = docNum });
                    cmd.Parameters.Add(new OracleParameter("p_item_num", OracleDbType.Varchar2) { Value = itemNum });
                    cmd.Parameters.Add(new OracleParameter("p_result", OracleDbType.RefCursor) { Direction = System.Data.ParameterDirection.Output });

                    using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        var bn = !reader.IsDBNull(9) ? reader.GetValue(9)?.ToString() : null;
                        if (!string.IsNullOrEmpty(bn) && !batchNos.Contains(bn))
                            batchNos.Add(bn);
                    }
                }

                if (!batchNos.Any())
                {
                    return View("Goods_Inspection_Form",
                        new VStoreCheckItem { View_Collection = Enumerable.Empty<VStoreCheckItem>() });
                }

                // 2) جلب البيانات من VStoreCheckItems باستخدام رقم المادة + أرقام الدفعات
                var allItems = _context.VStoreCheckItems
                    .Where(d => d.Itemno == itemNum && batchNos.Contains(d.BatchNoH))
                    .ToList();

                var header = allItems
                    .Distinct(new VStoreCheckItemComparer())
                    .ToList();

                if (!header.Any())
                {
                    return View("Goods_Inspection_Form",
                        new VStoreCheckItem { View_Collection = Enumerable.Empty<VStoreCheckItem>() });
                }

                // 3) تخصيب البيانات — نفس منطق Goods_Inspection_Form POST
                var uniqueItemCodes = header.Select(h => h.Itemno).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();
                var uniqueBarcodes  = header.Select(h => h.Barcode).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();

                var commdivData = _context.CommdivViews
                    .Where(c => uniqueItemCodes.Contains(c.ItemCode) || uniqueBarcodes.Contains(c.Barcode))
                    .Select(c => new CommdivView
                    {
                        ItemCode      = c.ItemCode,
                        Barcode       = c.Barcode,
                        AgrmntEndDate = c.AgrmntEndDate,
                        CompName      = c.CompName
                    })
                    .ToList();

                var latestAgreementsMap = commdivData
                    .GroupBy(c => c.ItemCode ?? c.Barcode)
                    .ToDictionary(
                        g => g.Key,
                        g => g.OrderByDescending(c => c.AgrmntEndDate).FirstOrDefault()
                    );

                var seqs = header.Select(h => h.SeqD).ToList();

                // نبحث في StoreCheckItemsCheckDtls باستخدام CapturenoH الذي جلبناه من VStoreCheckItems
                var captureNos = header.Select(h => (long?)h.CapturenoH).Distinct().ToList();

                var checkDetails = _context.StoreCheckItemsCheckDtls
                    .Where(d => captureNos.Contains(d.CaptureNo) && seqs.Contains(d.SeqDtl))
                    .ToList();

                var detailsMap = checkDetails
                    .GroupBy(d => d.SeqDtl)
                    .ToDictionary(g => g.Key, g => g.ToList());

                foreach (var item in header)
                {
                    string lookupKey = item.Itemno ?? item.Barcode;
                    if (lookupKey != null && latestAgreementsMap.TryGetValue(lookupKey, out var latestAgrmnt))
                        item.CommdivData = latestAgrmnt;

                    if (item.SeqD.HasValue && detailsMap.TryGetValue((long)item.SeqD.Value, out var itemDetails))
                    {
                        item.CheckNotes   = string.Join(", ", itemDetails.Select(d => d.CheckNotes).Where(n => !string.IsNullOrEmpty(n)));
                        var firstDetail   = itemDetails.FirstOrDefault();
                        if (firstDetail != null)
                        {
                            item.StartDateCd   = firstDetail.StartDate;
                            item.EndDateCd     = firstDetail.EndDate;
                            item.CaretedDateCd = firstDetail.CaretedDate;
                            item.CheckQty      = firstDetail.CheckQty;
                        }
                    }
                }

                return View("Goods_Inspection_Form", new VStoreCheckItem { View_Collection = header });
            }
            catch (Exception)
            {
                return View("Goods_Inspection_Form",
                    new VStoreCheckItem { View_Collection = Enumerable.Empty<VStoreCheckItem>() });
            }
        }

        public bool HasBatchNo(decimal captureNo)
        {
            return _context.VStoreCheckItems
                .Any(d => d.CapturenoH == captureNo && !string.IsNullOrEmpty(d.BatchNoH));
        }

        [HttpPost] // تغيير الطريقة إلى POST
        public IActionResult lab_test([FromForm] string[] itemNos, [FromForm] string[] batchNos) // تغيير FromQuery إلى FromForm
        {
            try
            {
                var header = _context.VStoreCheckItems
                    .Where(d => itemNos.Contains(d.Itemno) &&
                                batchNos.Contains(d.BatchNoH) &&
                                !string.IsNullOrEmpty(d.BatchNoH))
                    .AsEnumerable()
                    .GroupBy(d => d.Itemno)
                    .Select(g => g.First())
                    .ToList();

                // التحقق من وجود عناصر في header
                if (header.Any())
                {
                    foreach (var item in header)
                    {
                        // استعلام للحصول على CheckNotes
                        var notes = _context.StoreCheckItemsCheckDtls
                            .Where(d => d.CaptureNo == item.CapturenoH && d.BatchNo == item.BatchNoH)
                            .Select(d => d.CheckNotes)
                            .ToList();
                        item.CheckNotes = string.Join(", ", notes);

                        // استعلام للحصول على تواريخ EndDate و StartDate
                        var dates = _context.StoreCheckItemsCheckDtls
                            .Where(d => d.CaptureNo == item.CapturenoH && d.BatchNo == item.BatchNoH)
                            .Select(d => new { d.StartDate, d.EndDate })
                            .ToList();

                        // تعيين القيم للتواريخ
                        item.StartDateCd = dates.Select(d => d.StartDate).FirstOrDefault();
                        item.EndDateCd = dates.Select(d => d.EndDate).FirstOrDefault();
                    }
                }

                var hijriData = GetHijriYearAndMonthFromDatabase();

                var tables = new VStoreCheckItem
                {
                    View_Collection = header
                };

                ViewBag.HijriYear = hijriData.HijriYear;
                ViewBag.HijriMonth = hijriData.HijriMonth;
                ViewBag.GregorianMonth = hijriData.GregorianMonth;

                return View(tables);
            }
            catch (Exception ex)
            {
                // قم بتسجيل الاستثناء هنا
                return View(new VStoreCheckItem
                {
                    View_Collection = Enumerable.Empty<VStoreCheckItem>()
                });
            }
        }




        private (string HijriYear, string HijriMonth, string GregorianMonth) GetHijriYearAndMonthFromDatabase()
        {
            string hijriMonth = "";
            string hijriYear = "";
            string gregorianMonth = "";
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                connection.Open();

                string queryYear = "SELECT TO_CHAR(SYSDATE, 'YYYY', 'NLS_CALENDAR=''ARABIC hijrah''') AS hijri_year FROM dual";
                string queryMonth = "SELECT TO_CHAR(SYSDATE, 'MONTH', 'NLS_CALENDAR=''ARABIC hijrah''') AS hijri_month FROM dual";
                string queryGregorianMonth = @"
            SELECT CASE TO_CHAR(SYSDATE, 'MM')
                WHEN '01' THEN 'كانون الثاني'
                WHEN '02' THEN 'شباط'
                WHEN '03' THEN 'آذار'
                WHEN '04' THEN 'نيسان'
                WHEN '05' THEN 'أيار'
                WHEN '06' THEN 'حزيران'
                WHEN '07' THEN 'تموز'
                WHEN '08' THEN 'آب'
                WHEN '09' THEN 'أيلول'
                WHEN '10' THEN 'تشرين الأول'
                WHEN '11' THEN 'تشرين الثاني'
                WHEN '12' THEN 'كانون الأول'
            END AS arabic_month
            FROM dual";

                using (OracleCommand commandYear = new OracleCommand(queryYear, connection))
                {
                    OracleDataReader readerYear = commandYear.ExecuteReader();
                    if (readerYear.Read())
                    {
                        hijriYear = readerYear["hijri_year"].ToString();
                    }
                }

                using (OracleCommand commandMonth = new OracleCommand(queryMonth, connection))
                {
                    OracleDataReader readerMonth = commandMonth.ExecuteReader();
                    if (readerMonth.Read())
                    {
                        hijriMonth = readerMonth["hijri_month"].ToString();
                    }
                }

                using (OracleCommand commandGregorianMonth = new OracleCommand(queryGregorianMonth, connection))
                {
                    OracleDataReader readerGregorianMonth = commandGregorianMonth.ExecuteReader();
                    if (readerGregorianMonth.Read())
                    {
                        gregorianMonth = readerGregorianMonth["arabic_month"].ToString();
                    }
                }
            }

            return (hijriYear, hijriMonth, gregorianMonth);
        }


        public IActionResult Action_Method(string no, Mixed sm)
        {
            // استرجاع القيم من TempData
            var oldAgreementNumbersJson = TempData["OldAgreementNumbers"] as string;
            if (!string.IsNullOrEmpty(oldAgreementNumbersJson))
            {
                var oldAgreementNumbers = JsonConvert.DeserializeObject<List<string>>(oldAgreementNumbersJson);
                ViewBag.OldAgreementNumbers = oldAgreementNumbers;
                Console.WriteLine(ViewBag.OldAgreementNumbers);
                Console.WriteLine($"TempData: {TempData["OldAgreementNumbers"]}");
                Console.WriteLine($"Old Agreement Numbers JSON: {oldAgreementNumbersJson}");
                Console.WriteLine($"Old Agreement Numbers List: {string.Join(", ", oldAgreementNumbers)}");

            }
            var hijriData = GetHijriYearAndMonthFromDatabase();

            ViewBag.HijriYear = hijriData.HijriYear;
            ViewBag.HijriMonth = hijriData.HijriMonth;
            ViewBag.GregorianMonth = hijriData.GregorianMonth;
            ViewBag.CurrentYear = DateTime.Now.Year;
            ViewBag.CurrentYearInArabic = ConvertToArabicNumbers(DateTime.Now.Year.ToString());
            ViewBag.HijriYearInArabic = ConvertToArabicNumbers(ViewBag.HijriYear);

            var header = _context.StoreCheckItemsHds
                                 .Where(d => d.Captureno == int.Parse(no) && d.Flag == 1)
                                 .FirstOrDefault();

            if (header != null)
            {
                var qtyP = header.Qty_P; // استرجاع قيمة QTY_P
                ViewBag.Qty_P = qtyP; // إضافتها إلى ViewBag لاستخدامها في التقرير



                var details = _context.StoreCheckItemsDtls
                                      .Where(d => d.Captureno == int.Parse(no))
                                      .ToList();

                var Price = _context.CommdivViews.ToList();
                var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 11 && a.Code == int.Parse(details[0].Result)).ToList();
                var SupplySubject = _context.OrdersLookupTables.Where(a => a.Type == 14 && a.Code == int.Parse(header.SupplySubject.ToString())).ToList();

                if (itm_status.Any())
                {
                    header.StatusName = itm_status[0].Descertion;
                }
                if (SupplySubject.Any())
                {
                    header.SupplySubject_Name = SupplySubject[0].Descertion;
                }

                var tables = new Mixed_Check_Hd_Dtl
                {
                    DTLS_Collection = details,
                    HdR_Collection = new List<StoreCheckItemsHd> { header }, // إرجاع header كـ قائمة تحتوي على عنصر واحد
                    OrdersLookupTables = _context.OrdersLookupTables.ToList(),
                    CommdivViews = Price
                };

                return View(tables);
            }
            else
            {
                return View();
            }
        }


        public static string ConvertToArabicNumerals(string input)
        {
            var arabicNumerals = new[] { '٠', '١', '٢', '٣', '٤', '٥', '٦', '٧', '٨', '٩' };
            var output = new StringBuilder(input.Length);

            foreach (var c in input)
            {
                if (char.IsDigit(c))
                {
                    output.Append(arabicNumerals[c - '0']);
                }
                else
                {
                    output.Append(c);
                }
            }

            return output.ToString();
        }



        public Int64 GetUserBranch()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            return (Int64.Parse(username.BRANCHID.ToString()));

        }


        public List<string> Spilit_Markets(string Markets)
        {
            List<string> Spilit_Markets = new List<string>();
            if (Markets != null)
            {
                string[] SplitList = { "," };
                string[] MarketsAfterSplit = Markets.Split(SplitList, StringSplitOptions.None);
                foreach (var item in MarketsAfterSplit)
                {
                    Spilit_Markets.Add(item);
                }
            }
            return Spilit_Markets;
        }
        public string ConvertToArabicNumbers(string input)
        {
            string[] arabicDigits = { "٠", "١", "٢", "٣", "٤", "٥", "٦", "٧", "٨", "٩" };
            string result = string.Empty;
            foreach (char c in input)
            {
                if (char.IsDigit(c))
                {
                    result += arabicDigits[int.Parse(c.ToString())];
                }
                else
                {
                    result += c; // للتعامل مع الأحرف غير الرقمية
                }
            }
            return result;
        }







        [HttpPost]
        public IActionResult GetData()
        {
            var stList = _context.StoreCheckItemsHds.OrderByDescending(r => r.Captureno).ToList();


            return new JsonResult(new { data = stList });

        }
        public IActionResult Spend_Income_Orders(string no, Mixed sm)
        {
            var header = _context.MarketBranchHds.Where(d => d.OrderNo == int.Parse(no) && d.Status == 2).ToList();
            if (header.Count > 0)
            {

                var details = _context.MarketBranchDtls.Where(d => d.OrderNo == int.Parse(no)).ToList();
                var Price = _context.CommdivViews.ToList();
                var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 1 && a.Code == details[0].ItemStatus).ToList();
                var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).Where(v => v.StoreCode == header[0].BranchNo).Distinct().SingleOrDefault();
                header[0].StatusName = itm_status[0].Descertion;
                header[0].MarketName = _market1.MarketName;

                var tables = new Mixed
                {
                    MarketBranchDtls = details,

                    MarketBranchHds = header,

                    OrdersMarket = _context.OrdersMarkets.ToList(),

                    OrdersLookupTable = _context.OrdersLookupTables.ToList(),
                    CommdivViews = Price

                };


                return View(tables);
            }
            else
            {
                return View();

            }

        }

    }

}

