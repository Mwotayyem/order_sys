using System.Linq.Dynamic.Core;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using Microsoft.Extensions.Configuration;
using System.Data.SqlClient;
using MCE_Electronic_Orders.ViewModels;


namespace MCE_Electronic_Orders.Controllers
{
    public class OffersController : Controller
    {
        private readonly IConfiguration _configuration;

        List<senter> marketitem = new List<senter>();
        List<senter> marketitem1 = new List<senter>();

        long Max;
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();
        private readonly ModelContext _context;
        public OffersController(ModelContext context, AppIdentityDbContext iden, IConfiguration configuration)
        {

            _contextUsers = iden;
            _context = context;
            _configuration = configuration;
        }


        public IActionResult Search()
        {
            var model = new OfferSearchViewModel();
            ViewBag.OfferCodes = GetOfferCodes();
            return View(model);
        }
        [HttpGet]
        public IActionResult Enquiry_Offers()
        {
            return View(new OfferSearchViewModel());
        }

        [HttpPost]
        public IActionResult Enquiry_Offers(OfferSearchViewModel model)
        {
            if (ModelState.IsValid)
            {
                var query = _context.Offers.AsQueryable();

                // التحقق من وجود قيمة لرقم العرض
                if (model.OfferNo.HasValue)
                {
                    query = query.Where(o => o.OfferNo == model.OfferNo);
                }

                // التحقق من وجود قيمة لسنة العرض
                if (model.OfferYear.HasValue)
                {
                    query = query.Where(o => o.OfferYear == model.OfferYear);
                }

                // إجراء البحث والحصول على النتائج
                var offer = query.FirstOrDefault();

                // إذا تم العثور على العرض، قم بتعيين البيانات للنموذج
                if (offer != null)
                {
                    // تعيين القيم إذا كانت فارغة فقط
                    if (model.OfferNo == null)
                    {
                        model.OfferNo = offer.OfferNo;
                    }
                    if (model.OfferYear == null)
                    {
                        model.OfferYear = offer.OfferYear;
                    }

                    model.OfferDesc = offer.OfferDesc;
                    model.OfferStartDate = offer.OfferStartDate;
                    model.OfferEndDate = offer.OfferEndDate;
                    model.OfferCode = offer.OfferCode;

                    // استخدام TempData لتخزين القيم المدخلة
                    TempData["OfferNo"] = model.OfferNo;
                    TempData["OfferYear"] = model.OfferYear;
                }
            }
            else
            {
                // إعادة تعيين القيم من TempData إذا كان هناك أي خطأ في النموذج
                if (TempData.ContainsKey("OfferNo"))
                {
                    model.OfferNo = (decimal)TempData["OfferNo"];
                }
                if (TempData.ContainsKey("OfferYear"))
                {
                    model.OfferYear = (decimal)TempData["OfferYear"];
                }
            }
            return View(model);
        }

