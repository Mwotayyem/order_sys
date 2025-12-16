
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.TeamFoundation.Common;
using MCE_Electronic_Orders.Auth;
using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "add_offers,admin")]
    public class OffersAddController : Controller
    {
        private readonly ModelContext _context;
        private readonly IConfiguration _configuration;

        public OffersAddController(ModelContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public ActionResult Index(Offer Offerss, offers_mixed offer_mixed, int type, int code, int status)
        {
            var companies = _context.CommdivViews
                                    .Select(o => new { o.CompName, o.AgrmntCompCode })
                                    .Distinct()
                                    .OrderBy(o => o.CompName)
                                    .ToList();

            ViewBag.Companies = new SelectList(companies, "AgrmntCompCode", "CompName");

            return View(Get_Header_Details(Offerss, offer_mixed, type, code, status));
        }

        public JsonResult GetAgreementsByCompany(long companyCode)
        {
            var agreements = _context.CommdivViews
                                     .Where(m => m.AgrmntCompCode == companyCode)
                                     .Select(d => d.AgrmntNo)
                                     .Distinct()
                                     .ToList();

            if (agreements != null && agreements.Any())
            {
                return Json(new { success = true, agreements = agreements, companyCode = companyCode });
            }
            else
            {
                return Json(new { success = false, message = "لا توجد اتفاقيات لهذه الشركة." });
            }
        }


        public JsonResult GetItemsByAgreementAndOffer(string agrmntNo)
        {
            var items = _context.CommdivViews
                                .Where(m => m.AgrmntNo == agrmntNo)
                                .Select(d => new
                                {
                                    itemCode = d.ItemCode,
                                    itemName = d.FullName,
                                    itemSalePrice = d.ItemSalesPrice,
                                    barcode = d.Barcode
                                })
                                .Distinct()
                                .ToList();

            if (items != null && items.Any())
            {
                return Json(new { success = true, items = items });
            }
            else
            {
                return Json(new { success = false, message = "لا توجد مواد مرتبطة بهذه الاتفاقية." });
            }
        }



        [HttpGet]
        public IActionResult SEARCH(string itemNo, string marketId, int? year, DateTime? startDate, DateTime? endDate)
        {
            List<MarketDataModel> data = new List<MarketDataModel>();
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                string query = @"
            SELECT 
                MARKET_ID, MARKET_NAME,
                CURYEAR,  
                ITEMNO, ITEMSHORTNAME,
                SUM(ITEMQTY) as TOTAL_QTY, 
                ITEMPRICE, 
                SUM(TOTAL_PRICE) as TOTAL_PRICE, 
                DISCOUNT,
                CREATED_DATE
            FROM 
                COMMDIV.ALL_MARKETS_POSDTL
            WHERE 
                (:YEAR IS NULL OR CURYEAR = :YEAR)
                AND (:ITM_NO IS NULL OR ITEMNO = :ITM_NO)
                AND (:MARKETID IS NULL OR MARKET_ID = :MARKETID)
                AND CREATED_DATE BETWEEN 
                    NVL(:START_DATE, TO_DATE('2022-01-01', 'YYYY-MM-DD')) 
                    AND NVL(:END_DATE, SYSDATE)
            GROUP BY 
                MARKET_ID, MARKET_NAME, CURYEAR, DISCOUNT, ITEMNO, ITEMSHORTNAME, ITEMPRICE, CREATED_DATE";

                using (OracleCommand command = new OracleCommand(query, connection))
                {
                    // إضافة المعاملات
                    command.BindByName = true;

                    command.Parameters.Add(new OracleParameter("YEAR", OracleDbType.Int32)
                    {
                        Value = year.HasValue ? (object)year.Value : DBNull.Value
                    });

                    command.Parameters.Add(new OracleParameter("ITM_NO", OracleDbType.Varchar2)
                    {
                        Value = string.IsNullOrEmpty(itemNo) ? DBNull.Value : (object)itemNo
                    });

                    command.Parameters.Add(new OracleParameter("MARKETID", OracleDbType.Varchar2)
                    {
                        Value = string.IsNullOrEmpty(marketId) ? DBNull.Value : (object)marketId
                    });

                    // إضافة معاملات التاريخ
                    command.Parameters.Add(new OracleParameter("START_DATE", OracleDbType.Date)
                    {
                        Value = startDate.HasValue ? (object)startDate.Value : DBNull.Value
                    });

                    command.Parameters.Add(new OracleParameter("END_DATE", OracleDbType.Date)
                    {
                        Value = endDate.HasValue ? (object)endDate.Value : DBNull.Value
                    });

                    connection.Open();

                    try
                    {
                        using (OracleDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                MarketDataModel item = new MarketDataModel
                                {
                                    MARKET_ID = reader.GetString(reader.GetOrdinal("MARKET_ID")),
                                    MARKET_NAME = reader.GetString(reader.GetOrdinal("MARKET_NAME")),
                                    CURYEAR = reader.GetInt32(reader.GetOrdinal("CURYEAR")),
                                    ITEMNO = reader.GetString(reader.GetOrdinal("ITEMNO")),
                                    ITEMSHORTNAME = reader.GetString(reader.GetOrdinal("ITEMSHORTNAME")),
                                    ITEMQTY = reader.GetInt32(reader.GetOrdinal("TOTAL_QTY")),
                                    ITEMPRICE = reader.GetDecimal(reader.GetOrdinal("ITEMPRICE")),
                                    TOTAL_PRICE = reader.GetDecimal(reader.GetOrdinal("TOTAL_PRICE")),
                                    DISCOUNT = reader.GetDecimal(reader.GetOrdinal("DISCOUNT")),
                                    // إضافة قراءة التاريخ
                                    CREATED_DATE = reader.GetDateTime(reader.GetOrdinal("CREATED_DATE"))
                                };
                                data.Add(item);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // معالجة الخطأ
                        Console.WriteLine(ex.Message);
                        throw;
                    }
                }
            }
            return View(data);
        }





        [HttpPost]
        public IActionResult SaveAllData([FromBody] OfferDataWrapper data)
        {
            if (data == null)
            {
                return Json(new { success = false, message = "البيانات غير صالحة" });
            }

            long orderNo = 0;

            try
            {
                // التحقق من صحة البيانات
                if (ModelState.IsValid)
                {
                    try
                    {
                        // استخراج رقم العرض التالي
                        try
                        {
                            int status = 1;

                            var maxOfferNo = _context.Offers
                                .Where(m => m.Status == status)
                                .Max(o => (long?)o.OfferNo);

                            if (maxOfferNo.HasValue && maxOfferNo.Value != 0)
                            {
                                orderNo = _context.Offers.Max(o => (long?)o.OfferNo).GetValueOrDefault() + 1;
                            }
                            else
                            {
                                orderNo = 1;
                            }
                        }
                        catch (Exception ex)
                        {
                            // إذا لم تكن هناك عروض، ابدأ من 1
                            orderNo = 1;
                            System.Diagnostics.Debug.WriteLine("خطأ في استخراج رقم العرض: " + ex.Message);
                        }
                    }
                    catch (Exception ex)
                    {
                        return Json(new { success = false, message = "خطأ في الحصول على رقم العرض: " + ex.Message + (ex.InnerException != null ? ", تفاصيل: " + ex.InnerException.Message : "") });
                    }
                }

                // طباعة نوع البيانات للتأكد من الصحة
                System.Diagnostics.Debug.WriteLine("نوع البيانات المستلمة: " + data.GetType().Name);
                System.Diagnostics.Debug.WriteLine("عدد العناصر: " + (data.Items?.Count.ToString() ?? "0"));

                // حفظ بيانات العرض
                var offer = new Offer
                {
                    OfferNo = orderNo,
                    OfferDesc = data.Offerss?.OfferDesc ?? string.Empty,
                    OfferCode = data.Offerss?.OfferCode ?? 0,
                    OfferTYPE = data.Offerss?.OfferTYPE ?? 0,
                    OfferStartDate = data.Offerss?.OfferStartDate ?? DateTime.Now,
                    OfferEndDate = data.Offerss?.OfferEndDate ?? DateTime.Now.AddMonths(1),
                    Status = 1,
                    OfferYear = 2024,
                    OfferCompany = data.Offerss?.OfferCompany ?? 0,

                    OfferSpecialNote = 1
                };

                // طباعة معلومات العرض قبل الحفظ
                System.Diagnostics.Debug.WriteLine("معلومات العرض قبل الحفظ:");
                System.Diagnostics.Debug.WriteLine($"OfferNo: {offer.OfferNo}");
                System.Diagnostics.Debug.WriteLine($"OfferDesc: {offer.OfferDesc}");
                System.Diagnostics.Debug.WriteLine($"OfferCode: {offer.OfferCode}");

                _context.Offers.Add(offer);

                try
                {
                    _context.SaveChanges();
                    System.Diagnostics.Debug.WriteLine("تم حفظ العرض بنجاح");
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = "حدث خطأ أثناء حفظ العرض: " + ex.Message + (ex.InnerException != null ? ", تفاصيل: " + ex.InnerException.Message : "") });
                }

                // حفظ بيانات العناصر
                if (data.Items != null && data.Items.Any())
                {
                    foreach (var item in data.Items)
                    {
                        try
                        {
                            var offerItem = new OfferItem
                            {
                                OfferNo = orderNo,
                                ItemBarcode = item.Barcode ?? string.Empty,
                                ItemName = item.ItemName ?? string.Empty,
                                ItemCurrPrice = item.ItemSalePrice.GetValueOrDefault(),
                                ItemOfferPrice = item.ItemOfferPrice.GetValueOrDefault(),
                                ItemMceCost = item.ItemMceCost.GetValueOrDefault(),
                                ItemCompanyCost = item.ItemCompanyCost.GetValueOrDefault(),
                                Status = 1,
                                OfferYear = 2024,
                                AgrmntNo = item.AgrmntNo ?? string.Empty,
                                ItemCode = item.ItemNo.ToString(),
                                OfferQty = item.OfferQty,
                                OfferFreeQty = item.OfferFreeQty.GetValueOrDefault(),
                                OfferFreeItems = item.OfferFreeItems ?? string.Empty,
                                OfferFreePrice = item.OfferFreePrice.GetValueOrDefault(),
                                OfferType = data.Offerss?.OfferTYPE ?? 0
                            };
                            _context.OfferItems.Add(offerItem);
                            System.Diagnostics.Debug.WriteLine($"تمت إضافة العنصر: {item.ItemName}");
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"خطأ في إضافة العنصر: {ex.Message}");
                        }
                    }

                    try
                    {
                        _context.SaveChanges();
                        System.Diagnostics.Debug.WriteLine("تم حفظ العناصر بنجاح");
                    }
                    catch (Exception ex)
                    {
                        return Json(new { success = false, message = "حدث خطأ أثناء حفظ العناصر: " + ex.Message + (ex.InnerException != null ? ", تفاصيل: " + ex.InnerException.Message : "") });
                    }
                }

                // حفظ بيانات الأسواق
                if (data.MarketIds != null && data.MarketIds.Count > 0)
                {
                    foreach (var id in data.MarketIds)
                    {
                        try
                        {
                            var offerMarket = new OfferMarket
                            {
                                OfferNo = offer.OfferNo,
                                MarketNo = long.Parse(id),
                                Status = 1,
                                OfferYear = 2024
                            };
                            _context.OfferMarkets.Add(offerMarket);
                            System.Diagnostics.Debug.WriteLine($"تمت إضافة السوق: {id}");
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"خطأ في إضافة السوق: {ex.Message}");
                        }
                    }

                    try
                    {
                        _context.SaveChanges();
                        System.Diagnostics.Debug.WriteLine("تم حفظ الأسواق بنجاح");
                    }
                    catch (Exception ex)
                    {
                        return Json(new { success = false, message = "حدث خطأ أثناء حفظ الأسواق: " + ex.Message + (ex.InnerException != null ? ", تفاصيل: " + ex.InnerException.Message : "") });
                    }
                }

                return Json(new { success = true, message = "تم حفظ البيانات بنجاح.", offerNo = orderNo });
            }
            catch (Exception ex)
            {
                // سجّل الخطأ في السجلات وأعد كل المعلومات للمتصفح
                System.Diagnostics.Debug.WriteLine("خطأ: " + ex.ToString());
                return Json(new
                {
                    success = false,
                    message = "حدث خطأ أثناء حفظ البيانات: " + ex.Message,
                    details = ex.InnerException?.Message ?? "لا توجد تفاصيل إضافية",
                    stack = ex.StackTrace
                });
            }
        }
        [HttpGet]
        public IActionResult TestDatabaseConnection()
        {
            try
            {
                // اختبار بسيط للاتصال بقاعدة البيانات
                bool isConnected = _context.Database.CanConnect();

                if (isConnected)
                {
                    // محاولة إجراء استعلام بسيط
                    var testResult = _context.Offers.Take(1).ToList();
                    return Json(new { success = true, message = "اتصال قاعدة البيانات يعمل بشكل صحيح" });
                }
                else
                {
                    return Json(new { success = false, message = "فشل الاتصال بقاعدة البيانات" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "خطأ في الاتصال بقاعدة البيانات: " + ex.Message, details = ex.InnerException?.Message });
            }
        }

            [HttpPost]
            public IActionResult TestModel([FromBody] OfferDataWrapper data)
            {
                try
                {
                    if (data == null)
                    {
                        return Json(new { success = false, message = "البيانات غير صالحة (null)" });
                    }

                    // تجميع معلومات النموذج للتشخيص
                    var modelInfo = new
                    {
                        HasOfferss = data.Offerss != null,
                        OffersType = data.Offerss?.GetType().FullName ?? "null",
                        ItemsCount = data.Items?.Count ?? 0,
                        HasItems = data.Items != null && data.Items.Any(),
                        ItemsType = data.Items?.GetType().FullName ?? "null",
                        HasMarketIds = data.MarketIds != null && data.MarketIds.Count > 0,
                        MarketIdsCount = data.MarketIds?.Count ?? 0
                    };

                    // فحص صحة النموذج
                    if (!ModelState.IsValid)
                    {
                        var errors = ModelState
                            .Where(x => x.Value.Errors.Count > 0)
                            .Select(x => new { x.Key, Errors = x.Value.Errors.Select(e => e.ErrorMessage).ToList() })
                            .ToList();

                        return Json(new { success = false, message = "النموذج غير صالح", details = errors, modelInfo });
                    }

                    // فحص بنية نموذج العرض
                    var offerData = data.Offerss != null ? new
                    {
                        HasOfferDesc = !string.IsNullOrEmpty(data.Offerss.OfferDesc),
                        HasOfferCode = data.Offerss.OfferCode,
                        HasOfferTYPE = data.Offerss.OfferTYPE,
                        HasStartDate = data.Offerss.OfferStartDate,
                        HasEndDate = data.Offerss.OfferEndDate,
                        HasOfferCompany = data.Offerss.OfferCompany.HasValue

            } : null;

                    // فحص بنية العنصر الأول في نموذج العناصر (إذا وجد)
                    var firstItemData = data.Items != null && data.Items.Any() ? new
                    {
                        HasBarcode = !string.IsNullOrEmpty(data.Items[0].Barcode),
                        HasItemName = !string.IsNullOrEmpty(data.Items[0].ItemName),
                        HasItemSalePrice = data.Items[0].ItemSalePrice,
                        HasItemOfferPrice = data.Items[0].ItemOfferPrice,
                        HasItemMceCost = data.Items[0].ItemMceCost,
                        HasItemCompanyCost = data.Items[0].ItemCompanyCost,
                        HasAgrmntNo = !string.IsNullOrEmpty(data.Items[0].AgrmntNo),
                        HasItemNo = data.Items[0].ItemNo
                    } : null;

                    return Json(new
                    {
                        success = true,
                        message = "نموذج البيانات صالح",
                        modelInfo,
                        offerData,
                        firstItemData
                    });
                }
                catch (Exception ex)
                {
                    return Json(new
                    {
                        success = false,
                        message = "حدث خطأ أثناء اختبار النموذج: " + ex.Message,
                        details = ex.InnerException?.Message,
                        stack = ex.StackTrace
                    });
                }
            }

        [HttpPost]
        public ActionResult CheckItemStatus(string barcode, DateTime? offerStartDate, DateTime? offerEndDate, decimal OffYear)
        {
            try
            {
                var item = _context.OfferItems.FirstOrDefault(i => i.ItemCode == barcode && i.OfferYear == OffYear && i.Status == 1);
                if (item != null)
                {
                    var offer = _context.Offers.FirstOrDefault(o => o.OfferNo == item.OfferNo && o.OfferYear == OffYear && o.Status == 1);

                    if (offer != null)
                    {
                        bool isActive = item.Status == 1 &&
                            offer.OfferStartDate <= (offerStartDate.HasValue ? offerStartDate.Value.Date : DateTime.MaxValue) &&
                            offer.OfferEndDate >= (offerEndDate.HasValue ? offerEndDate.Value.Date : DateTime.MinValue);

                        return Json(new { success = true, isActive = isActive });
                    }
                }

                return Json(new { success = true, isActive = false });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }




        public offers_mixed Get_Header_Details(Offer Offerss, offers_mixed offer_mixed, int type, int code, int status)
        {
            try
            {
                // استرجاع قائمة الشركات وترتيبها أبجديًا
                var _Companies2 = _context.CommdivViews
                                          .Select(o => new { o.CompName, o.AgrmntCompCode })
                                          .OrderBy(v => v.CompName)
                                          .Distinct();

                // ضبط ViewBag لعرض الشركات في القائمة المنسدلة
                ViewBag.CompNo = new SelectList(_Companies2, "AgrmntCompCode", "CompName");

                ViewBag.OrdersLookupTable = _context.OrdersLookupTables.Where(olt => olt.Type == 15).ToList();
                ViewBag.OrdersLookupTablee = _context.OrdersLookupTables.Where(olt => olt.Type == 17).ToList();
                //var ITEM_OFFERS_TYPE_CODES = _context.ItemOffersTypeCodes.Select(o => new { o.CCode, o.CDesc })
                //                          .OrderBy(v => v.CDesc)
                //                          .Distinct();

                //ViewBag.ITEMOFFERSTYPE= new SelectList(ITEM_OFFERS_TYPE_CODES, "CCode", "CDesc");
                // استرجاع حالة العروض بناءً على الكود والنوع
                var _Status = _context.OrdersLookupTables
                                      .Where(x => x.Code == code && x.Type == type)
                                      .OrderBy(v => v.Type)
                                      .Select(o => new { o.Type, o.Code, o.Descertion });

                // استرجاع قائمة الأسواق وترتيبها أبجديًا
                var _market1 = _context.OrdersMarkets
                                       .Select(o => new { o.MarketName, o.StoreCode })
                                       .OrderBy(v => v.MarketName)
                                       .Distinct();

                // ضبط ViewBag لعرض الأسواق في القائمة المنسدلة
                ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");

                // تهيئة النموذج بالعناصر المسترجعة
                var model = new offers_mixed()
                {

                    //OfferItems = query.AsEnumerable(),
                    itemstatus = _context.Items.Where(c => c.ITEMSSTATUS == 0).ToList(),
                    OrdersLookupTable = _context.OrdersLookupTables.ToList(),

                    //    Offers = query1.AsEnumerable(),
                };

                return model;
            }
            catch (Exception ex)
            {
                // التعامل مع الاستثناءات وتسجيلها
                Console.WriteLine($"Error in Get_Header_Details: {ex.Message}");
                // يمكن إعادة توجيه المستخدم إلى صفحة خطأ مخصصة أو إعادة قيمة افتراضية
                return new offers_mixed();
            }
        }

        [HttpPost]
        public IActionResult SaveItems([FromBody] List<OfferItemViewModel> items)
        {
            if (items == null || !items.Any())
            {
                return Json(new { success = false, message = "لا توجد بيانات لحفظها." });
            }

            try
            {
                foreach (var item in items)
                {
                    var offerItem = new OfferItem
                    {
                        OfferNo = 2004, // يجب أن تحصل على OfferNo من مكان ما
                        ItemBarcode = item.Barcode,
                        ItemName = item.ItemName,
                        ItemCurrPrice = item.ItemSalePrice,
                        ItemOfferPrice = item.ItemOfferPrice,
                        ItemMceCost = item.ItemMceCost,
                        ItemCompanyCost = item.ItemCompanyCost,
                        Status = 1,

                        OfferYear = 2024, // أو أي سنة تريد استخدامها
                        AgrmntNo = item.AgrmntNo,
                        ItemCode = item.ItemNo.ToString() // تحويل ItemNo من long إلى string
                    };
                    _context.OfferItems.Add(offerItem);
                }
                _context.SaveChanges();

                return Json(new { success = true, message = "تم حفظ البيانات بنجاح" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات: " + ex.Message });
            }
        }

        public class OfferItemViewModel
        {

            public decimal? OfferNo { get; set; }
            public string Barcode { get; set; }
            public string ItemName { get; set; }
            public decimal? ItemSalePrice { get; set; }
            public decimal? ItemOfferPrice { get; set; }
            public decimal? ItemMceCost { get; set; }
            public decimal? ItemCompanyCost { get; set; }
            public string AgrmntNo { get; set; }
            public long ItemNo { get; set; } // تأكد من أن ItemNo هنا هو long
            public int OfferQty { get; set; }
            public decimal? OfferFreeQty { get; set; }
            public decimal? OfferFreePrice { get; set; }
            public string OfferFreeItems { get; set; }
        }

        public class OfferDataWrapper
        {
            public Offer Offerss { get; set; }
            public List<OfferItemViewModel> Items { get; set; }
            public List<string> MarketIds { get; set; }
            public decimal? OfferNo { get; set; }
            public string Barcode { get; set; }
            public string ItemName { get; set; }
            public decimal? ItemSalePrice { get; set; }
            public decimal? ItemOfferPrice { get; set; }
            public decimal? ItemMceCost { get; set; }
            public decimal? ItemCompanyCost { get; set; }
            public string AgrmntNo { get; set; }
            public Int64 AgrmntCompCode { get; set; }
            public long ItemNo { get; set; }
            public int OfferQty { get; set; } // تعريف الخاصية OfferQty

        }

        // دالة لجلب البيانات بناءً على الباركود ورقم الشركة
        public JsonResult GetData(string Barcode, Int64 CompNo, string agrmntNo)
        {
            if (!string.IsNullOrEmpty(Barcode) && Barcode.Length >= 8)
            {
                // الحصول على رقم الاتفاقية المتعلق بالمادة الأولى المدخلة
                var _AggNo = _context.CommdivViews
                                     .Where(m => m.Barcode == Barcode || m.ItemCode == Barcode)
                                     .Select(d => d.AgrmntNo)
                                     .FirstOrDefault();

                //if (!string.IsNullOrEmpty(agrmntNo) && !string.Equals(agrmntNo.Trim(), _AggNo?.Trim(), StringComparison.OrdinalIgnoreCase))
                //{
                //    _AggNo = null;
                //}


                // الحصول على رقم الاتفاقية المتعلق بالشركة
                if (CompNo == 0)
                {
                    CompNo = _context.CommdivViews
                                     .Where(m => m.Barcode == Barcode || m.ItemCode == Barcode)
                                     .Select(d => d.AgrmntCompCode)
                                     .FirstOrDefault();
                }

                // التأكد مما إذا كان رقم المادة الأولى ينتمي إلى نفس الاتفاقية التي تم الحصول عليها من المادة الأولى ومن الشركة
                var _itemData = _context.CommdivViews
                                        .Where(m => (m.Barcode == Barcode || m.ItemCode == Barcode) && m.AgrmntNo == _AggNo && m.AgrmntCompCode == CompNo)
                                        .Select(o => new
                                        {
                                            o.FullName,
                                            o.ItemCode,
                                            o.ItemSalesPrice,
                                            o.Barcode,
                                            o.CompName,
                                            o.AgrmntCompCode,
                                            o.AgrmntNo,
                                        })
                                        .ToList();

                if (_itemData.Any())
                {
                    return new JsonResult(new { success = true, data = _itemData });
                }
                else
                {
                    return new JsonResult(new { success = false, message = "هذه المادة ليست من ضمن الاتفاقية." });
                }
            }
            else
            {
                return new JsonResult(new { success = false, message = "رقم المادة المدخل غير صالح." });
            }
        }
    }
}
