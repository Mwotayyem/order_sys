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
using Microsoft.AspNetCore.Http;
using MCE_Electronic_Orders.Auth;

using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class ItemsMarketsController : Controller
    {
        CookieOptions co = new CookieOptions();
        public string idmarket;
        private readonly IConfiguration _configuration;
        private readonly ModelContext _context;
        List<ItemsMarket> marketitem = new List<ItemsMarket>();
        OracleDataReader dr;
        public List<SelectListItem> _market1 { get; set; }
        long Max;
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();
        public ItemsMarketsController(ModelContext context, AppIdentityDbContext iden, IConfiguration configuration)
        {
            _contextUsers = iden;
            _context = context;
            _configuration = configuration;
        }

        // GET: ItemsMarkets
        public async Task<IActionResult> Index()
        {
            return View(await _context.ItemsMarkets.ToListAsync());
        }

        // GET: ItemsMarkets/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var itemsMarket = await _context.ItemsMarkets
                .FirstOrDefaultAsync(m => m.Ag_no == id);
            if (itemsMarket == null)
            {
                return NotFound();
            }

            return View(itemsMarket);
        }

        // GET: ItemsMarkets/Create
        public IActionResult Create(string id, ItemMarketSelect MHD, ItemsMarket Item/*, int CValue, int CCode*/)
        {
           
                
                //HttpContext.Session.SetString("hazem", id);
                //fetchdata(id);
                string key = "iditem";
                var iditem = Request.Cookies[key];
                if (iditem is null)
                {
                return View(Get_Header_Detailss(id, Item));
            }

            else
            {
                return View(Get_Header_Detailss(iditem, Item));
            }
            
            
            //return View(Item);

        }

        // POST: ItemsMarkets/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MarketId,ItemsId")] ItemsMarket itemsMarket)
        {
            if (ModelState.IsValid)
            {
                _context.Add(itemsMarket);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(itemsMarket);
        }

        // GET: ItemsMarkets/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var itemsMarket = await _context.ItemsMarkets.FindAsync(id);
            if (itemsMarket == null)
            {
                return NotFound();
            }
            return View(itemsMarket);
        }
        public ItemMarketSelect Get_Header_Detailss(string id, ItemsMarket items)
        {
            var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");
           
       

            if (marketitem.Count > 0)
            {
                marketitem.Clear();
            }
            try
            {
                {
                    //OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                    //OracleConnection constr = new OracleConnection("Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=192.168.30.15)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=mce)));Persist Security Info=True;User Id=commdiv;Password=commdivpass;");

                    OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                    using (constr)
                    {
                        OracleCommand cmd = new OracleCommand();

                        constr.Open();
                        cmd.Connection = constr;
                        string str = "select MARKET_NAME,ITEMS_MARKET.MARKET_ID,ITEMS_ID from ITEMS_MARKET ,MARKETS" +
                                            " where ITEMS_MARKET.MARKET_ID = MARKETS.MARKET_ID and ITEMS_ID ='" + id + "'";
                        cmd.CommandText = str;
                        cmd.CommandType = CommandType.Text;
                        OracleDataAdapter adp = new OracleDataAdapter(cmd);
                        DataTable td = new DataTable();
                        adp.Fill(td);
                        var count = td.Rows.Count;

                        dr = cmd.ExecuteReader();
                        if (count!=0)
                        {

                       
                        while (dr.Read())
                        {
                            marketitem.Add(new ItemsMarket()
                            {
                                MarketId = decimal.Parse(dr["MARKET_ID"].ToString()),
                                MarketName = dr["MARKET_NAME"].ToString(),
                                Ag_no = dr["ITEMS_ID"].ToString()
                            });

                        }
                        }
                        else
                        {
                            marketitem.Add(new ItemsMarket()
                            {
                                MarketId = 0,
                                MarketName = "لا يوجد اسواق",
                                Ag_no = id
                            });
                        }

                        constr.Close();


                        //return Json(new { success = true, message = "تم إنهاء الطلب بنجاح." });

                    }
                    //ordersFinMaster.VoucherStatus = 1;
                    //_context.Update(ordersFinMaster);
                    //await _context.SaveChangesAsync();
                }
            }
            catch (Exception)
            {

                throw;
            }




            var model = new ItemMarketSelect()
            {
                item_Collection = marketitem
                //item_Collection = _context.ItemsMarkets.Where(c => c.ItemsId == id).ToList(),
                //ElD_HDmarket = query.AsEnumerable(),
                //Market_Collection = _context.OrdersMarkets.ToList(),

            };
            return (model);

        }



        private void fetchdata(string id)
        {

            try
            {
                {
                    //OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                    //OracleConnection constr = new OracleConnection("Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=192.168.30.15)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=mce)));Persist Security Info=True;User Id=commdiv;Password=commdivpass;");

                    OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                    using (constr)
                    {
                        OracleCommand cmd = new OracleCommand();

                        constr.Open();
                        cmd.Connection = constr;
                        cmd.CommandText = "select MARKET_NAME,ITEMS_MARKET.MARKET_ID,ITEMS_ID from ITEMS_MARKET ,MARKETS" +
                                            " where ITEMS_MARKET.MARKET_ID = MARKETS.MARKET_ID ITEMS_ID ='" + id + "'";
                        cmd.CommandType = CommandType.Text;


                        dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            marketitem.Add(new ItemsMarket()
                            {
                                MarketId = decimal.Parse(dr["MARKET_ID"].ToString()),
                                MarketName = dr["MARKET_NAME"].ToString(),
                                Ag_no = dr["ITEMS_ID"].ToString()
                            });

                        }

                        constr.Close();


                        //return Json(new { success = true, message = "تم إنهاء الطلب بنجاح." });

                    }
                    //ordersFinMaster.VoucherStatus = 1;
                    //_context.Update(ordersFinMaster);
                    //await _context.SaveChangesAsync();
                }
            }
            catch (Exception)
            {

                throw;
            }
        }



        public async Task<IActionResult> Delete(string itemsId, decimal marketId)
        {
            try
            {
                string key = "iditem";
                string value = itemsId;
                Response.Cookies.Append(key, value, co);
                var itemsMarket = await _context.ItemsMarkets
                    .FirstOrDefaultAsync(m => m.Ag_no == itemsId && m.MarketId == marketId);

                if (itemsMarket == null)
                {
                    return NotFound();
                }

                _context.ItemsMarkets.Remove(itemsMarket);
                await _context.SaveChangesAsync();
                //return View();
                //return View(itemsMarket);
                return RedirectToAction("Create", "ItemsMarkets", itemsId, marketId.ToString());
            }
            catch (Exception)
            {
                // معالجة الأخطاء هنا
                throw;
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MarketId,ItemsId")] ItemsMarket itemsMarket)
        {
            if (id != itemsMarket.Ag_no)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(itemsMarket);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ItemsMarketExists(itemsMarket.Ag_no))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(itemsMarket);
        }

        private bool ItemsMarketExists(string id)
        {
            return _context.ItemsMarkets.Any(e => e.Ag_no  == id);
        }
        //public ItemsMarket Get_Header_Detailss(ItemsMarket Item)
        //{

        //    var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
        //    ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");


        //    var model = new ItemsMarket()
        //    {

        //    };
        //    return (model);


        //}
        [HttpPost]
        //public IActionResult AddMarkets(ItemsMarket market, ItemMarketSelect model, Item item)
        //{
        //    try
        //    {
        //        _market1 = (from OrdersMarkets in _context.OrdersMarkets
        //                    select new SelectListItem
        //                    {
        //                        Text = OrdersMarkets.MarketName,
        //                        Value = OrdersMarkets.StoreCode.ToString()
        //                    }).ToList();
        //        _market1 = _market1.OrderBy(v => v.Text).Distinct().ToList();
        //        string[] MarketId = Request.Form["lstMarkets"].ToString().Split(",");

        //        foreach (string id in MarketId)
        //        {
        //            if (!string.IsNullOrEmpty(id))
        //            {
        //                string name = _market1.FirstOrDefault(x => x.Value == id)?.Text;
        //                var newItemsMarket = new ItemsMarket()
        //                {
        //                    MarketId = long.Parse(id),
        //                    ItemsId = model.ItemsId
        //                };
        //                _context.ItemsMarkets.Add(newItemsMarket);
        //                _context.SaveChanges();

        //                return RedirectToAction("Create", newItemsMarket);
        //            }
        //        }

        //        // يجب وضع عبارة الـ return هنا خارج الحلقة لضمان إرجاع قيمة في حالة عدم تنفيذ الحلقة
        //        return RedirectToAction("Create", new ItemsMarket());
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });
        //    }
        //}

        [HttpPost]
      public IActionResult SaveSelectedMarkets(string itemsId, List<decimal> selectedMarkets)
        {
            try
            {
                // قم بتحديث الموديل أو القاعدة بالأسواق المحددة
                //var itemsMarket = _context.ItemsMarkets.FirstOrDefault(x => x.ItemsId == itemsId);

               
                    // حذف الأسواق القديمة إن وجدت
                  

                    // إضافة الأسواق الجديدة
                    foreach (var marketId in selectedMarkets)
                    {
                        var marketIdLong = Convert.ToInt64(marketId);
                        var orderMarket = new ItemsMarket
                        {
                            Ag_no = itemsId,
                            MarketId = marketIdLong
                        };

                        _context.ItemsMarkets.Add(orderMarket);
                    }

                    // حفظ التغييرات
                    _context.SaveChanges();

                    return Json(new { success = true, message = "تم حفظ الأسواق بنجاح." });
                

                return Json(new { success = false, message = "لم يتم العثور على المادة." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"حدث خطأ: {ex.Message}" });
            }
        }

    }
}


