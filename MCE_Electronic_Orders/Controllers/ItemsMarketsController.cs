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

namespace MCE_Electronic_Orders.Controllers
{
    public class ItemsMarketsController : Controller
    {
        public string idmarket;
        private readonly IConfiguration _configuration;
        private readonly ModelContext _context;
        List<ItemsMarket> marketitem = new List<ItemsMarket>();
        OracleDataReader dr;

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
                .FirstOrDefaultAsync(m => m.ItemsId == id);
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
            return View(Get_Header_Detailss(id));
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
        public ItemMarketSelect Get_Header_Detailss(string id)
        {

            //var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            //ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");


            //List<ItemsMarket> query= (from d in _context.ItemsMarkets
            //                              join h in _context.OrdersMarkets on d.MarketId equals h.StoreCode
            //                              where d.ItemsId == id
            //                              select d).Distinct().ToList();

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
                        string str= "select MARKET_NAME,ITEMS_MARKET.MARKET_ID,ITEMS_ID from ITEMS_MARKET ,MARKETS" +
                                            " where ITEMS_MARKET.MARKET_ID = MARKETS.MARKET_ID and ITEMS_ID ='" + id + "'";
                        cmd.CommandText = str; 
                        cmd.CommandType = CommandType.Text;


                        dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            marketitem.Add(new ItemsMarket()
                            {
                                MarketId = decimal.Parse(dr["MARKET_ID"].ToString()),
                                MarketName = dr["MARKET_NAME"].ToString(),
                                ItemsId = dr["ITEMS_ID"].ToString()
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
            catch (Exception )
            {

                throw;
            }




            var model = new ItemMarketSelect()
            {
               item_Collection= marketitem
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
                                ItemsId = dr["ITEMS_ID"].ToString()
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
                var itemsMarket = await _context.ItemsMarkets
                    .FirstOrDefaultAsync(m => m.ItemsId == itemsId && m.MarketId == marketId);

                if (itemsMarket == null)
                {
                    return NotFound();
                }

                _context.ItemsMarkets.Remove(itemsMarket);
                await _context.SaveChangesAsync();
                //return View();
                //return View(itemsMarket);
                return RedirectToAction("Create", "Items");
            }
            catch (Exception)
            {
                // معالجة الأخطاء هنا
                throw;
            }
        }





        //public async Task<IActionResult> Delete(int id)
        //{
        //    try
        //    {
        //        {
        //            //OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
        //            //OracleConnection constr = new OracleConnection("Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=192.168.30.15)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=mce)));Persist Security Info=True;User Id=commdiv;Password=commdivpass;");

        //            OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
        //            using (constr)
        //            {
        //                OracleCommand cmd = new OracleCommand();

        //                constr.Open();
        //                cmd.Connection = constr;
        //                string str = "delete from ITEMS_MARKET where ITEMS_ID='" + id + "'";
        //                cmd.CommandText = str;
        //                cmd.CommandType = CommandType.Text;


        //                cmd.ExecuteNonQuery();


        //            }

        //            constr.Close();
        //            _context.SaveChanges();

        //            //return Json(new { success = true, message = "تم إنهاء الطلب بنجاح." });
        //            return View();


        //            //return Json(new { success = true, message = "تم إنهاء الطلب بنجاح." });

        //        }
        //        //ordersFinMaster.VoucherStatus = 1;
        //        //_context.Update(ordersFinMaster);
        //        //await _context.SaveChangesAsync();

        //    }
        //    catch (Exception)
        //    {

        //        throw;
        //    }


        //    return View();
        //}

        //POST: ItemsMarkets/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MarketId,ItemsId")] ItemsMarket itemsMarket)
        {
            if (id != itemsMarket.ItemsId)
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
                    if (!ItemsMarketExists(itemsMarket.ItemsId))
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
            return _context.ItemsMarkets.Any(e => e.ItemsId == id);
        }
    }
}
