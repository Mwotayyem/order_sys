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

namespace MCE_Electronic_Orders.Controllers
{
    public class ItemsController : Controller
    {
        //List<ItemActive> ItemActive1 = new List<ItemActive>();
        private readonly IConfiguration _configuration;
        private readonly ModelContext _context;
        

       
        long Max;
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();
        public ItemsController(ModelContext context, AppIdentityDbContext iden, IConfiguration configuration)
        {

            _contextUsers = iden;
            _context = context;
            _configuration = configuration;
        }

        public List<SelectListItem> _market1 { get; set; }
       
        // GET: Items
        public async Task<IActionResult> Index()
        {
            return View(await _context.Items.ToListAsync());

        }

        // GET: Items/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var item = await _context.Items
                .FirstOrDefaultAsync(m => m.ItemCode == id);
            if (item == null)
            {
                return NotFound();
            }

            return View(item);
        }

        //public void fitchdata()
        //{
           
        //    if (ItemActive1.Count > 0)
        //    {
        //        ItemActive1.Clear();
        //    }
        //    try
        //    {
        //        OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
        //        OracleConnection constr1= new OracleConnection("Data Source = (DESCRIPTION = (ADDRESS = (PROTOCOL = TCP)(HOST = 192.168.30.15)(PORT = 1521))(CONNECT_DATA = (SERVICE_NAME = mce))); Persist Security Info = True; User Id = commdiv; Password = commdivpass;");
        //        using (constr1)
        //        {
        //            OracleCommand cmd = new OracleCommand();
        //            constr.Open();
        //            cmd.Connection = constr;
        //            cmd.CommandText = "select ITEM_CODE ,FULL_NAME from ITEMS where ITEMSSTATUS =0";
        //            cmd.CommandType = CommandType.Text;
                   
        //            OracleDataReader dr;
        //             dr = cmd.ExecuteReader();
        //            while (dr.Read())
        //            {
        //                ItemActive1.Add(new ItemActive()
        //                {
        //                    ItemCode = dr["ITEM_CODE"].ToString()
        //                   ,
        //                    FULL_NAME = dr["FULL_NAME"].ToString()
        //                });
        //                }
        //            constr.Close();
                   
        //        }
        //    }
        //    catch (Exception ex)
        //    {

        //        //return Json(1);

        //    }

        //}

        // GET: Items/Create
            public IActionResult Create(senter MHD,  Item Item, int CValue, int CCode)
        {
            //Item _Item21 = new Item();


            // _Item21 = _context.Items.Where(i => i.Itmsstatus == 0).ToList();



            ////fitchdata();
            var model = Get_Header_Detailss(Item, MHD, CValue, CCode);
            //////     List<Item> Items = new List<Item>();
            ////////// استرجاع جميع المواد حيث Itmsstatus يكون 0
            //model.Items = _context.Items.Where(i => i.Itmsstatus == 0).ToList();
            return View(Get_Header_Detailss(Item, MHD, CValue, CCode));
            //return View(Items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create()
        {
            return View();
        }

        // GET: Items/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var item = await _context.Items.FindAsync(id);
            if (item == null)
            {
                return NotFound();
            }
            return View(item);
        }

