
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;

namespace MCE_Electronic_Orders.Controllers
{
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

        [HttpGet]
        public JsonResult GetItemsByAgreementAndOffer(string agrmntNo, int offerCode)
        {
            try
            {
                if (string.IsNullOrEmpty(agrmntNo) || !int.TryParse(offerCode.ToString(), out int parsedOfferCode))
                {
                    return Json(new { success = false, message = "مدخلات غير صحيحة" });
                }

                string itemPriceTypeCondition = offerCode == 3 ? "= 8" : "<> 8";

                // بناء الاستعلام باستخدام النصوص المدمجة
                string query = "SELECT  A.ITEM_CODE, " +
                               "GetitemDesc(A.ITEM_CODE) AS ItemName, " +
                               "B.ITEM_SALE_PRICE " +
                               "FROM COMMDIV.AGREEMENT_ITEMS A " +
                               "INNER JOIN COMMDIV.ITEM_PRICE B ON B.ITEM_CODE = A.ITEM_CODE " +
                               "WHERE A.AGRMNT_NO = :AgrmntNo " + // استخدم المعلمات المهيكلة لـ Oracle
                               "AND B.ITEM_PRICE_TYPE " + itemPriceTypeCondition;

                string connectionString = _configuration.GetConnectionString("DefaultConnection");

                using (var connection = new OracleConnection(connectionString))
                {
                    connection.Open();
                    using (var command = new OracleCommand(query, connection))
                    {
                        command.Parameters.Add(new OracleParameter("AgrmntNo", agrmntNo));

                        var reader = command.ExecuteReader();
                        var results = new List<object>();
                        while (reader.Read())
                        {
                            results.Add(new
                            {
                                ItemCode = reader["ITEM_CODE"].ToString(),
                                ItemName = reader["ItemName"].ToString(),
                                ItemSalePrice = reader["ITEM_SALE_PRICE"]
                            });
                        }

                        return Json(new { success = true, items = results });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }







        [HttpPost]
        public IActionResult SaveAllData([FromBody] OfferDataWrapper data, Offer Offerss, offers_mixed offer_mixed, int type, int code, int status)
        {
            long _Status;
            long orderNo = 0;


            try
            {

                if (ModelState.IsValid)
                {
                    try
                    {
                        {

                            orderNo = long.Parse(_context.Offers.Where(m => m.Status == status).Max(o => o.OfferNo).ToString());
                            if (orderNo != 0)
                            {
                                orderNo = long.Parse(_context.Offers.Max(o => o.OfferNo + 1).ToString());
                            }
                            var cc = _context.Offers.Select(o => new { o.Status, o.OfferNo }).Where(m => m.OfferNo == orderNo).SingleOrDefault();
                            if (cc is null)
                            {
                                _Status = -1;
                            }
                            else
                            {
                                _Status = long.Parse(cc.Status.ToString());
                            }
                        }
                    }

                    catch (Exception)
                    {
                        _Status = -1;
                    }
                }
                // حفظ بيانات العرض
                var offer = new Offer


                {
                    OfferNo = orderNo,
                    OfferDesc = data.Offerss.OfferDesc,
                    OfferCode = data.Offerss.OfferCode,
                    OfferTYPE = data.Offerss.OfferTYPE,
                    OfferStartDate = data.Offerss.OfferStartDate,
                    OfferEndDate = data.Offerss.OfferEndDate,
                    Status = 1,
                    OfferYear = 2024,
                    OfferCompany = data.Offerss.AgrmntCompCode,
                    OfferSpecialNote = 1

                };
                _context.Offers.Add(offer);
                _context.SaveChanges();

                // حفظ بيانات العناصر
                foreach (var item in data.Items)
                {
                    var offerItem = new OfferItem
                    {
                        OfferNo = orderNo,
                        ItemBarcode = item.Barcode,
                        ItemName = item.ItemName,
                        ItemCurrPrice = item.ItemSalePrice,
                        ItemOfferPrice = item.ItemOfferPrice,
                        ItemMceCost = item.ItemMceCost,
                        ItemCompanyCost = item.ItemCompanyCost,
                        Status = 1,
                        OfferYear = 2024,
                        AgrmntNo = item.AgrmntNo,
                        ItemCode = item.ItemNo.ToString(),
                        OfferQty = item.OfferQty,
                        OfferFreeQty = item.OfferFreeQty,
                        OfferFreeItems = item.OfferFreeItems,
                        OfferFreePrice = item.OfferFreePrice,
                        OfferType = data.Offerss.OfferTYPE
                    };
                    _context.OfferItems.Add(offerItem);
                }
                _context.SaveChanges();




                if (data.MarketIds != null)
                {
                    foreach (var id in data.MarketIds)
                    {
                        var market = _context.OrdersMarkets.FirstOrDefault(x => x.StoreCode.ToString() == id);
                        if (market != null)
                        {
                            var offerMarket = new OfferMarket
                            {
                                OfferNo = offer.OfferNo,
                                MarketNo = long.Parse(id),
                                Status = 0,
                                OfferYear = 2024
                            };
                            _context.OfferMarkets.Add(offerMarket);
                        }
                    }
                    _context.SaveChanges();
                }

                return Json(new { success = true, message = "تم حفظ البيانات بنجاح." });
            }


            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex);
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

                if (agrmntNo != null && agrmntNo != _AggNo.ToString())
                {
                    _AggNo = null;
                }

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