        public ItemMarketSelect GetData3(string OFFERNO, string OFFYEAR)
        {

            int marketall = 0;
            int marketconnl = 0;
            int marketdiscon = 0;
            List<senter> marketitem = new List<senter>();
            try
            {

                DataTable dt = new DataTable();

                using (OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    OracleCommand cmd = new OracleCommand();
                    constr.Open();
                    cmd.Connection = constr;
                    cmd.CommandText = "select IP_ADDRESS, MARKET_NAME from MARKETS  where MARKETS.MARKET_ID < 800 ";

                    cmd.CommandType = CommandType.Text;
                    OracleDataAdapter adp = new OracleDataAdapter(cmd);
                    adp.Fill(dt);
                    constr.Close();
                    marketall = dt.Rows.Count;
                }

                foreach (DataRow row in dt.Rows)
                {
                    string ssss = row["IP_ADDRESS"].ToString();
                    string ssss1 = "192.168.30.15";
                    using (OracleConnection constr1 = new OracleConnection("Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=" + ssss + ")(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=mce)));Persist Security Info=True;User Id=orion;Password=orion;"))
                    {
                        OracleCommand cmd1 = new OracleCommand();
                        cmd1.CommandType = CommandType.Text;
                        //decimal? itemSalePriceDecimal;



                        cmd1.CommandText = "select count(OFF_SERIAL) as OFF_NO12 from IN_ITEMS_OFFERS where OFF_SERIAL =" + OFFERNO + " and OFF_YEAR=" + OFFYEAR;



                        cmd1.Connection = constr1;

                        try
                        {
                            cmd1.CommandTimeout = 10;

                            constr1.Open();
                            using (OracleDataReader dr1 = cmd1.ExecuteReader())
                            {
                                marketconnl = marketconnl + 1;
                                while (dr1.Read())
                                {
                                    string ss = "متصل";
                                    marketitem.Add(new senter()
                                    {
                                        ItemCode = dr1["OFF_NO12"].ToString(),
                                        ItemDesce = row["MARKET_NAME"].ToString(),
                                        ShortName = ss



                                    });
                                }
                                if (!dr1.HasRows)
                                {
                                    string ss = "متصل";
                                    marketitem.Add(new senter()
                                    {
                                        ItemCode = dr1["OFF_NO12"].ToString(),
                                        ItemDesce = row["MARKET_NAME"].ToString(),
                                        ShortName = ss



                                    });
                                }
                            }
                            constr1.Close();
                        }
                        catch (Exception ex)
                        {
                            string ms = ex.Message;

                            using (OracleConnection connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                            {
                                OracleCommand cmd = new OracleCommand();
                                string strinsert1 = "insert into TRANSERROR (DESCMSG) values ('" + ms + "')";

                                connection.Open();
                                cmd.Connection = connection;
                                cmd.CommandType = CommandType.Text;
                                cmd.CommandText = strinsert1;
                                cmd.ExecuteNonQuery();
                                connection.Close();
                                connection.Dispose();
                            }

                            string ss = "غير متصل";
                            marketdiscon = marketdiscon + 1;
                            marketitem.Add(new senter()
                            {
                                ItemCode = "0",
                                ItemDesce = row["MARKET_NAME"].ToString(),
                                ShortName = ss,
                                ItemPriceType = 0,
                                ItemSalePrice = 0


                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // يمكنك إضافة معالجة خطأ هنا
            }

            var model = new ItemMarketSelect()
            {
                item_Collection4 = marketitem
            };

            ViewData["MarketAllCount"] = marketall;
            ViewData["MarketConnectedCount"] = marketconnl;
            ViewData["MarketDisconnectedCount"] = marketdiscon;


            return (model);
        }

        [HttpGet]

        [HttpGet]
        public IActionResult GetOffersData()
        {
            var draw = HttpContext.Request.Query["draw"].FirstOrDefault();
            var start = HttpContext.Request.Query["start"].FirstOrDefault();
            var length = HttpContext.Request.Query["length"].FirstOrDefault();
            var searchValue = HttpContext.Request.Query["search[value]"].FirstOrDefault();
            var sortColumn = HttpContext.Request.Query["columns[" + HttpContext.Request.Query["order[0][column]"].FirstOrDefault() + "][data]"].FirstOrDefault();
            var sortColumnDirection = HttpContext.Request.Query["order[0][dir]"].FirstOrDefault();

            int pageSize = length != null ? Convert.ToInt32(length) : 0;
            int skip = start != null ? Convert.ToInt32(start) : 0;
            int recordsTotal = 0;

            var offerNoFilter = HttpContext.Request.Query["HiddenOfferNo"].FirstOrDefault();
            var offerYearFilter = HttpContext.Request.Query["HiddenOfferYear"].FirstOrDefault();

            var offersData = (from offer in _context.Offers
                              select new
                              {
                                  offer.OfferNo,
                                  offer.OfferYear,
                                  offer.OfferDesc,
                                  offer.OfferStartDate,
                                  offer.OfferEndDate,
                                  OfferDescription = _context.OrdersLookupTables
                                      .Where(l => l.Type == 15 && l.Code == offer.OfferCode)
                                      .Select(l => l.Descertion)
                                      .FirstOrDefault()
                              });

            // Search
            if (!string.IsNullOrEmpty(searchValue))
            {
                offersData = offersData.Where(m => m.OfferDesc.Contains(searchValue) || m.OfferDescription.Contains(searchValue));
            }

            // Filter based on form input
            if (!string.IsNullOrEmpty(offerNoFilter))
            {
                decimal offerNo = Convert.ToDecimal(offerNoFilter);
                offersData = offersData.Where(o => o.OfferNo == offerNo);
            }
            if (!string.IsNullOrEmpty(offerYearFilter))
            {
                decimal offerYear = Convert.ToDecimal(offerYearFilter);
                offersData = offersData.Where(o => o.OfferYear == offerYear);
            }

            // Sorting
            if (!(string.IsNullOrEmpty(sortColumn) && string.IsNullOrEmpty(sortColumnDirection)))
            {
                offersData = offersData.OrderBy(sortColumn + " " + sortColumnDirection);
            }

            recordsTotal = offersData.Count();
            var data = offersData.Skip(skip).Take(pageSize).ToList();

            var jsonData = new { draw = draw, recordsFiltered = recordsTotal, recordsTotal = recordsTotal, data = data };
            return Ok(jsonData);
        }





        [HttpPost]
        public IActionResult Search(OfferSearchViewModel model)
        {
            if (ModelState.IsValid)
            {
                var query = _context.Offers.AsQueryable();

                if (model.OfferNo.HasValue)
                {
                    query = query.Where(o => o.OfferNo == model.OfferNo);
                }

                if (model.OfferStartDate.HasValue)
                {
                    query = query.Where(o => o.OfferStartDate >= model.OfferStartDate);
                }

                if (model.OfferEndDate.HasValue)
                {
                    query = query.Where(o => o.OfferEndDate <= model.OfferEndDate);
                }

                if (model.OfferCode.HasValue)
                {
                    query = query.Where(o => o.OfferCode == model.OfferCode);
                }

                if (model.OfferYear.HasValue)
                {
                    query = query.Where(o => o.OfferYear == model.OfferYear);
                }

                var offers = query.ToList();

                model.Offers = offers.Select(o => new OfferViewModel
                {
                    OfferNo = o.OfferNo,
                    OfferDesc = o.OfferDesc,
                    OfferStartDate = o.OfferStartDate,
                    OfferEndDate = o.OfferEndDate,
                    OfferCode = o.OfferCode,
                    OfferDescription = _context.OrdersLookupTables
                                               .Where(l => l.Type == 15 && l.Code == o.OfferCode)
                                               .Select(l => l.Descertion)
                                               .FirstOrDefault(),
                    OfferYear = o.OfferYear
                }).ToList();

                ViewBag.OfferCodes = GetOfferCodes();
            }
            return View(model);
        }

        [HttpGet]
        public IActionResult GetOfferItems(decimal offerNo, decimal offerYear)
        {
            var offerItems = _context.OfferItems
                                     .Where(oi => oi.OfferNo == offerNo && oi.OfferYear == offerYear)
                                     .ToList();

            var itemCodes = offerItems.Select(oi => oi.ItemCode).ToList();
            var items = _context.Items
                                .Where(i => itemCodes.Contains(i.ItemCode))
                                .ToDictionary(i => i.ItemCode, i => i.FullName);

            foreach (var offerItem in offerItems)
            {
                if (items.ContainsKey(offerItem.ItemCode))
                {
                    offerItem.ItemFullName = items[offerItem.ItemCode];
                }
            }

            return View("OfferItems", offerItems);
        }

        [HttpGet]
        public IActionResult GetOfferMarkets(decimal offerNo, decimal offerYear)
        {
            var offerMarkets = _context.OfferMarkets
                                       .Where(om => om.OfferNo == offerNo && om.OfferYear == offerYear)
                                       .ToList();

            var marketNos = offerMarkets.Select(om => om.MarketNo).ToList();
            var markets = _context.MarketCodes
                                  .Where(mc => marketNos.Contains(mc.CMarketInStore))
                                  .ToDictionary(mc => mc.CMarketInStore, mc => mc.CDesc);

            foreach (var offerMarket in offerMarkets)
            {
                offerMarket.MarketName = markets.ContainsKey(offerMarket.MarketNo) ? markets[offerMarket.MarketNo] : "N/A";
            }

            return View("OfferMarkets", offerMarkets);
        }

        private List<SelectListItem> GetOfferCodes()
        {
            return _context.OrdersLookupTables
                           .Where(l => l.Type == 15)
                           .Select(l => new SelectListItem
                           {
                               Value = l.Code.ToString(),
                               Text = l.Descertion
                           }).ToList();
        }
    }
}