        // POST: Items/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("ItemCode,MainGroup,SubGroup,Group1,Group2,Group3,BrandCode,FalvorCode,VolumeCode,VolumeCapicity,PackCode,FullName,ShortName,PurchaseUnit,IssueUnit,ItemDesce,Status,ItemSrlCode,CountryCode,OfferCheck,ItemMaxSale,CheckInvest,AppItem,NewAppItem,RelatedBarcodes,Img")] Item item)
        {
            if (id != item.ItemCode)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(item);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ItemExists(item.ItemCode))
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
            return View(item);
        }

        // GET: Items/Delete/5
        //public async Task<IActionResult> Delete(string id)
        //{
        //    if (id == null)
        //    {
        //        return NotFound();
        //    }

        //    var item = await _context.Items
        //        .FirstOrDefaultAsync(m => m.ItemCode == id);
        //    if (item == null)
        //    {
        //        return NotFound();
        //    }

        //    return View(item);
        //}

        // POST: Items/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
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
                        OracleCommand cmd1 = new OracleCommand();
                        OracleCommand cmd2 = new OracleCommand();
                        OracleCommand cmd3 = new OracleCommand();
                        constr.Open();
                        cmd.Connection = constr;
                        cmd.CommandText = "delete from ITEMS_MARKET where ITEMS_ID='"+id+"'";
                        cmd.CommandType = CommandType.Text;

                        cmd1.Connection = constr;
                        cmd1.CommandText = "delete from ITEM_BARCODE where ITEM_CODE='" + id + "'";
                        cmd1.CommandType = CommandType.Text;

                        cmd2.Connection = constr;
                        cmd2.CommandText = "delete from ITEM_PRICE where ITEM_CODE='" + id + "'";
                        cmd2.CommandType = CommandType.Text;

                        cmd3.Connection = constr;
                        cmd3.CommandText = "delete from ITEMS where ITEM_CODE='" + id + "'";
                        cmd3.CommandType = CommandType.Text;
                        cmd.ExecuteNonQuery();
                        cmd1.ExecuteNonQuery();
                        cmd2.ExecuteNonQuery();
                        cmd3.ExecuteNonQuery();
                        constr.Close();
                        _context.SaveChanges();
                        TempData["Message"] = "تم حذف الضبط بنجاح";
                        //return Json(new { success = true, message = "تم إنهاء الطلب بنجاح." });
                        return RedirectToAction("Create");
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
            var elDstpOrderHd = await _context.Items.FindAsync(id);
            _context.Items.Remove(elDstpOrderHd);
            await _context.SaveChangesAsync();
            return RedirectToAction("Create");

           
            //return RedirectToAction("Create");

        }

        private bool ItemExists(string id)
        {
            return _context.Items.Any(e => e.ItemCode == id);
        }
        
        [HttpPost]
        public IActionResult SaveDataAction(senter model, Item Item, ItemPic ItemPic, ItemBarcode ItemBarcode)
        {
            try
            {
                //var storeRecycling = new StoreRecycling
                {
                    Item.ItemCode = model.ItemCode;
                    Item.MainGroup = model.MainGroup;
                    Item.SubGroup = model.SubGroup;
                    Item.Group1 = model.Group1;
                    Item.Group2 = model.Group2;
                    Item.Group3 = model.Group3;
                    Item.BrandCode = model.BrandCode;
                    Item.FalvorCode = model.FalvorCode;
                    Item.CountryCode = model.CountryCode;
                    Item.VolumeCapicity = model.VolumeCapicity;
                    Item.VolumeCode = model.VolumeCode;
                    Item.PackCode = model.PackCode;
                    Item.PurchaseUnit = model.PurchaseUnit;
                    Item.IssueUnit = model.IssueUnit;
                    Item.FullName = model.FullName;
                    Item.ShortName = model.ShortName;
                    
                    Item.ITEMSSTATUS = 0;

                };

                // قم بحفظ storeRecycling في قاعدة البيانات هنا

                _context.Items.Add(Item);
                _context.SaveChanges();

                //var ItemsMarket = new ItemsMarket();
                _market1 = (from OrdersMarkets in _context.OrdersMarkets
                            select new SelectListItem
                            {
                                Text = OrdersMarkets.MarketName,
                                Value = OrdersMarkets.StoreCode.ToString()
                            }).ToList();
                _market1 = _market1.OrderBy(v => v.Text).Distinct().ToList();
                string[] MarketId = Request.Form["lstMarkets"].ToString().Split(",");
                { 
                foreach (string id in MarketId)
                {
                        if (!string.IsNullOrEmpty(id))
                        {
                            string name = _market1.Where(x => x.Value == id).FirstOrDefault().Text;
                            var ItemsMarket = new ItemsMarket()
                            {
                                MarketId = long.Parse(id.ToString()),
                                ItemsId = model.ItemCode



                            };
                            _context.ItemsMarkets.Add(ItemsMarket);
                            _context.SaveChanges();

                          

                        }
                    }
                    var ItemBarcodee = new ItemBarcode()
                    {

                        Barcode = model.Barcode,
                        ItemCode = model.ItemCode,
                        BarcodeType = 2,
                        Status = 1
                    };
                    _context.ItemBarcodes.Add(ItemBarcodee);
                    _context.SaveChanges();
                    var Item_Price = new ItemPrice()
                    {

                        ItemSalePrice = model.ItemSalePrice,
                        ItemCode = model.ItemCode,
                        ItemBarcode = model.Barcode,
                        ItemPriceType = 1
                    };
                    _context.ItemPrices.Add(Item_Price);
                    _context.SaveChanges();

                    return RedirectToAction("Create", Item);
            }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });
            }
        }
        [HttpGet]
        public JsonResult GetGroup2ByGroup1(int group1Id)
        {
            var group2Items = _context.ItemGroup2s
                .Where(x => x.Group1 == group1Id)
                .Select(x => new { x.Group2, x.GroupDesc })
                .OrderBy(x => x.GroupDesc)
                .ToList();

            return Json(group2Items);
            //return Json(_context.ItemGroup2s.Where(x => x.Group1 == group1Id).ToList());
        }

        [HttpGet]
        public JsonResult GetGroup3ByGroup2(int group2Id)
        {
            var group3Items = _context.ItemGroup3s
                .Where(n => n.Group2 == group2Id)
                .Select(n => new { n.Group3, n.GroupDesc })
                .OrderBy(n => n.GroupDesc)
                .ToList();

            return Json(group3Items);
            //return Json(_context.ItemGroup2s.Where(x => x.Group1 == group1Id).ToList());
        }

        [HttpGet]
        public JsonResult GetsupGroupBymainGroup(int supg)
        {
            var group3Items = _context.ItemSubGroupCodes
                .Where(n => n.CMainGroup == supg)
                .Select(n => new { n.CCode, n.CDesc })
                .OrderBy(n => n.CDesc)
                .ToList();

            return Json(group3Items);
            //return Json(_context.ItemGroup2s.Where(x => x.Group1 == group1Id).ToList());
        }


        public JsonResult GetGroup2(int Group1)
        {



            return Json(_context.ItemGroup1s.Where(u => u.Group1 == Group1).ToList());




        }
        public senter Get_Header_Detailss( Item Item ,senter MHD, int CValue ,int CCode)
        {
            //var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            //ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");
            //model.Items = _context.Items.Where(i => i.Itmsstatus == 0).ToList();
            var _resulttypee = _context.ItemMainGroupCodes.Select(o => new { o.CDesc , o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.resulttypee = new SelectList(_resulttypee, "CCode", "CDesc");

            var _supgrop = _context.ItemSubGroupCodes.Select(o => new { o.CDesc , o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.supgrop = new SelectList(_supgrop, "CCode", "CDesc"); 
            
            var _Group1 = _context.ItemGroup1s.Select(o => new { o.GroupDesc, o.Group1 }).OrderBy(v => v.GroupDesc).Distinct();
            ViewBag.Group1 = new SelectList(_Group1, "Group1", "GroupDesc");
            var ass = _Group1;
            var _Group2 = _context.ItemGroup2s.Select(o => new { o.GroupDesc , o.Group2, o.Group1}).OrderBy(v => v.GroupDesc).Distinct();
            ViewBag.Group2 = new SelectList(_Group2, "Group2", "GroupDesc");

            var _Group3 = _context.ItemGroup3s.Select(o => new { o.GroupDesc , o.Group3 }).OrderBy(v => v.GroupDesc
            ).Distinct();
            ViewBag.Group3 = new SelectList(_Group3, "Group3", "GroupDesc");

              var _BrandCode = _context.ItemBrandCodes.Select(o => new { o.CDesc , o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.BrandCode = new SelectList(_BrandCode, "CCode", "CDesc");

              var _FalvorCode = _context.ItemFlavorCodes.Select(o => new { o.CDesc , o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.FalvorCode = new SelectList(_FalvorCode, "CCode", "CDesc");
            
            var _CountryCode = _context.ItemCountryCodes.Select(o => new { o.CDesc , o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.CountryCode = new SelectList(_CountryCode, "CCode", "CDesc");

             var _VolumeCode = _context.ItemVolumeCodes.Select(o => new { o.CDesc , o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.VolumeCode = new SelectList(_VolumeCode, "CCode", "CDesc");

            

             var _PackCode = _context.ItemPackCodes.Select(o => new { o.CDesc , o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.PackCode = new SelectList(_PackCode, "CCode", "CDesc");

            var _PurchaseUnit = _context.ItemMeasurementCodes.Select(o => new { o.CDesc, o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.PurchaseUnit = new SelectList(_PurchaseUnit, "CCode", "CDesc");

            var _IssueUnit = _context.ItemMeasurementCodes.Select(o => new { o.CDesc, o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.IssueUnit = new SelectList(_IssueUnit, "CCode", "CDesc");

            var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");










            var model = new senter()
            {
                item_Collection = _context.Items.Where(c => c.ITEMSSTATUS == 0).ToList()

            };
            return (model);

        }

        // GET: Items
        public async Task<IActionResult> Indexx()
        {
            // استرجاع جميع المواد حيث Itmsstatus يكون 0
            var items = await _context.Items
                .Where(i => i.ITEMSSTATUS == 0)
                .ToListAsync();

            return View(items);
        }

                public async Task<IActionResult> Delete(decimal? id, Int64 itemId, Item Item, senter MHD, int CValue, int CCode)
        {
            if (id == null)
            {
                return NotFound();
            }

            var elDstpOrderHd = await _context.Items.FirstOrDefaultAsync(m => m.ItemCode == id.ToString());



            if (elDstpOrderHd == null)
            {
                return NotFound();
            }

            return View(elDstpOrderHd);
        }
       
        

    }

}

