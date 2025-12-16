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
using Microsoft.AspNetCore.Authorization;
using MCE_Electronic_Orders.Auth;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "enter_materials,attach_images,edit_prices,approve_prices,inquiry_market_materials,market_analysis,inquiry_materials,dispensed_quantities_report,coupons_inquiry,admin")]
    public class ItemsController : Controller
    {
        //List<ItemActive> ItemActive1 = new List<ItemActive>();
        private readonly IConfiguration _configuration;
        private readonly ModelContext _context;
        List<senter> marketitem = new List<senter>();
        List<senter> marketitem1 = new List<senter>();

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
        [Authorize(Roles = "edit_prices,admin")]
        public async Task<IActionResult> items_sales_new_price()
        {
            return View();

        }
        [Authorize(Roles = "inquiry_market_materials,admin")]
        public async Task<IActionResult> Enquiry()
        {


            return View();

        }
        public JsonResult GetData4(string Barcode, Int64 CompNo)

        {
            if (Barcode != null && Barcode.Length >= 8)
            {
                var _AggNo = _context.ItemPrices.Select(o => new { o.ItemCode, o.ItemPriceType, o.ItemSalePrice });
                var _Item = _context.Items.Select(o => new { o.FullName, o.ItemCode, o.ItemSalePrice, }).Where(m => m.ItemCode == Barcode);


                if (_Item.Count() > 0)
                {
                    return new JsonResult(_Item.ToList());
                }
                else
                {
                    return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);


                }
            }
            else
            {
                return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);

            }

        }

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

        [Authorize(Roles = "enter_materials,admin")]
        public IActionResult Create(senter MHD, Item Item, int CValue, int CCode)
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
                        cmd.CommandText = "delete from ITEMS_MARKET where ITEMS_ID='" + id + "'";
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
                        OracleTransaction transaction = null;

                        // بدء العملية الدفترية
                        transaction = constr.BeginTransaction();



                        cmd.ExecuteNonQuery();
                        cmd2.ExecuteNonQuery();
                        cmd1.ExecuteNonQuery();
                        cmd3.ExecuteNonQuery();


                        transaction.Commit();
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
            catch (Exception ex)
            {
                string ms = ex.InnerException.Message;

                try
                {
                    using (OracleConnection connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                    {
                        OracleCommand cmd = new OracleCommand();

                        string strinsert1;
                        // قم بتحديث قيمة ITEMSSTATUS إلى 2 بناءً على الرمز المرسل



                        strinsert1 = "insert into TRANSERROR (DESCMSG) values ('" + ms + "')";



                        connection.Open();
                        cmd.Connection = connection;

                        cmd.CommandType = CommandType.Text;
                        cmd.CommandText = strinsert1;


                        cmd.ExecuteNonQuery();

                        connection.Close();
                        connection.Dispose();

                        //    // بعد التحديث، قم بإرجاع استجابة ناجحة
                        //    return Ok(new { message = "تمت الموافقة على العنصر بنجاح." });
                        //}


                        /////////////
                        //_context.ItemPrices.Add(ItemPrice);
                        //_context.SaveChanges();

                        return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });
                    }
                }
                catch (Exception)
                {

                    return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });
                }
                return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });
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
            decimal purchaseprice= 0;
            decimal saletax = (decimal)model.ItemSaleTax / 100;

            saletax = 1 + saletax;
            decimal resul = (decimal)model.ItemSalePrice;
            decimal purchaseprice1 = ((decimal)(1.16) * (saletax));
            purchaseprice = resul * purchaseprice1;
            string formattedResult = purchaseprice.ToString("F3");
            decimal purchasepriceaqaba = (resul * (saletax));
            string formattedResultaqaba = purchasepriceaqaba.ToString("F3");

            try
            {
                //var storeRecycling = new StoreRecycling
                if (1 == 1)
                {
                    try
                    {
                        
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
                            Item.ItemMaxSale = model.ItemMaxSale;

                            
                            Item.ITEMSSTATUS = 0;

                        };

                        // قم بحفظ storeRecycling في قاعدة البيانات هنا

                        _context.Items.Add(Item);
                        _context.SaveChanges();

                        /////////////////////////save market item/////////////////////////
                        _market1 = (from OrdersMarkets in _context.OrdersMarkets
                                    select new SelectListItem
                                    {
                                        Text = OrdersMarkets.MarketName,
                                        Value = OrdersMarkets.StoreCode.ToString()
                                    }).ToList();
                        _market1 = _market1.OrderBy(v => v.Text).Distinct().ToList();
                        string[] MarketId = Request.Form["lstMarkets"].ToString().Split(",");

                        foreach (string id in MarketId)
                        {
                            if (!string.IsNullOrEmpty(id))
                            {
                                string name = _market1.Where(x => x.Value == id).FirstOrDefault().Text;
                                var ItemsMarket = new ItemsMarket()
                                {
                                    MarketId = long.Parse(id.ToString()),
                                    Ag_no = model.Ag_no



                                };
                                try
                                {
                                    _context.ItemsMarkets.Add(ItemsMarket);
                                    _context.SaveChanges();
                                }
                                catch (Exception ex)
                                {
                                   
                                   
                                }
                                



                            }
                        }

                        /////////////////////////save barcode item/////////////////////////
                        var ItemBarcodee = new ItemBarcode()
                        {

                            Barcode = model.Barcode,
                            ItemCode = model.ItemCode,
                            BarcodeType = 2,
                            Status = 1
                        };
                        _context.ItemBarcodes.Add(ItemBarcodee);
                        _context.SaveChanges();

                    }
                    catch (Exception ex)
                    {
                        string ms = ex.InnerException.Message;

                        try
                        {
                            using (OracleConnection connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                            {
                                OracleCommand cmd = new OracleCommand();

                                string strinsert1;
                                // قم بتحديث قيمة ITEMSSTATUS إلى 2 بناءً على الرمز المرسل



                                strinsert1 = "insert into TRANSERROR (DESCMSG) values ('" + ms + "')";



                                connection.Open();
                                cmd.Connection = connection;

                                cmd.CommandType = CommandType.Text;
                                cmd.CommandText = strinsert1;


                                cmd.ExecuteNonQuery();

                                connection.Close();
                                connection.Dispose();

                                //    // بعد التحديث، قم بإرجاع استجابة ناجحة
                                //    return Ok(new { message = "تمت الموافقة على العنصر بنجاح." });
                                //}


                                /////////////
                                //_context.ItemPrices.Add(ItemPrice);
                                //_context.SaveChanges();

                                return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });
                            }
                        }
                        catch (Exception)
                        {

                            return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });
                        }
                        return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });

                    }
                }



                

                //var ItemsMarket = new ItemsMarket();

                //var ItemPrice = new ItemPrice()
                //{

                //    ItemSalePrice = model.ItemSalePrice,
                //    ItemCode = model.ItemCode,
                //    ItemBarcode = model.Barcode,
                //    ItemPriceType = 1,
                //    ItemSaleTax = 16




                //};
                ///////////////
                using (OracleConnection connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    OracleCommand cmd = new OracleCommand();
                    OracleCommand cmd1 = new OracleCommand();

                    // قم بتحديث قيمة ITEMSSTATUS إلى 2 بناءً على الرمز المرسل
                    string strinsert;
                    string strinsert1;

                    if (1 == 1)
                    {

                        strinsert = "INSERT INTO COMMDIV.ITEM_PRICE (ITEM_CODE, ITEM_BARCODE, ITEM_PRICE_TYPE, ITEM_SALE_TAX,ITEM_SALE_PRICE,ITEM_PRICE_STATUS)" +
                      " VALUES('" + model.ItemCode + "','" + model.Barcode + "'," + 1 + "," + 16 + "," + formattedResult.ToString() + "," + 1 + ")";
                        strinsert1 = "INSERT INTO COMMDIV.ITEM_PRICE (ITEM_CODE, ITEM_BARCODE, ITEM_PRICE_TYPE, ITEM_SALE_TAX,ITEM_SALE_PRICE,ITEM_PRICE_STATUS)" +
                        " VALUES('" + model.ItemCode + "','" + model.Barcode + "'," + 8 + "," + 0 + "," + formattedResultaqaba.ToString() + "," + 1 + ")";
                    }
                    



                    connection.Open();
                    cmd.Connection = connection;

                    cmd.CommandType = CommandType.Text;
                    cmd.CommandText = strinsert;

                    cmd1.Connection = connection;

                    cmd1.CommandType = CommandType.Text;
                    cmd1.CommandText = strinsert1;

                    cmd.ExecuteNonQuery();
                    cmd1.ExecuteNonQuery();






                    connection.Close();
                    connection.Dispose();

                    //    // بعد التحديث، قم بإرجاع استجابة ناجحة
                    //    return Ok(new { message = "تمت الموافقة على العنصر بنجاح." });
                    //}


                    /////////////
                    //_context.ItemPrices.Add(ItemPrice);
                    //_context.SaveChanges();

                    return RedirectToAction("Create", Item);
                }

            }
            catch (Exception ex)
            {
                string ms = ex.InnerException.Message;

                try
                {
                    using (OracleConnection connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                    {
                        OracleCommand cmd = new OracleCommand();

                        string strinsert1;
                        // قم بتحديث قيمة ITEMSSTATUS إلى 2 بناءً على الرمز المرسل



                        strinsert1 = "insert into TRANSERROR (DESCMSG) values ('" + ms + "')";



                        connection.Open();
                        cmd.Connection = connection;

                        cmd.CommandType = CommandType.Text;
                        cmd.CommandText = strinsert1;


                        cmd.ExecuteNonQuery();

                        connection.Close();
                        connection.Dispose();

                        //    // بعد التحديث، قم بإرجاع استجابة ناجحة
                        //    return Ok(new { message = "تمت الموافقة على العنصر بنجاح." });
                        //}


                        /////////////
                        //_context.ItemPrices.Add(ItemPrice);
                        //_context.SaveChanges();

                        return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });
                    }
                }
                catch (Exception)
                {

                    return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });
                }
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
        public senter Get_Header_Detailss(Item Item, senter MHD, int CValue, int CCode)
        {
            //var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            //ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");
            //model.Items = _context.Items.Where(i => i.Itmsstatus == 0).ToList();
            var _resulttypee = _context.ItemMainGroupCodes.Select(o => new { o.CDesc, o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.resulttypee = new SelectList(_resulttypee, "CCode", "CDesc");

            var _supgrop = _context.ItemSubGroupCodes.Select(o => new { o.CDesc, o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.supgrop = new SelectList(_supgrop, "CCode", "CDesc");

            var _Group1 = _context.ItemGroup1s.Select(o => new { o.GroupDesc, o.Group1 }).OrderBy(v => v.GroupDesc).Distinct();
            ViewBag.Group1 = new SelectList(_Group1, "Group1", "GroupDesc");
            var ass = _Group1;
            var _Group2 = _context.ItemGroup2s.Select(o => new { o.GroupDesc, o.Group2, o.Group1 }).OrderBy(v => v.GroupDesc).Distinct();
            ViewBag.Group2 = new SelectList(_Group2, "Group2", "GroupDesc");

            var _Group3 = _context.ItemGroup3s.Select(o => new { o.GroupDesc, o.Group3 }).OrderBy(v => v.GroupDesc
            ).Distinct();
            ViewBag.Group3 = new SelectList(_Group3, "Group3", "GroupDesc");

            var _BrandCode = _context.ItemBrandCodes.Select(o => new { o.CDesc, o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.BrandCode = new SelectList(_BrandCode, "CCode", "CDesc");

            var _FalvorCode = _context.ItemFlavorCodes.Select(o => new { o.CDesc, o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.FalvorCode = new SelectList(_FalvorCode, "CCode", "CDesc");

            var _CountryCode = _context.ItemCountryCodes.Select(o => new { o.CDesc, o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.CountryCode = new SelectList(_CountryCode, "CCode", "CDesc");

            var _VolumeCode = _context.ItemVolumeCodes.Select(o => new { o.CDesc, o.CCode }).OrderBy(v => v.CDesc).Distinct();
            ViewBag.VolumeCode = new SelectList(_VolumeCode, "CCode", "CDesc");



            var _PackCode = _context.ItemPackCodes.Select(o => new { o.CDesc, o.CCode }).OrderBy(v => v.CDesc).Distinct();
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
        [Authorize(Roles = "approve_prices,admin")]
        public IActionResult Approved()
        {
            var marketItems = new List<senter>();



            return View(Get_Header_Detailss());
        }
        [HttpPost]
        public IActionResult ApproveItem(string itemCode, int ItemPriceType)
        {
            try
            {

                // استخدم اتصالاً بقاعدة البيانات
                using (OracleConnection connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    OracleCommand cmd = new OracleCommand();
                    OracleCommand cmd1 = new OracleCommand();
                    OracleCommand cmd2 = new OracleCommand();
                    // قم بتحديث قيمة ITEMSSTATUS إلى 2 بناءً على الرمز المرسل
                    string updateCommandText = "UPDATE ITEM_PRICE SET ITEM_PRICE_STATUS = 0,ITEM_SALE_PRICE=ITEM_SALE_PRICE" +
                         " WHERE ITEM_CODE ='" + itemCode + "'and ITEM_PRICE_TYPE=" + ItemPriceType;
                    string updateCommandTextitem = "UPDATE ITEMS SET ITEMSSTATUS = 1" +
                       " WHERE ITEM_CODE ='" + itemCode + "'";
                    string strinsert = "insert into MCEPOS_ITEMS(TRN_SERIAL,TRN_TYPEID, TRN_ITEMCODE, TRN_ITEMBARCODE , TRN_ITEMNAME, TRN_ITEMSHORTNAME," +
                                      " TRN_ITEMTAX , TRN_ITEMCARTON , TRN_TYPE_PRICE , TRN_ITEMPRICE  , TRN_ITEMSTOP,TRN_OLDPRICE,TRN_NEWPRICE) select (select max(TRN_SERIAL)+1 from MCEPOS_ITEMS),3,C.ITEM_CODE , A.BARCODE ," +
                                      " C.FULL_NAME, C.SHORT_NAME,D.ITEM_SALE_TAX,5, D.ITEM_PRICE_TYPE ,D.ITEM_SALE_PRICE, C.STATUS ,D.ITEM_SALE_PRICE,D.ITEM_NEW_PRICE" +
                                      " from ITEM_BARCODE A, ITEMS C,ITEM_PRICE D" +
                                      " where A.ITEM_CODE = C.ITEM_CODE  and C.ITEM_CODE = D.ITEM_CODE and C.ITEM_CODE ='" + itemCode + "' and  D.ITEM_PRICE_TYPE =" + ItemPriceType;

                    connection.Open();
                    cmd.Connection = connection;
                    cmd1.Connection = connection;
                    cmd2.Connection = connection;
                    cmd.CommandText = updateCommandText;
                    cmd1.CommandText = strinsert;
                    cmd2.CommandText = updateCommandTextitem;
                    cmd.CommandType = CommandType.Text;
                    cmd1.CommandType = CommandType.Text;
                    cmd2.CommandType = CommandType.Text;
                    OracleTransaction transaction = null;
                    try
                    {
                        // بدء العملية الدفترية
                        transaction = connection.BeginTransaction();

                        cmd.ExecuteNonQuery();
                        cmd1.ExecuteNonQuery();
                        cmd2.ExecuteNonQuery();
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        // في حالة حدوث خطأ، قم بإلغاء التحديثات
                        transaction?.Rollback();


                        {
                            string ms = ex.InnerException.Message;

                            try
                            {
                                using (OracleConnection connection1 = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                                {
                                    OracleCommand cmd11 = new OracleCommand();

                                    string strinsert1;
                                    // قم بتحديث قيمة ITEMSSTATUS إلى 2 بناءً على الرمز المرسل



                                    strinsert1 = "insert into TRANSERROR (DESCMSG) values ('" + ms + "')";



                                    connection1.Open();
                                    cmd11.Connection = connection1;

                                    cmd11.CommandType = CommandType.Text;
                                    cmd11.CommandText = strinsert1;


                                    cmd11.ExecuteNonQuery();

                                    connection1.Close();
                                    connection1.Dispose();

                                    //    // بعد التحديث، قم بإرجاع استجابة ناجحة
                                    //    return Ok(new { message = "تمت الموافقة على العنصر بنجاح." });
                                    //}


                                    /////////////
                                    //_context.ItemPrices.Add(ItemPrice);
                                    //_context.SaveChanges();

                                    return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });
                                }
                            }
                            catch (Exception)
                            {

                                return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });
                            }
                            return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });
                        }

                    }




                    connection.Close();

                    // بعد التحديث، قم بإرجاع استجابة ناجحة
                    return Ok(new { message = "تمت الموافقة على العنصر بنجاح." });
                }
            }
            catch (Exception ex)
            {
                // في حالة حدوث خطأ، قم بإرجاع استجابة بالخطأ
                return StatusCode(500, new { error = "حدث خطأ أثناء معالجة الطلب." });
            }
        }
        public IActionResult ApproveItem1(string itemCode, int ItemPriceType)
        {
            try
            {
                // استخدم اتصالاً بقاعدة البيانات
                using (OracleConnection connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    OracleCommand cmd = new OracleCommand();
                    OracleCommand cmd1 = new OracleCommand();


                    // قم بتحديث قيمة ITEMSSTATUS إلى 2 بناءً على الرمز المرسل
                    string updateCommandText = "UPDATE ITEM_PRICE SET ITEM_PRICE_STATUS = 0,ITEM_SALE_PRICE=ITEM_NEW_PRICE" +
                        " WHERE ITEM_CODE ='" + itemCode + "'and ITEM_PRICE_TYPE=" + ItemPriceType;

                    string strinsert = "insert into MCEPOS_ITEMS(TRN_SERIAL,TRN_TYPEID, TRN_ITEMCODE, TRN_ITEMBARCODE , TRN_ITEMNAME, TRN_ITEMSHORTNAME," +
                                      " TRN_ITEMTAX , TRN_ITEMCARTON , TRN_TYPE_PRICE , TRN_ITEMPRICE  , TRN_ITEMSTOP,TRN_OLDPRICE,TRN_NEWPRICE) select (select max(TRN_SERIAL)+1 from MCEPOS_ITEMS),3,C.ITEM_CODE , A.BARCODE ," +
                                      " C.FULL_NAME, C.SHORT_NAME,D.ITEM_SALE_TAX,5, D.ITEM_PRICE_TYPE ,D.ITEM_SALE_PRICE, C.STATUS ,D.ITEM_SALE_PRICE,D.ITEM_NEW_PRICE" +
                                      " from ITEM_BARCODE A, ITEMS C,ITEM_PRICE D" +
                                      " where A.ITEM_CODE = C.ITEM_CODE  and C.ITEM_CODE = D.ITEM_CODE and C.ITEM_CODE ='" + itemCode + "' and  D.ITEM_PRICE_TYPE =" + ItemPriceType;

                    connection.Open();
                    cmd.Connection = connection;
                    cmd1.Connection = connection;
                    cmd.CommandText = updateCommandText;
                    cmd1.CommandText = strinsert;
                    cmd.CommandType = CommandType.Text;
                    cmd1.CommandType = CommandType.Text;
                    OracleTransaction transaction = null;
                    try
                    {
                        // بدء العملية الدفترية
                        transaction = connection.BeginTransaction();

                        cmd.ExecuteNonQuery();
                        cmd1.ExecuteNonQuery();
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        // في حالة حدوث خطأ، قم بإلغاء التحديثات
                        transaction?.Rollback();

                    }




                    connection.Close();

                    // بعد التحديث، قم بإرجاع استجابة ناجحة
                    return Ok(new { message = "تمت الموافقة على العنصر بنجاح." });
                }
            }
            catch (Exception ex)
            {

                // في حالة حدوث خطأ، قم بإرجاع استجابة بالخطأ
                return StatusCode(500, new { error = "حدث خطأ أثناء معالجة الطلب." });
            }
        }


        public ItemMarketSelect Get_Header_Detailss()
        {
            // استرجاع البيانات من قاعدة البيانات
            //var items = Models.senter(); // تأكد من استبدال YourDbContext بنموذج السياق الخاص بك
            try
            {
                {
                    OracleDataReader dr;
                    OracleDataReader dr1;
                    //OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                    //OracleConnection constr = new OracleConnection("Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=192.168.30.15)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=mce)));Persist Security Info=True;User Id=commdiv;Password=commdivpass;");

                    OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                    using (constr)
                    {
                        OracleCommand cmd = new OracleCommand();
                        OracleCommand cmd1 = new OracleCommand();
                        constr.Open();
                        cmd.Connection = constr;
                        cmd1.Connection = constr;
                        cmd.CommandText = "select ITEMS.ITEM_CODE as itemcode,ITEM_PRICE_TYPE, SHORT_NAME , ITEM_SALE_PRICE ,ITEM_PRICE.ITEM_BARCODE as itembarcode from ITEM_PRICE ,ITEMS" +
                                           " where ITEM_PRICE.ITEM_CODE = ITEMS.ITEM_CODE and ITEM_PRICE_STATUS = 1";
                        cmd1.CommandText = "select ITEMS.ITEM_CODE as itemcode, SHORT_NAME,ITEM_PRICE_TYPE , ITEM_SALE_PRICE ," +
                                          " ITEM_PRICE.ITEM_BARCODE as itembarcode,ITEM_NEW_PRICE from ITEM_PRICE ,ITEMS" +
                                          " where ITEM_PRICE.ITEM_CODE = ITEMS.ITEM_CODE and ITEM_PRICE_STATUS = 2";
                        cmd.CommandType = CommandType.Text;
                        cmd1.CommandType = CommandType.Text;

                        dr = cmd.ExecuteReader();
                        dr1 = cmd1.ExecuteReader();
                        while (dr.Read())
                        {
                            marketitem.Add(new senter()
                            {
                                ItemCode = (dr["itemcode"].ToString()),
                                ITEMNEWPRICE = decimal.Parse(dr["ITEM_SALE_PRICE"].ToString()),
                                ItemDesce = dr["SHORT_NAME"].ToString(),
                                Barcode = dr["itembarcode"].ToString(),
                                ItemPriceType = int.Parse(dr["ITEM_PRICE_TYPE"].ToString())
                            });

                        }
                        while (dr1.Read())
                        {
                            decimal newItemNewPrice;
                            decimal newItemSalePrice;
                            int newItemPriceType;

                            if (decimal.TryParse(dr1["ITEM_NEW_PRICE"].ToString(), out newItemNewPrice) &&
                                decimal.TryParse(dr1["ITEM_SALE_PRICE"].ToString(), out newItemSalePrice) &&
                                int.TryParse(dr1["ITEM_PRICE_TYPE"].ToString(), out newItemPriceType))
                            {
                                marketitem1.Add(new senter()
                                {
                                    ItemCode = (dr1["itemcode"].ToString()),
                                    ITEMNEWPRICE = newItemNewPrice,
                                    ItemDesce = dr1["SHORT_NAME"].ToString(),
                                    Barcode = dr1["itembarcode"].ToString(),
                                    ItemSalePrice = newItemSalePrice,
                                    ItemPriceType = newItemPriceType
                                });
                            }
                        }


                        constr.Close();


                        //return Json(new { success = true, message = "تم إنهاء الطلب بنجاح." });

                    }

                    //ordersFinMaster.VoucherStatus = 1;
                    //_context.Update(ordersFinMaster);
                }
            }  //await _context.SaveChangesAsync();


            catch (Exception)
            {

                throw;
            }
            // إعادة عرض الصفحة مع البيانات
            var model = new ItemMarketSelect()
            {
                item_Collection2 = marketitem,
                item_Collection3 = marketitem1
                //item_Collection = _context.ItemsMarkets.Where(c => c.ItemsId == id).ToList(),
                //ElD_HDmarket = query.AsEnumerable(),
                //Market_Collection = _context.OrdersMarkets.ToList(),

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

        [HttpPost]
        public IActionResult GetData2(string Barcode)
        {
            try
            {
                // استرداد العنصر وسعره من قاعدة البيانات باستخدام الباركود ونوع السعر
                var itemData = _context.Items
                    .Join(_context.ItemPrices, i => i.ItemCode, p => p.ItemCode, (i, p) => new
                    {
                        i.ItemCode,
                        i.FullName,
                        p.ItemSalePrice,
                        p.ItemPriceType
                    })
                    .Where(x => x.ItemCode == Barcode && (x.ItemPriceType == 1 || x.ItemPriceType == 8))
                    .ToList();

                if (itemData.Count > 0)
                {
                    // إعداد البيانات لتكون معادة في استجابة AJAX
                    var data = new
                    {
                        ItemCode = itemData[0].ItemCode,
                        FullName = itemData[0].FullName,
                        ItemSalePrice = itemData.FirstOrDefault(x => x.ItemPriceType == 1)?.ItemSalePrice,
                        AqabaPrice = itemData.FirstOrDefault(x => x.ItemPriceType == 8)?.ItemSalePrice
                    };

                    return Json(data);
                }
                else
                {
                    // إرجاع استجابة "لم يتم العثور" إذا لم يتم العثور على العنصر
                    return NotFound();
                }
            }
            catch (Exception ex)
            {
                // Handle any exceptions that may occur during the data retrieval process
                return BadRequest(new { error = "An error occurred while processing the request." });
            }
        }

        //public ItemMarketSelect GetData3(string Barcode, string ItemSalePrice)
        //{
        //    List<senter> marketitem = new List<senter>();
        //    try
        //    {
        //        DataTable dt = new DataTable();

        //        using (OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
        //        {
        //            OracleCommand cmd = new OracleCommand();
        //            constr.Open();
        //            cmd.Connection = constr;
        //            cmd.CommandText = "select IP_ADDRESS, MARKET_NAME from MARKETS,ITEMS_MARKET  where MARKETS.MARKET_ID < 800 " +
        //                " and ITEMS_MARKET.MARKET_ID = MARKETS.MARKET_ID and ITEMS_ID ='" + Barcode + "'";
        //            cmd.CommandType = CommandType.Text;
        //            OracleDataAdapter adp = new OracleDataAdapter(cmd);
        //            adp.Fill(dt);
        //            constr.Close();
        //        }

        //        foreach (DataRow row in dt.Rows)
        //        {
        //            string ssss = row["IP_ADDRESS"].ToString();
        //            string ssss1 = "192.168.30.15";
        //            using (OracleConnection constr1 = new OracleConnection("Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=" + ssss + ")(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=orcl)));Persist Security Info=True;User Id=orion;Password=orion;"))
        //            {

        //                OracleCommand cmd1 = new OracleCommand();
        //                cmd1.CommandType = CommandType.Text;
        //                cmd1.CommandText = "select count(IB_ITEM) as countsale, IB_ITEM, IB_BRANCHNO, BRA_DESCR,ib_item_price from IN_BRANCH_ITEMS, " +
        //                    "SYS_BRANCH where BRA_NUMBER = IB_BRANCHNO and IB_ITEM ='" + Barcode + "' and IB_ITEM_PRICE=" + ItemSalePrice + " group by IB_ITEM, IB_BRANCHNO, BRA_DESCR,ib_item_price";
        //                cmd1.Connection = constr1;

        //                try
        //                {
        //                    cmd1.CommandTimeout = 10;

        //                    constr1.Open();
        //                    using (OracleDataReader dr1 = cmd1.ExecuteReader())
        //                    {
        //                        while (dr1.Read())
        //                        {
        //                            string ss = "متصل";
        //                            marketitem.Add(new senter()
        //                            {
        //                                ItemCode = dr1["IB_ITEM"].ToString(),
        //                                ItemDesce = dr1["BRA_DESCR"].ToString(),
        //                                ShortName = ss,
        //                                ItemPriceType = int.Parse(dr1["countsale"].ToString()),
        //                                 ItemSalePrice = ItemSalePrice
        //                            });
        //                        }
        //                        if (!dr1.HasRows)
        //                        {
        //                            string ss = "متصل";
        //                            marketitem.Add(new senter()
        //                            {
        //                                ItemCode = Barcode,
        //                                ItemDesce = row["MARKET_NAME"].ToString(),
        //                                ShortName = ss,
        //                                ItemPriceType = 0,
        //                                ItemSalePrice= ItemSalePrice
        //                            });
        //                        }
        //                    }
        //                    constr1.Close();
        //                }
        //                catch (Exception ex)
        //                {
        //                    string ms = ex.Message;


        //                        using (OracleConnection connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
        //                        {
        //                            OracleCommand cmd = new OracleCommand();

        //                            string strinsert1;
        //                            // قم بتحديث قيمة ITEMSSTATUS إلى 2 بناءً على الرمز المرسل



        //                            strinsert1 = "insert into TRANSERROR (DESCMSG) values ('" + ms + "')";



        //                            connection.Open();
        //                            cmd.Connection = connection;

        //                            cmd.CommandType = CommandType.Text;
        //                            cmd.CommandText = strinsert1;


        //                            cmd.ExecuteNonQuery();

        //                            connection.Close();
        //                            connection.Dispose();

        //                            //    // بعد التحديث، قم بإرجاع استجابة ناجحة
        //                            //    return Ok(new { message = "تمت الموافقة على العنصر بنجاح." });
        //                            //}


        //                            /////////////
        //                            //_context.ItemPrices.Add(ItemPrice);
        //                            //_context.SaveChanges();


        //                        }


        //                    string ss = "غير متصل";
        //                    marketitem.Add(new senter()
        //                    {
        //                        ItemCode = Barcode,
        //                        ItemDesce = row["MARKET_NAME"].ToString(),
        //                        ShortName = ss,
        //                        ItemPriceType = 0,
        //                         ItemSalePrice = ItemSalePrice
        //                    });
        //                }
        //            }
        //        }

        //        //return Json(new { success = true, item_Collection2 = marketitem });
        //    }
        //    catch (Exception ex)
        //    {
        //        //return Json(new { success = false, message = "An error occurred while processing the request." });
        //    }
        //    var model = new ItemMarketSelect()
        //    {
        //        item_Collection4 = marketitem

        //        //item_Collection = _context.ItemsMarkets.Where(c => c.ItemsId == id).ToList(),
        //        //ElD_HDmarket = query.AsEnumerable(),
        //        //Market_Collection = _context.OrdersMarkets.ToList(),

        //    };
        //    return (model);
        //}
        public ItemMarketSelect GetData3(string Barcode, string ItemSalePrice, string ItemaqabaPrice)
        {
            decimal ItemaqabaPrice1 = decimal.Parse(ItemaqabaPrice);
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
                    cmd.CommandText = "select IP_ADDRESS, MARKET_NAME from MARKETS,ITEMS_MARKET  where MARKETS.STORE_CODE < 800 " +
                        " and ITEMS_MARKET.MARKET_ID = MARKETS.STORE_CODE and ITEMS_ID ='" + Barcode + "'";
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
                    using (OracleConnection constr1 = new OracleConnection("Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=" + ssss + ")(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=orcl)));Persist Security Info=True;User Id=orion;Password=orion;"))
                    {
                        OracleCommand cmd1 = new OracleCommand();
                        cmd1.CommandType = CommandType.Text;
                        decimal? itemSalePriceDecimal;
                        if (decimal.TryParse(ItemSalePrice, out decimal tempItemSalePrice))
                        {
                            itemSalePriceDecimal = tempItemSalePrice;
                        }
                        else
                        {
                            itemSalePriceDecimal = null; // يمكنك تعيين قيمة افتراضية أو رسالة خطأ هنا
                        }
                        if (ssss=="10.197.4.2")
                        {
                            cmd1.CommandText = "select count(IB_ITEM) as countsale, IB_ITEM, IB_BRANCHNO, IB_ITEM_PRICE,BRA_DESCR,ib_item_price from IN_BRANCH_ITEMS, " +
                              "SYS_BRANCH where BRA_NUMBER = IB_BRANCHNO and IB_ITEM ='" + Barcode + "' and IB_ITEM_PRICE=" + ItemaqabaPrice1 + " group by IB_ITEM, IB_BRANCHNO, BRA_DESCR,ib_item_price";

                        }
                        else { 
                        cmd1.CommandText = "select count(IB_ITEM) as countsale, IB_ITEM, IB_BRANCHNO, IB_ITEM_PRICE,BRA_DESCR,ib_item_price from IN_BRANCH_ITEMS, " +
                            "SYS_BRANCH where BRA_NUMBER = IB_BRANCHNO and IB_ITEM ='" + Barcode + "' and IB_ITEM_PRICE=" + itemSalePriceDecimal + " group by IB_ITEM, IB_BRANCHNO, BRA_DESCR,ib_item_price";
                        }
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
                                        ItemCode = dr1["IB_ITEM"].ToString(),
                                        ItemDesce = dr1["BRA_DESCR"].ToString(),
                                        ShortName = ss,
                                        ItemPriceType = int.Parse(dr1["countsale"].ToString()),
                                        ItemSalePrice = decimal.Parse(dr1["IB_ITEM_PRICE"].ToString())
                                        
                                        
                                    });
                                }
                                if (!dr1.HasRows)
                                {
                                    string ss = "متصل";
                                    marketitem.Add(new senter()
                                    {
                                        ItemCode = Barcode,
                                        ItemDesce = row["MARKET_NAME"].ToString(),
                                        ShortName = ss,
                                        ItemPriceType = 0,
                                        ItemSalePrice = decimal.Parse(dr1["IB_ITEM_PRICE"].ToString())
                                       
                                        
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
                            marketdiscon =marketdiscon+ 1;
                            marketitem.Add(new senter()
                            {
                                ItemCode = Barcode,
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

        public ItemMarketSelect GetDataDash(string Barcode, string ItemSalePrice, string ItemaqabaPrice, int XXX, string[] selectedMarkets)
        {
            string str = selectedMarkets.GetValue(0).ToString();
            
            str = str.Trim('[', ']'); // إزالة الأقواس من البداية والنهاية
            str = str.Replace("\"", "");
           

            int XX = XXX; // استخدام القيمة المرسلة من الجانب الأمامي
            int marketall = 0;
            int marketconnl = 0;
            int marketdiscon = 0;
            List<senter> marketitem = new List<senter>();

            decimal totalInvoices = 0;
            decimal totalSales = 0;
            decimal totalReturns = 0;
            decimal totalReturnedInvoices = 0;
            decimal totalCancelledInvoices = 0;
            try
            {
                DataTable dt = new DataTable();

                using (OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    if (str == "null")
                    {
                        OracleCommand cmd = new OracleCommand();
                        constr.Open();
                        cmd.Connection = constr;
                        cmd.CommandText = "select IP_ADDRESS, MARKET_NAME from MARKETS  where MARKETS.STORE_CODE < 120 ";
                        cmd.CommandType = CommandType.Text;
                        OracleDataAdapter adp = new OracleDataAdapter(cmd);
                        adp.Fill(dt);
                        constr.Close();
                        marketall = dt.Rows.Count;
                    }
                    else
                    {
                        OracleCommand cmd = new OracleCommand();
                        constr.Open();
                        cmd.Connection = constr;
                        cmd.CommandText = "select IP_ADDRESS, MARKET_NAME from MARKETS  where MARKETS.STORE_CODE < 800 and STORE_CODE in ("+str+")";
                        cmd.CommandType = CommandType.Text;
                        OracleDataAdapter adp = new OracleDataAdapter(cmd);
                        adp.Fill(dt);
                        constr.Close();
                        marketall = dt.Rows.Count;
                    }
                   
                }

                foreach (DataRow row in dt.Rows)
                {
                    string ssss = row["IP_ADDRESS"].ToString();
                    string ssss1 = "192.168.30.15";

                    using (OracleConnection constr1 = new OracleConnection("Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=" + ssss + ")(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=orcl)));Persist Security Info=True;User Id=orion;Password=orion;"))
                    {
                        OracleCommand cmd1 = new OracleCommand();
                        cmd1.CommandType = CommandType.Text;
                        OracleCommand cmd2 = new OracleCommand();
                        cmd2.CommandType = CommandType.Text;
                        decimal? itemSalePriceDecimal;

                        if (XX == 1) //مبيعات اليوم
                        {
                            cmd1.CommandText = "SELECT XZ_DATE as date1,Sum(XZ_SALESCOUNT) as SALESCOUNT,Sum(XZ_RETURNCOUNT) as RETURNCOUNT " +
                                                            ",SUM(XZ_SALESAMOUNT) as SALESAMOUNT, SUM(XZ_RETURNAMOUNT) as RETURNAMOUNT FROM IN_POSXZ WHERE " +
                                                            "XZ_DATE = TO_DATE(SYSDATE, 'DD/MM/RRRR') group by XZ_DATE";

                            cmd2.CommandText = "select count(RECEIPTNO) from IN_POSRECEIPTLOG  " +
                                "where CREATED_DATE between TO_DATE(SYSDATE, 'DD/MM/RRRR') and TO_DATE(SYSDATE+1, 'DD/MM/RRRR')";
                        }
                        else if (XX == 2) //مبيعات امس
                        {
                            cmd1.CommandText = "SELECT Sum(XZ_SALESCOUNT) as SALESCOUNT,Sum(XZ_RETURNCOUNT) as RETURNCOUNT " +
                                                            ",SUM(XZ_SALESAMOUNT) as SALESAMOUNT, SUM(XZ_RETURNAMOUNT) as RETURNAMOUNT FROM IN_POSXZ WHERE " +
                                                            "XZ_DATE= TO_DATE(SYSDATE-1, 'DD/MM/RRRR')";

                            cmd2.CommandText = "select count(RECEIPTNO) from IN_POSRECEIPTLOG  " +
                                "where CREATED_DATE between TO_DATE(SYSDATE-1, 'DD/MM/RRRR') and TO_DATE(SYSDATE, 'DD/MM/RRRR')";
                        }
                        else if (XX == 3) //مبيعات الاسبوع الماضي
                        {
                            cmd1.CommandText = "SELECT Sum(XZ_SALESCOUNT) as SALESCOUNT,Sum(XZ_RETURNCOUNT) as RETURNCOUNT " +
                                                            ",SUM(XZ_SALESAMOUNT) as SALESAMOUNT, SUM(XZ_RETURNAMOUNT) as RETURNAMOUNT FROM IN_POSXZ WHERE " +
                                                            "XZ_DATE between TO_DATE(SYSDATE-8, 'DD/MM/RRRR') and TO_DATE(SYSDATE-1, 'DD/MM/RRRR')";

                            cmd2.CommandText = "select count(RECEIPTNO) from IN_POSRECEIPTLOG  " +
                                "where CREATED_DATE between TO_DATE(SYSDATE-8, 'DD/MM/RRRR') and TO_DATE(SYSDATE, 'DD/MM/RRRR')";
                        }
                        else if (XX == 4) //مبيعات الشهر الماضي
                        {
                            cmd1.CommandText = "SELECT Sum(XZ_SALESCOUNT) as SALESCOUNT,Sum(XZ_RETURNCOUNT) as RETURNCOUNT " +
                                                            ",SUM(XZ_SALESAMOUNT) as SALESAMOUNT, SUM(XZ_RETURNAMOUNT) as RETURNAMOUNT FROM IN_POSXZ WHERE " +
                                                            "XZ_DATE between TO_DATE(SYSDATE-31, 'DD/MM/RRRR') and TO_DATE(SYSDATE-1, 'DD/MM/RRRR')";

                            cmd2.CommandText = "select count(RECEIPTNO) from IN_POSRECEIPTLOG  " +
                                "where CREATED_DATE between TO_DATE(SYSDATE-31, 'DD/MM/RRRR') and TO_DATE(SYSDATE, 'DD/MM/RRRR')";
                        }
                        cmd1.Connection = constr1;
                        cmd2.Connection = constr1;
                        try
                        {
                            cmd1.CommandTimeout = 10;

                            constr1.Open();
                            marketall = int.Parse(cmd2.ExecuteScalar().ToString());
                            using (OracleDataReader dr1 = cmd1.ExecuteReader())
                            {
                                marketconnl = marketconnl + 1;
                                while (dr1.Read())
                                {
                                    string ss = "متصل";
                                    marketitem.Add(new senter()
                                    {
                                        AppItem = decimal.Parse(dr1["SALESCOUNT"].ToString()),//عدد فواتير
                                        CheckInvest = decimal.Parse(dr1["RETURNCOUNT"].ToString()),// عدد الفواتير المرتجعة
                                        ShortName = row["MARKET_NAME"].ToString(),//اسم السوق
                                        ItemPriceType = decimal.Parse(dr1["SALESAMOUNT"].ToString()),//مجموع المبيعات
                                        ItemSalePrice = decimal.Parse(dr1["RETURNAMOUNT"].ToString()),//مجموع المرتجعات
                                         IssueUnit = marketall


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
                            marketitem.Add(new senter()
                            {
                                AppItem = 4,//عدد فواتير
                                CheckInvest = 2,// عدد الفواتير المرتجعة
                                ShortName = row["MARKET_NAME"].ToString(),//اسم السوق
                                ItemPriceType = 4,//مجموع المبيعات
                                ItemSalePrice = 4,//مجموع المرتجعات
                                IssueUnit = 4//عدد الفواتير الملغية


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

            

            return (model);
        }


        [HttpPost]
        public IActionResult SaveNewPrice(string itemCode, decimal newPrice, int itemPriceType)
        {
            try
            {
                string sqlCommand = "update ITEM_PRICE set ITEM_PRICE_STATUS = 2 ,ITEM_NEW_PRICE=" + newPrice + " where ITEM_CODE = '" + itemCode + "' and ITEM_PRICE_TYPE = " + itemPriceType;

                OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                using (constr)
                {
                    OracleCommand cmd = new OracleCommand();
                    constr.Open();
                    cmd.Connection = constr;
                    cmd.CommandText = sqlCommand;
                    cmd.CommandType = CommandType.Text;
                    cmd.ExecuteNonQuery();
                    constr.Close();
                }

                return Ok("تم تحديث الأسعار بنجاح."); // إرجاع رسالة نجاح مع النص المراد عرضه
            }

            catch (Exception ex)
            {
                string ms = ex.InnerException.Message;

                try
                {
                    using (OracleConnection connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                    {
                        OracleCommand cmd = new OracleCommand();

                        string strinsert1;
                        // قم بتحديث قيمة ITEMSSTATUS إلى 2 بناءً على الرمز المرسل



                        strinsert1 = "insert into TRANSERROR (DESCMSG) values ('" + ms + "')";



                        connection.Open();
                        cmd.Connection = connection;

                        cmd.CommandType = CommandType.Text;
                        cmd.CommandText = strinsert1;


                        cmd.ExecuteNonQuery();

                        connection.Close();
                        connection.Dispose();

                        //    // بعد التحديث، قم بإرجاع استجابة ناجحة
                        //    return Ok(new { message = "تمت الموافقة على العنصر بنجاح." });
                        //}


                        /////////////
                        //_context.ItemPrices.Add(ItemPrice);
                        //_context.SaveChanges();

                        return BadRequest(new { error = "An error occurred while saving the new price." });
                    }
                }
                catch (Exception)
                {

                    return BadRequest(new { error = "An error occurred while saving the new price." });
                }
                return BadRequest(new { error = "An error occurred while saving the new price." });

            }

        }
            [Authorize(Roles = "inquiry_materials,admin")]
            public IActionResult GetData(int itemPriceType)
            {
                try
                {
                    string marketName = string.Empty;

                    // التحقق من قيمة العمود ItemPriceType
                    if (itemPriceType == 1)
                    {
                        marketName = "الأسواق";
                    }
                    else if (itemPriceType == 8)
                    {
                        marketName = "عقبة";
                    }

                    // تعيين الاسم المناسب في ViewBag
                    ViewBag.MarketName = marketName;

                    // يمكنك إرجاع أي بيانات أخرى إلى العرض هنا

                    return View();
                }
                catch (Exception ex)
                {
                    // التعامل مع الأخطاء هنا
                    return BadRequest(new { error = "An error occurred while processing the request." });
                }
            }
            [HttpPost]
            public IActionResult GetData42(string Barcode, int PriceType)
            {

                {
                    if (Barcode != null && Barcode.Length >= 8)
                    {
                        var _AggNo = _context.ItemPrices.Select(o => new { o.ItemCode, o.ItemPriceType, o.ItemSalePrice });
                        var _Item = _context.Items.Select(o => new { o.FullName, o.ItemCode, o.ItemSalePrice, }).Where(m => m.ItemCode == Barcode);


                        if (_Item.Count() > 0)
                        {
                            return new JsonResult(_Item.ToList());
                        }
                        else
                        {
                            return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);


                        }
                    }
                    else
                    {
                        return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);

                    }

                }
            }

        [Authorize(Roles = "market_analysis,admin")]
        public IActionResult DASHBORD()
        {
            var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");
            return View();
        }

    }

}




