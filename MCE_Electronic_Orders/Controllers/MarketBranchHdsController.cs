using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNet.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using System.IO;
using iTextSharp.text.pdf;
using iTextSharp.text;
using ClosedXML.Excel;
using System.Text;
using DocumentFormat.OpenXml.InkML;
using Newtonsoft.Json;
using Microsoft.Owin;
using System.Linq;
using Microsoft.EntityFrameworkCore.Storage;
using DocumentFormat.OpenXml.Wordprocessing;
using System.Web.WebPages;
using System.Globalization;
namespace MCE_Electronic_Orders.Controllers
{
    //[Authorize(Roles = "store,admin")]
    [Authorize]
    public class MarketBranchHdsController : Controller
    {
        long Max;
        private readonly ModelContext _context;
        private Microsoft.AspNetCore.Identity.UserManager<AppUser> userManager;
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();
        private readonly IConfiguration _configuration;



        public MarketBranchHdsController(ModelContext context, AppIdentityDbContext iden, IConfiguration configuration)
        {
            _context = context;
            _contextUsers = iden;
            _configuration = configuration;

        }
        [Authorize(Roles = "trade,admin,examin_comm")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult Mixed_Check_Hd_Dtl(Mixed_Header_Details MHD, int type, int code)
        {
            var storeIds = new long[] { 999, 1000 }; // قائمة بأرقام المستودعات المطلوبة

            var stores = _context.MceStores
                .Where(s => s.StoreStatus == 1 && storeIds.Contains(s.StoreNo)) // استخدام Contains للتحقق
                .Select(s => new
                {
                    Value = s.StoreNo, // القيمة التي سيتم إرسالها عند تحديد الخيار
                    Text = s.StoreDesc // النص الذي سيظهر في القائمة
                })
                .ToList();

            ViewBag.MceStores = new SelectList(stores, "Value", "Text");
            return View(Get_Header_Details_Companies(MHD, type, code));

        }






        // GET: MarketBranchHds/Create
        public IActionResult Create(Mixed_Header_Details MHD)
        {

            //var _Companies2 = _context.CommdivViews.Select(o => new { o.CompName, o.AgrmntCompCode }).OrderBy(v => v.CompName).Distinct();

            //ViewBag.CompNo = new SelectList(_Companies2, "AgrmntCompCode", "CompName");
            ////listi<string> mixed = (from H in _context.MarketBranchHds
            ////                      join D in _context.MarketBranchDtls
            ////                      on H.OrderNo equals D.OrderNo
            ////                      select H.ToString()).ToList();
            //var model = new Mixed_Header_Details()
            //{
            //    Header_Collection = _context.MarketBranchHds.ToList(),
            //    Details_Collection = _context.MarketBranchDtls.ToList()
            //    //Mixed_Header_Collection = (IEnumerable<Mixed_Header_Details>)mixed.ToList()
            //};

            return View(Get_Header_Details(MHD));

        }

        // POST: MarketBranchHds/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MarketBranchHd marketBranchHd, Mixed_Header_Details MHD)
        {
            try
            {

                if (ModelState.IsValid)
                {
                    var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo }).Where(m => m.Barcode == MHD.Barcode).Max(d => d.AgrmntNo);
                    var _CompNo = _context.CommdivViews.Select(o => new { o.Barcode, o.AgrmntCompCode }).Where(m => m.Barcode == MHD.Barcode).Max(d => d.AgrmntCompCode);

                    var _Item = (from d in _context.CommdivViews
                                 join h in _context.ItemsTotalTransactions on d.ItemCode equals h.ItemNo
                                 where d.Barcode == MHD.Barcode && d.AgrmntNo == _AggNo.ToString() && d.AgrmntCompCode == _CompNo
                                 select new
                                 {
                                     StoreNo = h.Storeid
                                 }).ToList();

                    string StoreId = "1000";
                    for (int i = 0; i < _Item.Count; i++)
                    {
                        if (_Item[i].StoreNo.ToString() == "1000")
                        {
                            StoreId = "1000";
                            break;
                        }
                        else
                        {
                            StoreId = _Item[i].StoreNo.ToString();
                        }
                    }

                    long _Flag;
                    long orderNo;
                    try
                    {
                        orderNo = long.Parse(_context.MarketBranchHds.Where(m => m.Flag == 0).Max(o => o.OrderNo).ToString());
                        if (orderNo == 0)
                        {
                            orderNo = long.Parse(_context.MarketBranchHds.Max(o => o.OrderNo + 1).ToString());

                        }
                        var cc = _context.MarketBranchHds.Select(o => new { o.Flag, o.OrderNo, o.BranchNo }).Where(m => m.BranchNo == GetUserBranch() && m.OrderNo == orderNo).SingleOrDefault();
                        if (cc is null)
                        {
                            _Flag = -1;
                        }
                        else
                        {
                            _Flag = long.Parse(cc.Flag.ToString());

                        }

                    }
                    catch (Exception)
                    {

                        _Flag = -1;
                    }




                    if (int.Parse(_Flag.ToString()) == -1)
                    {


                        marketBranchHd.CreatedDate = DateTime.Now;
                        marketBranchHd.RequsetDate = DateTime.Now;
                        marketBranchHd.CreatedUser = HttpContext.User.Identity.Name;
                        marketBranchHd.BranchNo = GetUserBranch();
                        MHD.CreatedUser2 = HttpContext.User.Identity.Name;
                        MHD.CreatedDate2 = DateTime.Now;

                        // إضافة بيانات إلى الجدول MarketBranchHd
                        _context.MarketBranchHds.Add(marketBranchHd);

                        await _context.SaveChangesAsync();
                        orderNo = long.Parse(_context.MarketBranchHds.Where(m => m.Flag == 0).Max(o => o.OrderNo).ToString());
                        // إضافة بيانات إلى الجدول MarketBranchDtl
                        var marketBranchDtl = new MarketBranchDtl
                        {
                            OrderNo = orderNo,
                            ItemNo = MHD.ItemNo,
                            ItemName = MHD.ItemName,
                            ItemQty = MHD.ItemQty,
                            ItemStatus = 1,
                            CreatedDate = MHD.CreatedDate2,
                            CreatedUser = MHD.CreatedUser2,
                            ModifiedUser = MHD.ModifiedUser2,
                            ModifiedDate = MHD.ModifiedDate2,
                            ItemPrice = MHD.ItemPrice,
                            ItemTotalPrice = MHD.ItemTotalPrice,
                            Barcode = MHD.Barcode,
                            Storeid = int.Parse(StoreId)

                        };


                        _context.MarketBranchDtls.Add(marketBranchDtl);

                        await _context.SaveChangesAsync();


                        return View(Get_Header_Details(MHD));
                        //return RedirectToAction(nameof(Create));
                        //return RedirectToAction("Create", Get_Header_Details(MHD));
                    }
                    else
                    {
                        MHD.CreatedUser2 = HttpContext.User.Identity.Name;
                        MHD.CreatedDate2 = DateTime.Now;


                        MHD.CreatedDate2 = DateTime.Now;

                        long orderNo2 = long.Parse(_context.MarketBranchHds.Max(o => o.OrderNo).ToString());

                        //إضافة بيانات إلى الجدول MarketBranchDtl
                        var marketBranchDtl = new MarketBranchDtl
                        {
                            OrderNo = orderNo2,
                            ItemNo = MHD.ItemNo,
                            ItemName = MHD.ItemName,
                            ItemQty = MHD.ItemQty,
                            ItemStatus = 1,
                            CreatedDate = MHD.CreatedDate2,
                            CreatedUser = MHD.CreatedUser2,
                            ModifiedUser = MHD.ModifiedUser2,
                            ModifiedDate = MHD.ModifiedDate2,
                            ItemPrice = MHD.ItemPrice,
                            ItemTotalPrice = MHD.ItemTotalPrice,
                            Barcode = MHD.Barcode,
                            Storeid = int.Parse(StoreId)
                        };

                        _context.MarketBranchDtls.Add(marketBranchDtl);

                        await _context.SaveChangesAsync();
                        return View(Get_Header_Details(MHD));
                        //return RedirectToAction(nameof(Create));
                        //return RedirectToAction("Create", Get_Header_Details(MHD));
                    }

                }
                else
                {
                    return BadRequest("خطأ في عملية الاضافة !");
                }
            }
            catch (Exception ex)
            {
                return BadRequest("خطأ في عملية الاضافة !");
                //return StatusCode(StatusCodes.Status500InternalServerError, ex);
            }
        }

        // GET: MarketBranchHds/Delete/5
        public async Task<IActionResult> Delete(Int64? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var marketBranchHd = await _context.MarketBranchHds
                .FirstOrDefaultAsync(m => m.OrderNo == id);
            if (marketBranchHd == null)
            {
                return NotFound();
            }

            return View(marketBranchHd);
        }


        // POST: MarketBranchHds/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(Int64 id)
        {
            try
            {


                var marketBranchHd = _context.MarketBranchHds.Find(id);
                var orderno = marketBranchHd.OrderNo;

                var marketBranchDTL = _context.MarketBranchDtls.Where(x => x.OrderNo == orderno).ToList();
                //var marketBranchDTL =  _context.MarketBranchDtls.Find(orderno);
                _context.MarketBranchDtls.RemoveRange(marketBranchDTL);
                _context.MarketBranchHds.Remove(marketBranchHd);
                _context.SaveChanges();
                return RedirectToAction(nameof(Create));
            }
            catch (Exception)
            {
                var marketBranchHd = _context.MarketBranchHds.Find(id);
                _context.MarketBranchHds.Remove(marketBranchHd);
                _context.SaveChanges();
                return RedirectToAction(nameof(Create));
            }
        }

        private bool MarketBranchHdExists(Int64 id)
        {
            return _context.MarketBranchHds.Any(e => e.OrderNo == id);
        }

        [HttpPost]
        public JsonResult GetMaxOrder()
        {
            try
            {

                Max = long.Parse(_context.MarketBranchHds.Max(o => o.OrderNo).ToString());
                if (Max.ToString().Length > 0)
                {
                    return new JsonResult(Max + 1);
                }
                else
                {
                    return Json(1);
                    //return Json(1, System.Web.Mvc.JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {

                return Json(1);
            }

        }
        [HttpGet]
        public IActionResult GetLastCaptureNo()
        {
            // استعلام لجلب آخر رقم توريدة
            var lastCaptureNo = _context.StoreCheckItemsHds.OrderByDescending(x => x.Captureno).FirstOrDefault()?.Captureno ?? 0;
            return Json(lastCaptureNo);
        }

        [HttpPost]
        public JsonResult ReceiptSer()
        {
            try
            {

                long receipt_ser = long.Parse(_context.OrdarsSerials.Where(m => m.SerUnit.Contains(GetUserBranch().ToString())).Max(o => o.SerV2serial).ToString());
                if (receipt_ser.ToString().Length > 0)
                {
                    return new JsonResult(receipt_ser);
                }
                else
                {
                    return Json(1);
                }
            }
            catch (Exception ex)
            {

                return Json(1);
            }

        }


        //[HttpPost]
        //public JsonResult GetData(string Barcode, Int64 CompNo)
        //{
        //    if (Barcode != null && Barcode.Length >= 8)
        //    {

        //        var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo }).Where(m => m.Barcode == Barcode || m.ItemCode == Barcode).Max(d => d.AgrmntNo);
        //        if (CompNo == 0)
        //        {
        //            CompNo = _context.CommdivViews.Select(o => new { o.Barcode, o.AgrmntCompCode, o.ItemCode }).Where(m => m.Barcode == Barcode || m.ItemCode == Barcode).Max(d => d.AgrmntCompCode);

        //        }
        //        var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode, o.CompName }).Where(m => m.Barcode == Barcode || m.ItemCode == Barcode && m.AgrmntNo == _AggNo && m.AgrmntCompCode == CompNo);

        //        var _itemData = (from c in _context.CommdivViews
        //                         join d in _context.Items on c.ItemCode equals d.ItemCode

        //                         // أو انضمام بناءً على رقم المادة: s.ITEMNO equals c.ITEM_CODE
        //                         where c.ItemCode == Barcode || c.Barcode == Barcode && c.AgrmntNo == _AggNo// أو حيث يتطابق رقم المادة: s.ITEMNO == Barcode
        //                         select new
        //                         {
        //                             c.FullName,
        //                             c.ItemCode,
        //                             c.ItemSalesPrice,
        //                             c.Barcode,
        //                             //c.AgrmntCompCode,
        //                             //c.CompName,
        //                             AgrmntNo = c.AgrmntNo,
        //                             AgrmntCompCode = c.AgrmntCompCode,
        //                             CompName = c.CompName,
        //                             //COST_PRICE = h.COST_PRICE,
        //                             BrandName = c.BrandName,
        //                             //Storeid = d.Storeid,
        //                             VolumeCapicity = c.VolumeCapicity,
        //                             VolumeUnit = c.VolumeUnit,
        //                             Country = c.Country,
        //                             //ItemNo = d.ItemNo
        //                             /* d.NetQty*/ // الحصول على قيمة ITEMQTY من STORE_CHECK_ITEMS_DTL
        //                         }).ToList();



        //        if (_Item.Count() > 0)
        //        {
        //            return new JsonResult(_itemData.ToList());
        //        }
        //        else
        //        {
        //            return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);


        //        }
        //    }
        //    else
        //    {
        //        return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);

        //    }

        //}


        [HttpPost]
        public JsonResult GetDataByAgrmntNo(int AgrmntNo, long CompNo)
        {
            try
            {
                var items = _context.CommdivViews
                    .Where(m => m.AgrmntNo == AgrmntNo.ToString() && (m.AgrmntCompCode == CompNo || CompNo == 0))
                    .Select(o => new
                    {
                        o.FullName,
                        o.ItemCode,
                        o.ItemSalesPrice,
                        o.Barcode,
                        o.AgrmntNo,
                        o.AgrmntCompCode,
                        o.CompName,
                        o.BrandName,
                        o.VolumeCapicity,
                        o.VolumeUnit,
                        o.Country,
                        o.COST_PRICE,

                    })
                    .ToList();

                return Json(items.Count > 0 ? items : null);
            }
            catch (Exception ex)
            {
                // سجل الخطأ أو التعامل معه
                return Json(new { error = ex.InnerException.ToString() });
            }
        }



        public IActionResult GetDetails(decimal Captureno)
        {
            List<StoreCheckItemsDtl> details = new List<StoreCheckItemsDtl>();
            var Userid = User.Identity.GetUserId();

            var User_Store_Id = _contextUsers.Users
                .Where(m => m.Id == Userid)
                .Select(o => new { o.Id, o.BRANCHID, o.Email, o.STORE_ID })
                .SingleOrDefault();

            ViewData["User_Store_Id"] = User_Store_Id;

            if (User.IsInRole("superviser_store"))
            {
                details = _context.StoreCheckItemsDtls
                    .Where(d => d.Captureno == Captureno /*&& d.Storeid == User_Store_Id.STORE_ID*/)
                    .ToList();
            }
            else
            {
                details = _context.StoreCheckItemsDtls
                    .Where(d => d.Captureno == Captureno)
                    .ToList();
            }

            var header = _context.StoreCheckItemsHds
                .Where(d => d.Captureno == Captureno)
                .ToList();

            var CheckItem_Examined = _context.StoreCheckItemsCheckDtls
                .Where(d => d.CaptureNo == Captureno)
                .ToList();

            long? cc = CheckItem_Examined.Count > 0 ? 1 : 0;

            for (int i = 0; i < details.Count; i++)
            {
                var code = int.Parse(details[i].Result);
                var itm_name = _context.CommdivViews
                    .Where(a => a.ItemCode == details[i].Itemno.ToString())
                    .ToList();

                // تحقق من وجود عناصر في itm_name قبل الوصول إلى itm_name[0]
                if (itm_name.Count > 0)
                {
                    details[i].Itemname = itm_name[0].FullName.ToString();
                }
                else
                {
                    details[i].Itemname = "Unknown Item"; // قيمة افتراضية في حال عدم وجود عنصر
                }

                var itm_status = _context.OrdersLookupTables
                    .Where(a => a.Type == 11 && a.Code == code)
                    .ToList();

                // تحقق من وجود عناصر في itm_status قبل الوصول إلى itm_status[0]
                if (itm_status.Count > 0)
                {
                    details[i].Result = itm_status[0].Descertion;
                    details[i].Resultid = itm_status[0].Code;
                }
                else
                {
                    details[i].Result = "Unknown Status"; // قيمة افتراضية في حال عدم وجود عنصر
                    details[i].Resultid = null; // تعيينه إلى null
                }

                details[i].CheckItem_Examined = cc;
            }

            return Json(details);
        }



        [HttpPost]
        public JsonResult GetData1(string Barcode, long Storeid, long Comp_No, string itemo)
        {
            if (Barcode != null && Barcode.Length >= 8)
            {
                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo }).Where(m => m.Barcode == Barcode || m.ItemCode == Barcode).Max(d => d.AgrmntNo);
                if (Comp_No == 0)
                {
                    Comp_No = _context.CommdivViews.Select(o => new { o.Barcode, o.AgrmntCompCode, o.ItemCode }).Where(m => m.Barcode == Barcode || m.ItemCode == Barcode).Max(d => d.AgrmntCompCode);

                }
                //var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode, o.CompName, o.COST_PRICE,o.BrandName,o.VolumeCapicity,o.VolumeUnit,o.Country,o.StoreNo }).Where(m => m.Barcode == Barcode || m.ItemCode== Barcode && m.AgrmntNo == _AggNo && m.AgrmntCompCode == Comp_No).OrderByDescending(r=>r.AgrmntNo).FirstOrDefault();

                //var _stor = _context.ItemsTotalTransactions.Select(o => new { o.Storeid, o.ItemNo }).Where(m => m.ItemNo == itemo).FirstOrDefault();


                var _stor = _context.ItemsTotalTransactions.Select(o => new { o.Storeid, o.ItemNo }).Where(m => m.ItemNo == itemo).FirstOrDefault();


                var _Item = (from d in _context.ItemsTotalTransactions
                             join h in _context.CommdivViews on d.ItemNo equals h.ItemCode
                             where h.Barcode == Barcode || h.ItemCode == Barcode && h.AgrmntNo == _AggNo && h.AgrmntCompCode == Comp_No
                             select new
                             {
                                 FullName = h.FullName,
                                 ItemCode = h.ItemCode,
                                 ItemSalesPrice = h.ItemSalesPrice,
                                 Barcode = h.Barcode,
                                 AgrmntNo = h.AgrmntNo,
                                 AgrmntCompCode = h.AgrmntCompCode,
                                 CompName = h.CompName,
                                 COST_PRICE = h.COST_PRICE,
                                 BrandName = h.BrandName,
                                 Storeid = d.Storeid,
                                 VolumeCapicity = h.VolumeCapicity,
                                 VolumeUnit = h.VolumeUnit,
                                 Country = h.Country,
                                 ItemNo = d.ItemNo,


                             }).Where(m => m.Barcode == Barcode).Distinct().ToList();
                CommdivView _Item2 = new CommdivView();

                if (_Item.Count() == 0)
                {
                    _Item2 = _context.CommdivViews.Where(m => m.Barcode == Barcode || m.ItemCode == Barcode && m.AgrmntNo == _AggNo && m.AgrmntCompCode == Comp_No).OrderByDescending(r => r.AgrmntNo).FirstOrDefault();


                }







                if (_Item.Count() > 0)
                {
                    return new JsonResult(_Item.ToList());
                }
                else if (_Item2.ItemCode != null)
                {
                    return new JsonResult(_Item2);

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
        [HttpGet]
        public IActionResult GetItemDetails1(string itemNo)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(itemNo))
                {
                    return Json(new { error = "يرجى إدخال باركود أو رقم المادة" });
                }

                var itemDetails = (from Item in _context.Items
                                   join itmBarcode in _context.ItemBarcodes on Item.ItemCode equals itmBarcode.ItemCode into itemBarcodes
                                   from itmBarcode in itemBarcodes.DefaultIfEmpty()
                                   where itmBarcode.Barcode == itemNo || Item.ItemCode == itemNo
                                   select new
                                   {
                                       ITEM_NO = Item.ItemCode,
                                       SHORT_NAME = Item.ShortName,
                                       BARCODE = itmBarcode != null ? itmBarcode.Barcode : null
                                   }).ToList();

                if (!itemDetails.Any())
                {
                    return Json(new { error = "لم يتم العثور على بيانات للمادة المدخلة" });

                }

                return Json(itemDetails);

            }
            catch (Exception ex)
            {

                return Json(new { error = "لم يتم العثور على بيانات للمادة المدخلة" + ex.InnerException.ToString().ToString() }); ;
            }

        }


        [HttpGet]
        public IActionResult GetItemDetails(string itemNo, string agreementNo)
        {
            // Check if both itemNo and agreementNo are provided
            if (!string.IsNullOrWhiteSpace(itemNo) && !string.IsNullOrWhiteSpace(agreementNo))
            {
                // Use OracleConnection to execute the custom query
                using (var connection = new OracleConnection(_configuration.GetConnectionString("DefaultConnection")))
                {
                    connection.Open();
                    using (var command = new OracleCommand("SELECT ARMYINV.CAL_DIFF(:p_stno, :p_linkno) FROM dual", connection))
                    {
                        command.Parameters.Add(":p_stno", OracleDbType.Varchar2).Value = itemNo;
                        command.Parameters.Add(":p_linkno", OracleDbType.Varchar2).Value = agreementNo;

                        var quantity = command.ExecuteScalar();

                        // Prepare the result object
                        var result = new
                        {
                            ITEM_NO = itemNo,
                            QUANTITY = quantity?.ToString() ?? "0"
                        };

                        return Json(result);
                    }
                }
            }

            // Return error if required parameters are missing
            return Json(new { error = "يرجى إدخال رقم المادة ورقم الاتفاقية" });
        }


        public JsonResult GetData2(string Barcode, long Storeid, string itemo)
        {
            if (Barcode != null && Barcode.Length >= 8)
            {

                //var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode, o.CompName, o.COST_PRICE,o.BrandName,o.VolumeCapicity,o.VolumeUnit,o.Country,o.StoreNo }).Where(m => m.Barcode == Barcode || m.ItemCode== Barcode && m.AgrmntNo == _AggNo && m.AgrmntCompCode == Comp_No).OrderByDescending(r=>r.AgrmntNo).FirstOrDefault();

                //var _stor = _context.ItemsTotalTransactions.Select(o => new { o.Storeid, o.ItemNo }).Where(m => m.ItemNo == itemo).FirstOrDefault();


                var _stor = _context.ItemsTotalTransactions.Select(o => new { o.Storeid, o.ItemNo }).Where(m => m.ItemNo == itemo).FirstOrDefault();


                var _Item = (from d in _context.ItemsTotalTransactions
                             join h in _context.CommdivViews on d.ItemNo equals h.ItemCode
                             where h.Barcode == Barcode || h.ItemCode == Barcode
                             select new
                             {
                                 FullName = h.FullName,
                                 ItemCode = h.ItemCode,
                                 ItemSalesPrice = h.ItemSalesPrice,
                                 Barcode = h.Barcode,
                                 AgrmntNo = h.AgrmntNo,
                                 AgrmntCompCode = h.AgrmntCompCode,
                                 CompName = h.CompName,
                                 COST_PRICE = h.COST_PRICE,
                                 BrandName = h.BrandName,
                                 Storeid = d.Storeid,
                                 VolumeCapicity = h.VolumeCapicity,
                                 VolumeUnit = h.VolumeUnit,
                                 Country = h.Country,
                                 ItemNo = d.ItemNo,


                             }).Where(m => m.Barcode == Barcode).Distinct().ToList();
                CommdivView _Item2 = new CommdivView();










                if (_Item.Count() > 0)
                {
                    return new JsonResult(_Item.ToList());
                }
                else if (_Item2.ItemCode != null)
                {
                    return new JsonResult(_Item2);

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
        public void EDT()
        {
            StoreCheckItemsHd ed = _context.StoreCheckItemsHds.Where(f => f.Flag == -1).FirstOrDefault();
            if (ed == null)
            {
                throw new Exception("");
            }
            ed.Flag = 0;
            _context.Update(ed);
            _context.SaveChanges();


        }


        public async Task<IActionResult> GetLastSequenceValue()
        {
            try
            {
                using (var connection = _context.Database.GetDbConnection())
                {
                    await connection.OpenAsync();
                    using (var command = connection.CreateCommand())
                    {
                        command.CommandText = "SELECT last_number FROM user_sequences WHERE sequence_name = 'STORE_CHECK_ITEMS_CAPTURENO'";

                        var lastNumber = await command.ExecuteScalarAsync();

                        return Json(new { success = true, lastNumber });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.InnerException.ToString() });
            }
        }








        [HttpPost]
        public async Task<IActionResult> DeleteSupply(long captureNo)
        {
            try
            {
                // التحقق من وجود BatchNo
                var itemsWithBatchNo = await _context.StoreCheckItemsDtls
                    .Where(d => d.Captureno == captureNo && !string.IsNullOrEmpty(d.BatchNo))
                    .Select(d => new { d.Itemno, d.BatchNo })
                    .ToListAsync();

                if (itemsWithBatchNo.Any())
                {
                    // تجميع أرقام المواد التي لديها BatchNo
                    var itemsList = string.Join(", ", itemsWithBatchNo.Select(i => $"المادة رقم: {i.Itemno} (رقم التشغيلة: {i.BatchNo})"));
                    return Json(new
                    {
                        success = false,
                        message = $"لا يمكن حذف التوريدة لأنها تحتوي على مواد لديها أرقام تشغيلة:\n{itemsList}"
                    });
                }

                using (var transaction = await _context.Database.BeginTransactionAsync())
                {
                    try
                    {
                        // حذف السجلات من StoreCheckItemsDtl أولاً (الجدول الفرعي)
                        var detailsToDelete = await _context.StoreCheckItemsDtls
                            .Where(d => d.Captureno == captureNo)
                            .ToListAsync();

                        _context.StoreCheckItemsDtls.RemoveRange(detailsToDelete);

                        // حذف السجل الرئيسي من StoreCheckItemsHd
                        var headerToDelete = await _context.StoreCheckItemsHds
                            .FirstOrDefaultAsync(h => h.Captureno == captureNo);

                        if (headerToDelete != null)
                        {
                            _context.StoreCheckItemsHds.Remove(headerToDelete);
                        }

                        await _context.SaveChangesAsync();
                        await transaction.CommitAsync();

                        return Json(new { success = true });
                    }
                    catch (Exception)
                    {
                        await transaction.RollbackAsync();
                        throw;
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.InnerException.ToString() });
            }
        }


        [HttpPost]
        public IActionResult Edit_check_flag(Int64 cap, StoreCheckItemsHd MHD, Mixed_Check_Hd_Dtl DTL)
        {


            //StoreCheckItemsHd edt_flag = _context.StoreCheckItemsHds.Where(f => f.Flag==0).FirstOrDefault();
            StoreCheckItemsHd flag_update = _context.StoreCheckItemsHds.FirstOrDefault(x => x.Captureno == x.Captureno && x.Flag == 0);

            if (flag_update != null)
            {

                flag_update.Flag = 1;
                //throw new Exception("");
            }
            //edt_flag.Flag = 1;

            priceupdate(DTL);
            _context.Update(flag_update);
            _context.SaveChanges();

            return Json(new { success = true, message = "تم الحفظ بنجاح" });
            //return View("Mixed_Check_Hd_Dtl", Get_Header_Details_Companies1(DTL));

        }
        public void priceupdate(Mixed_Check_Hd_Dtl DTL)
        {





            OracleDataReader dr;

            string mainstr = "select ITEMNO ,ITEMQTY ,COST_PRICE,STORE_ID from   STORE_CHECK_ITEMS_HD,STORE_CHECK_ITEMS_DTL " +
                " where STORE_CHECK_ITEMS_HD.CAPTURENO= STORE_CHECK_ITEMS_DTL.CAPTURENO and FLAG =0";
            OracleCommand cmdmain = new OracleCommand();

            int newcount = 0;
            int storeid = 0;
            int countmarket = 0;
            decimal salepurchase = 0;
            decimal saleprice = 0;
            int saletax1 = 0;
            decimal salepriceupdate = 0;
            string itemno = "";
            int countstore = 0;
            try
            {


                {


                    OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                    using (constr)
                    {
                        //\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\
                        OracleCommand cmd = new OracleCommand();
                        OracleCommand cmd1 = new OracleCommand();
                        OracleCommand cmd2 = new OracleCommand();
                        OracleCommand cmd3 = new OracleCommand();
                        OracleCommand cmd4 = new OracleCommand();
                        OracleCommand cmd5 = new OracleCommand();
                        OracleCommand cmd6 = new OracleCommand();
                        OracleCommand cmd7 = new OracleCommand();
                        //\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\
                        constr.Open();
                        cmdmain.Connection = constr;
                        cmdmain.CommandText = mainstr;
                        cmdmain.CommandType = CommandType.Text;

                        dr = cmdmain.ExecuteReader();

                        ///////////////////////////////////////////
                        ///
                        ///////////////////////////////////////////
                        while (dr.Read())
                        {
                            storeid = int.Parse(dr["STORE_ID"].ToString());
                            int counti2 = int.Parse(dr["ITEMQTY"].ToString());
                            if (counti2 != 0)
                            {


                                if (storeid == 1000)
                                {


                                    itemno = (dr["ITEMNO"].ToString());
                                    decimal SALENEWPUR = decimal.Parse(dr["COST_PRICE"].ToString());
                                    decimal counti = decimal.Parse(dr["ITEMQTY"].ToString());
                                    string sqlCommandcount = "select count(*) from ITEMS_TOTAL_TRANSACTION where ITEM_NO ='" + itemno + "' and STOREID=" + storeid;
                                    string sqlCommand = "select ITEM_SALE_TAX  from ITEM_PRICE  where ITEM_CODE ='" + itemno + "' and ITEM_PRICE_TYPE=1";
                                    string sqlCommandaqaba = "select ITEM_SALE_TAX  from ITEM_PRICE  where ITEM_CODE ='" + itemno + "' and ITEM_PRICE_TYPE=8";
                                    string sqlCommand1 = "select ITEM_PURCAHSE_PRICE from AGREEMENT_ITEMS ,AGREEMENTS" +
                                                    " where AGREEMENT_ITEMS.AGRMNT_NO = AGREEMENTS.AGRMNT_NO and ITEM_CODE ='" + itemno + "'" +
                                                    " and AGRMNT_END_DATE >= sysdate ";
                                    string sqlCommand2 = "select  ITEM_SALE_PRICE  from ITEM_PRICE  where ITEM_CODE ='" + itemno + "' and ITEM_PRICE_TYPE=1 ";
                                    string sqlCommandaqaba2 = "select  ITEM_SALE_PRICE  from ITEM_PRICE  where ITEM_CODE ='" + itemno + "' and ITEM_PRICE_TYPE=8 ";
                                    string sqlCommand3 = "select \"الصافي\" from TALABAT_ALL_STOCK where ITEM_NO ='" + itemno + "'";
                                    ///////////////////////////////////////////


                                    cmd.Connection = constr;
                                    cmd.CommandText = sqlCommand;
                                    cmd.CommandType = CommandType.Text;

                                    cmd1.Connection = constr;
                                    cmd1.CommandText = sqlCommand1;
                                    cmd1.CommandType = CommandType.Text;

                                    cmd2.Connection = constr;
                                    cmd2.CommandText = sqlCommand2;
                                    cmd2.CommandType = CommandType.Text;

                                    cmd3.Connection = constr;
                                    cmd3.CommandText = sqlCommand3;
                                    cmd3.CommandType = CommandType.Text;

                                    cmd6.Connection = constr;
                                    cmd6.CommandText = sqlCommandcount;
                                    cmd6.CommandType = CommandType.Text;
                                    /////////////////////////////////////////////////////////
                                    //\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\
                                    saletax1 = int.Parse(cmd.ExecuteScalar().ToString());
                                    salepurchase = decimal.Parse(cmd1.ExecuteScalar().ToString());
                                    saleprice = decimal.Parse(cmd2.ExecuteScalar().ToString());
                                    countmarket = int.Parse(cmd3.ExecuteScalar().ToString());
                                    countstore = int.Parse(cmd6.ExecuteScalar().ToString());
                                    //\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\\

                                    decimal saletax = (decimal)saletax1 / 100;
                                    decimal saletax2 = (decimal)saletax1 / 100;
                                    saletax = 1 + saletax;


                                    decimal resu1 = counti * SALENEWPUR * (saletax);
                                    string formattedResult = resu1.ToString("F3");
                                    decimal result2 = countmarket * salepurchase * saletax;
                                    string formattedResult1 = result2.ToString("F3");
                                    decimal PROFIT = saleprice - (salepurchase * saletax);
                                    string formattedResult2 = PROFIT.ToString("F3");
                                    salepriceupdate = ((resu1 + result2) / (counti + countmarket)) + PROFIT;
                                    string formattedResult3 = salepriceupdate.ToString("F3");
                                    decimal aqaba1 = decimal.Parse(formattedResult3);
                                    decimal aqababa2 = (decimal)aqaba1 * saletax2;
                                    aqababa2 = aqaba1 - aqababa2;

                                    /////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                                    try
                                    {


                                        /////////////////////////////////////////////UPDATE PRICE//////////////////////
                                        string sqlCommand4 = "UPDATE ITEM_PRICE SET ITEM_SALE_PRICE=" + formattedResult3 + " ,ITEM_NEW_PRICE=" + saleprice + " WHERE ITEM_CODE='" + itemno + "' AND ITEM_PRICE_TYPE=1";
                                        string sqlCommandaqaba1 = "UPDATE ITEM_PRICE SET ITEM_SALE_PRICE=" + aqababa2 + " ,ITEM_NEW_PRICE=" + aqababa2 + " WHERE ITEM_CODE='" + itemno + "' AND ITEM_PRICE_TYPE=8";

                                        cmd4.Connection = constr;
                                        cmd4.CommandText = sqlCommand4;
                                        cmd4.CommandType = CommandType.Text;
                                        cmd5.Connection = constr;
                                        cmd5.CommandText = sqlCommandaqaba1;
                                        cmd5.CommandType = CommandType.Text;
                                        OracleTransaction transaction = null;

                                        // بدء العملية الدفترية
                                        transaction = constr.BeginTransaction();
                                        cmd4.ExecuteNonQuery();
                                        cmd5.ExecuteNonQuery();
                                        transaction.Commit();
                                        string sqlstrinsert = "";
                                        if (countstore == 0)
                                        {
                                            sqlstrinsert = "insert into ITEMS_TOTAL_TRANSACTION (ITEM_NO,ORIGINAL_QTY,DAMAGED_QTY,NET_QTY,LIMIT_QTY,TRANS,STOREID)" +
                                                " values ('" + itemno + "'," + counti + "," + 0 + "," + counti + "," + 250 + "," + counti + "," + storeid + ")";
                                        }
                                        else
                                        {
                                            sqlstrinsert = "update ITEMS_TOTAL_TRANSACTION set NET_QTY=NET_QTY+" + counti + " where STOREID=" + storeid + " and " +
                                                " ITEM_NO='" + itemno + "'";

                                        }
                                        cmd6.Connection = constr;
                                        cmd6.CommandText = sqlstrinsert;
                                        cmd6.CommandType = CommandType.Text;
                                        cmd6.ExecuteNonQuery();
                                    }
                                    catch (Exception)
                                    {

                                        throw;
                                    }
                                }
                            }
                        }
                        constr.Close();
                    }


                }
            }
            catch (Exception)
            {

                throw;
            }

        }

        [HttpPost]
        public IActionResult Edit_check_flag2(Int64 cap, StoreCheckItemsHd MHD, Mixed_Check_Hd_Dtl DTL)
        {

            var curr_flag = 0;
            var make_flag = 0;

            if (User.IsInRole("supply_inv"))
            {
                curr_flag = 1;
                make_flag = 2;
            }
            else if (User.IsInRole("superviser_store"))
            {
                curr_flag = 2;
                make_flag = 3;

            }
            else
            {
                curr_flag = 0;
                make_flag = 0;

            }

            //StoreCheckItemsHd edt_flag = _context.StoreCheckItemsHds.Where(f => f.Flag==0).FirstOrDefault();
            StoreCheckItemsHd flag_update = _context.StoreCheckItemsHds.FirstOrDefault(x => x.Captureno == cap && x.Flag == curr_flag);
            //var flag_update1 = _context.StoreCheckItemsHds.Select(o => new { o.Captureno, o.Flag }).Where(m => m.Captureno == m.Captureno && m.Flag == 0).SingleOrDefault();

            if (flag_update != null)
            {

                flag_update.Flag = make_flag;
                //throw new Exception("");
            }
            //edt_flag.Flag = 1;

            _context.Update(flag_update);





            return RedirectToAction("store_check_accept", "MarketBranchHds");

        }



        [HttpPost]
        public JsonResult GetMaxCap()
        {
            try
            {

                Max = long.Parse(_context.StoreCheckItemsHds.Where(m => m.Flag == 0).Max(o => o.Captureno).ToString());
                if (Max.ToString().Length > 0)
                {
                    return new JsonResult(Max);
                }
                else
                {
                    return Json(1);
                    //return Json(1, System.Web.Mvc.JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {

                return Json(1);
            }
        }



        //try
        //{
        //    OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
        //    using (constr)
        //    {
        //        OracleCommand cmd = new OracleCommand();
        //        constr.Open();
        //        cmd.Connection = constr;
        //        cmd.CommandText = "select STORE_CHECK_ITEMS_CAPTURENO.nextval from dual";
        //        cmd.CommandType = CommandType.Text;
        //        var cc = cmd.ExecuteReader()
        //;
        //        while (cc.Read())
        //        {
        //            Max = long.Parse(cc[0].ToString());
        //        }
        //        constr.Close();
        //        _context.SaveChanges();

        //        if (Max.ToString().Length > 0)
        //        {
        //            return new JsonResult(Max + 1);
        //        }
        //        else
        //        {
        //            return Json(1);
        //            //return Json(1, System.Web.Mvc.JsonRequestBehavior.AllowGet);
        //        }
        //    }
        //}
        //catch (Exception ex)
        //{

        //    return Json(1);

        //}





        public IActionResult Edit_Flag(Int64 order, Mixed_Header_Details MHD)
        {


            MarketBranchHd MHD2 = _context.MarketBranchHds.Where(f => f.OrderNo == order).FirstOrDefault();
            if (MHD2 == null)
            {
                throw new Exception("");
            }
            MHD2.Flag = 1;
            MHD2.ModifiedDate = DateTime.Now;
            MHD2.ModifiedUser = HttpContext.User.Identity.Name;
            //_context.Update(marketBranchHd);
            _context.SaveChanges();
            //---------------------------------------------
            return View("Create", Get_Header_Details(MHD));

        }
        [HttpPost]
        public JsonResult GetUserBranch1()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            long BRANCHID = long.Parse(username.BRANCHID.ToString());
            var MarketDetails = _context.OrdersMarkets.Select(o => new { o.MarketName, o.MarketId }).Where(x => x.MarketId == BRANCHID).ToList();
            string MarketName = MarketDetails.Select(o => o.MarketName).ToString();
            return new JsonResult(MarketDetails);

        }

        public JsonResult GetCurr_Status(int type, int code)
        {
            var _Status = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(x => x.Code == code && x.Type == type).OrderBy(v => v.Type);

            return new JsonResult(_Status);

        }

        public Int64 GetUserBranch()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            ViewBag.Branch_id = username.BRANCHID.ToString();
            return (Int64.Parse(username.BRANCHID.ToString()));

        }
        public Mixed_Header_Details Get_Header_Details(Mixed_Header_Details MHD)
        {
            var _Companies2 = _context.CommdivViews.Select(o => new { o.CompName, o.AgrmntCompCode }).OrderBy(v => v.CompName).Distinct();
            ViewBag.CompNo = new SelectList(_Companies2, "AgrmntCompCode", "CompName");


            List<MarketBranchDtl> query = (from d in _context.MarketBranchDtls
                                           join h in _context.MarketBranchHds on d.OrderNo equals h.OrderNo
                                           where h.Flag == 0
                                           select d).ToList();

            var model = new Mixed_Header_Details()
            {

                Header_Collection = _context.MarketBranchHds.Where(c => c.Flag == 0).ToList(),
                Details_Collection = query.AsEnumerable(),
                itemstatus = _context.Items.Where(c => c.ITEMSSTATUS == 0).ToList(),
                EnteredQty = MHD.ItemQty // تعيين قيمة EnteredQty بقيمة الكمية المدخلة
            };
            return (model);

        }

        //public Mixed_Check_Hd_Dtl Get_Header_Details_Companies(Mixed_Header_Details MHD, int type, int code)
        //{
        //    var _Companies2 = _context.CommdivViews.Select(o => new { o.CompName, o.AgrmntCompCode }).OrderBy(v => v.CompName).Distinct();
        //    ViewBag.CompNo = new SelectList(_Companies2, "AgrmntCompCode", "CompName");

        //    var _SupplyType = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(r => r.Type == 11 && r.Code != 0).OrderBy(v => v.Code).Distinct();
        //    ViewBag.SupplyType = new SelectList(_SupplyType, "Code", "Descertion");

        //    var _resulttype = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(r => r.Type == 12 && r.Code != 0).OrderBy(v => v.Code).Distinct();
        //    ViewBag.resulttype = new SelectList(_resulttype, "Code", "Descertion");

        //    var SupplySubject = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(r => r.Type == 14 && r.Code != 0).OrderBy(v => v.Code).Distinct();
        //    ViewBag.SupplySubject = new SelectList(SupplySubject, "Code", "Descertion");


        //    var store = _context.ItemsTotalTransactions.Select(o => new { o.Storeid }).Distinct();
        //    ViewBag.store = new SelectList(store, "Storeid");

        //    var _Status = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(x => x.Code == code && x.Type == type).OrderBy(v => v.Type);
        //    List<StoreCheckItemsDtl> query = (from i in _context.StoreCheckItemsDtls
        //                                      join h in _context.StoreCheckItemsHds on i.Captureno equals h.Captureno
        //                                      where h.Flag == 0
        //                                      select i).ToList();
        //    var model = new Mixed_Check_Hd_Dtl()
        //    {

        //        HdR_Collection = _context.StoreCheckItemsHds.Where(c => c.Flag == 0).ToList(),
        //        DTLS_Collection = query.AsEnumerable(),
        //        OrdersLookupTables = _context.OrdersLookupTables.Where(r => r.Type == 11 && r.Code != 0).OrderByDescending(c => c.Code).ToList(),
        //        CommdivViews = _context.CommdivViews.ToList()

        //    };
        //    return model;


        //}
        public Mixed_Check_Hd_Dtl Get_Header_Details_Companies(Mixed_Header_Details MHD, int type, int code)
        {
            var _Companies2 = _context.CommdivViews.Select(o => new { o.CompName, o.AgrmntCompCode }).OrderBy(v => v.CompName).Distinct();
            ViewBag.CompNo = new SelectList(_Companies2, "AgrmntCompCode", "CompName");

            var _SupplyType = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(r => r.Type == 11 && r.Code != 0).OrderBy(v => v.Code).Distinct();
            ViewBag.SupplyType = new SelectList(_SupplyType, "Code", "Descertion");

            var _resulttype = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(r => r.Type == 12 && r.Code != 0).OrderBy(v => v.Code).Distinct();
            ViewBag.resulttype = new SelectList(_resulttype, "Code", "Descertion");

            var SupplySubject = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(r => r.Type == 14 && r.Code == 1).OrderBy(v => v.Code).Distinct();
            ViewBag.SupplySubject = new SelectList(SupplySubject, "Code", "Descertion");


            var store = _context.ItemsTotalTransactions.Select(o => new { o.Storeid }).Distinct();
            ViewBag.store = new SelectList(store, "Storeid");

            var _Status = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(x => x.Code == code && x.Type == type).OrderBy(v => v.Type);
            List<StoreCheckItemsDtl> query = (from i in _context.StoreCheckItemsDtls
                                              join h in _context.StoreCheckItemsHds on i.Captureno equals h.Captureno
                                              where h.Flag == 0
                                              select i).ToList();
            var model = new Mixed_Check_Hd_Dtl()
            {

                HdR_Collection = _context.StoreCheckItemsHds.Where(c => c.Flag == 0).ToList(),
                DTLS_Collection = query.AsEnumerable(),
                OrdersLookupTables = _context.OrdersLookupTables.Where(r => r.Type == 11 && r.Code != 0).OrderByDescending(c => c.Code).ToList(),
                CommdivViews = _context.CommdivViews.ToList()

            };
            return model;


        }
        public Mixed_Check_Hd_Dtl Get_Header_Details_Companies1(Mixed_Check_Hd_Dtl MHD)
        {
            var _Companies2 = _context.CommdivViews.Select(o => new { o.CompName, o.AgrmntCompCode }).OrderBy(v => v.CompName).Distinct();
            ViewBag.CompNo = new SelectList(_Companies2, "AgrmntCompCode", "CompName");

            var _SupplyType = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(r => r.Type == 11 && r.Code != 0).OrderBy(v => v.Code).Distinct();
            ViewBag.SupplyType = new SelectList(_SupplyType, "Code", "Descertion");

            var SupplySubject = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(r => r.Type == 14 && r.Code != 0).OrderBy(v => v.Code).Distinct();
            ViewBag.SupplySubject = new SelectList(SupplySubject, "Code", "Descertion");



            List<StoreCheckItemsDtl> query = (from i in _context.StoreCheckItemsDtls
                                              join h in _context.StoreCheckItemsHds on i.Captureno equals h.Captureno
                                              where h.Flag == 0
                                              select i).ToList();
            var model = new Mixed_Check_Hd_Dtl()
            {

                HdR_Collection = _context.StoreCheckItemsHds.Where(c => c.Flag == 0).ToList(),
                DTLS_Collection = query.AsEnumerable(),
                OrdersLookupTables = _context.OrdersLookupTables.Where(r => r.Type == 11 && r.Code != 0).OrderByDescending(c => c.Code).ToList(),
                CommdivViews = _context.CommdivViews.ToList()

            };
            return model;

        }



        [HttpPost]
        public JsonResult Agreementnumber(long CompCode)
        {
            var _Companies_AggNo = long.Parse(_context.CommdivViews.Select(o => new { o.AgrmntNo, o.AgrmntCompCode, o.AgrmntEndDate }).Where(x => x.AgrmntCompCode == CompCode).Max(o => o.AgrmntNo).ToString());

            return new JsonResult(_Companies_AggNo);

        }
        public JsonResult GetCurr_AggNo(long CompCode)
        {
            var _Companies_AggNo = long.Parse(_context.CommdivViews.Select(o => new { o.AgrmntNo, o.AgrmntCompCode, o.AgrmntEndDate }).Where(x => x.AgrmntCompCode == CompCode).Max(o => o.AgrmntNo).ToString());

            return new JsonResult(_Companies_AggNo);

        }
        public IActionResult Search(DateTime startDate, DateTime endDate)
        {
            var results = _context.StoreCheckItemsHds.Where(x => x.Strdate >= startDate && x.Enddate <= endDate);

            return View(results);
        }

        [Authorize(Roles = "examin_comm,div_head,superviser_store,supply_inv,trade,admin")]
        public IActionResult store_check_accept(Mixed_Header_Details MHD, int type, int code)
        {
            var Userid = User.Identity.GetUserId();
            //var user = userManager.FindByIdAsync(Userid.ToString()).ToString();
            //var role = userManager.GetRolesAsync(user);
            var User_Store_Id = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email, o.STORE_ID }).Where(m => m.Id == Userid).SingleOrDefault();
            ViewData["User_Store_Id"] = User_Store_Id;
            var curr_flag = 0;
            if (User.IsInRole("supply_inv"))
            {
                curr_flag = 1;
            }
            else if (User.IsInRole("superviser_store"))
            {
                curr_flag = 1;

            }
            else if (User.IsInRole("div_head"))
            {
                curr_flag = 1;

            }
            else if (User.IsInRole("examin_comm"))
            {
                curr_flag = 1;

            }
            else if (User.IsInRole("trade"))
            {
                curr_flag = 1;

            }
            else
            {
                curr_flag = 0;

            }


            List<StoreCheckItemsDtl> query = (from i in _context.StoreCheckItemsDtls
                                              join h in _context.StoreCheckItemsHds on i.Captureno equals h.Captureno
                                              where h.Flag == curr_flag
                                              select i).ToList();
            var header = _context.StoreCheckItemsHds.Where(c => c.Flag == curr_flag).OrderByDescending(v => v.Captureno).ToList();

            //for (int i = 0; i < header.Count; i++)
            //{
            //    header[i].STOREID==
            //}
            var model = new Mixed_Check_Hd_Dtl()
            {

                HdR_Collection = header,
                DTLS_Collection = query.AsEnumerable(),
                OrdersLookupTables = _context.OrdersLookupTables.Where(r => r.Type == 2 && r.Code != 0 || r.Type == 11 && r.Code != 0).ToList(),
                CommdivViews = _context.CommdivViews.ToList()
            };




            return View(model);

        }











        //**************************************Export***************************************
        [HttpPost]
        public IActionResult ExporDataToFile()
        {
            var dictioneryexportType = Request.Form.ToDictionary(x => x.Key, x => x.Value.ToString());
            var exportType = dictioneryexportType["Export"];
            var products = GetProductsDetail();
            switch (exportType)
            {
                case "Excel":
                    ExportToExcel(products);
                    break;
                //case "Pdf":
                //    ExportToPdf(products);
                //    break;
                case "Word":
                    ExportToWord(products);
                    break;
                    //case "Csv":
                    //    ExportToCsv(products);
                    //    break;
                    //case "Json":
                    //    ExportToJson(products);
                    //    break;
                    //case "Xml":
                    //    ExportToXML(products);
                    //    break;
                    //case "Text":
                    //    ExportToText(products);
                    //    break;
            }
            return null;
        }
        private void ExportToExcel(DataTable products)
        {
            using (var workbook = new XLWorkbook())
            {

                var worksheet = workbook.Worksheets.Add("Products");
                var currentRow = 1;
                worksheet.Cell(currentRow, 1).Value = "Captureno";
                worksheet.Cell(currentRow, 2).Value = "Description";
                worksheet.Cell(currentRow, 3).Value = "Compname";
                worksheet.Cell(currentRow, 4).Value = "Enterdate";

                for (int i = 0; i < products.Rows.Count; i++)
                {
                    {
                        currentRow++;
                        worksheet.Cell(currentRow, 1).Value = products.Rows[i]["Captureno"];
                        worksheet.Cell(currentRow, 2).Value = products.Rows[i]["Description"];
                        worksheet.Cell(currentRow, 3).Value = products.Rows[i]["Compname"];
                        worksheet.Cell(currentRow, 4).Value = products.Rows[i]["Enterdate"];

                    }
                }
                using var stream = new MemoryStream();
                workbook.SaveAs(stream);
                var content = stream.ToArray();
                Response.Clear();
                Response.Headers.Add("content-disposition", "attachment;filename=ProductDetails.xls");
                Response.ContentType = "application/xls";
                Response.Body.WriteAsync(content);
                Response.Body.Flush();
            }
        }
        //private void ExportToPdf(DataTable products)
        //{

        //    if (products.Rows.Count > 0)
        //    {
        //        int pdfRowIndex = 1;
        //        string filename = "ProductDetails-" + DateTime.Now.ToString("dd-MM-yyyy hh_mm_s_tt");
        //        string filepath = MapPath("\\") + "" + filename + ".pdf";
        //        Document document = new Document(PageSize.A4, 5f, 5f, 10f, 10f);
        //        FileStream fs = new FileStream(filepath, FileMode.Create);
        //        PdfWriter writer = PdfWriter.GetInstance(document, fs);
        //        document.Open();

        //        Font font1 = FontFactory.GetFont(FontFactory.COURIER_BOLD, 10);
        //        Font font2 = FontFactory.GetFont(FontFactory.COURIER, 8);

        //        float[] columnDefinitionSize = { 2F, 5F, 2F, 5F };
        //        PdfPTable table;
        //        PdfPCell cell;

        //        table = new PdfPTable(columnDefinitionSize)
        //        {
        //            WidthPercentage = 100
        //        };

        //        cell = new PdfPCell
        //        {
        //            BackgroundColor = new BaseColor(0xC0, 0xC0, 0xC0)
        //        };


        //        table.AddCell(new Phrase("Captureno", font1));
        //        table.AddCell(new Phrase("Description", font1));
        //        table.AddCell(new Phrase("Compname", font1));
        //        table.AddCell(new Phrase("Enterdate", font1));
        //        table.HeaderRows = 1;

        //        foreach (DataRow data in products.Rows)
        //        {
        //            table.AddCell(new Phrase(data["Captureno"].ToString(), font2));
        //            table.AddCell(new Phrase(data["Description"].ToString(), font2));
        //            table.AddCell(new Phrase(data["Compname"].ToString(), font2));
        //            table.AddCell(new Phrase(data["Enterdate"].ToString(), font2));

        //            pdfRowIndex++;
        //        }

        //        document.Add(table);
        //        document.Close();
        //        document.CloseDocument();
        //        document.Dispose();
        //        writer.Close();
        //        writer.Dispose();
        //        fs.Close();
        //        fs.Dispose();

        //        FileStream sourceFile = new FileStream(filepath, FileMode.Open);
        //        float fileSize = 0;
        //        fileSize = sourceFile.Length;
        //        byte[] getContent = new byte[Convert.ToInt32(Math.Truncate(fileSize))];
        //        sourceFile.Read(getContent, 0, Convert.ToInt32(sourceFile.Length));
        //        sourceFile.Close();
        //        Response.Clear();
        //        Response.Headers.Clear();
        //        Response.ContentType = "application/pdf";
        //        Response.Headers.Add("Content-Length", getContent.Length.ToString());
        //        Response.Headers.Add("Content-Disposition", "attachment; filename=" + filename + ".pdf;");
        //        Response.Body.WriteAsync(getContent);
        //        Response.Body.Flush();
        //    }
        //}
        private void ExportToWord(DataTable products)
        {
            DataTable dtProduct = GetProductsDetail();

            if (dtProduct.Rows.Count > 0)
            {
                StringBuilder sbDocumentBody = new StringBuilder();

                sbDocumentBody.Append("<table width=\"100%\" style=\"background-color:#ffffff;\">");
                if (dtProduct.Rows.Count > 0)
                {
                    sbDocumentBody.Append("<tr><td>");
                    sbDocumentBody.Append("<table width=\"600\" cellpadding=0 cellspacing=0 style=\"border: 1px solid gray;\">");

                    // Add Column Headers dynamically from datatable
                    sbDocumentBody.Append("<tr>");
                    for (int i = 0; i < dtProduct.Columns.Count; i++)
                    {
                        sbDocumentBody.Append("<td class=\"Header\" width=\"120\" style=\"border: 1px solid gray; text-align:center; font-family:Verdana; font-size:12px; font-weight:bold;\">" + dtProduct.Columns[i].ToString().Replace(".", "<br>") + "</td>");
                    }
                    sbDocumentBody.Append("</tr>");

                    // Add Data Rows dynamically from datatable
                    for (int i = 0; i < dtProduct.Rows.Count; i++)
                    {
                        sbDocumentBody.Append("<tr>");
                        for (int j = 0; j < dtProduct.Columns.Count; j++)
                        {
                            sbDocumentBody.Append("<td class=\"Content\"style=\"border: 1px solid gray;\">" + dtProduct.Rows[i][j].ToString() + "</td>");
                        }
                        sbDocumentBody.Append("</tr>");
                    }
                    sbDocumentBody.Append("</table>");
                    sbDocumentBody.Append("</td></tr></table>");
                }
                byte[] byteArray = ASCIIEncoding.ASCII.GetBytes(sbDocumentBody.ToString());

                Response.Clear();
                Response.Headers.Add("Content-Type", "application/msword");
                Response.Headers.Add("Content-disposition", "attachment; filename=ProductDetails.doc");
                Response.Body.WriteAsync(byteArray);
                Response.Body.FlushAsync();
            }
        }
        private DataTable GetProductsDetail()
        {
            List<StoreCheckItemsDtl> query = (from i in _context.StoreCheckItemsDtls
                                              join h in _context.StoreCheckItemsHds on i.Captureno equals h.Captureno
                                              where h.Flag == 1
                                              select i).ToList();

            var model = new Mixed_Check_Hd_Dtl()
            {
                HdR_Collection = _context.StoreCheckItemsHds.Where(c => c.Flag == 1).OrderByDescending(v => v.Captureno).ToList(),
                DTLS_Collection = query.AsEnumerable(),
            };




            DataTable dtProduct = new DataTable("ProductDetails");
            dtProduct.Columns.AddRange(new DataColumn[4] { new DataColumn("Captureno"),
                                            new DataColumn("Description"),
                                            new DataColumn("Compname"),
                                            new DataColumn("Enterdate")
            });
            foreach (var product in model.HdR_Collection)
            {
                dtProduct.Rows.Add(product.Captureno, product.Description, product.Compname, product.Enterdate);
            }

            return dtProduct;
        }


        //private void ExportToJson(DataTable products)
        //{
        //    var listProduct = (from DataRow row in products.Rows

        //                       select new ElDstpOrderHd()
        //                       {
        //                           DstpSrl = row["ProductID"] != null ? Convert.ToInt32(row["ProductID"]) : 0,
        //                           Market_name = Convert.ToString(row["ProductName"]),
        //                           DstpItemsNo = row["Price"] != null ? Convert.ToInt32(row["Price"]) : 0,
        //                           DstpItemDesc = Convert.ToString(row["ProductDescription"])
        //                       }).ToList();
        //    string jsonProductList = new JavaScriptSerializer().Serialize(listProduct);
        //    byte[] byteArray = ASCIIEncoding.ASCII.GetBytes(jsonProductList);

        //    Response.Clear();
        //    Response.Headers.Clear();
        //    Response.ContentType = "application/json";
        //    Response.Headers.Add("Content-Length", jsonProductList.Length.ToString());
        //    Response.Headers.Add("Content-Disposition", "attachment; filename=ProductDetails.json;");
        //    Response.Body.WriteAsync(byteArray);
        //    Response.Body.FlushAsync();
        //}
        //private void ExportToXML(DataTable products)
        //{
        //    var listProduct = (from DataRow row in products.Rows

        //                       select new ElDstpOrderHd()
        //                       {
        //                           DstpSrl = row["ProductID"] != null ? Convert.ToInt32(row["ProductID"]) : 0,
        //                           Market_name = Convert.ToString(row["ProductName"]),
        //                           DstpItemsNo = row["Price"] != null ? Convert.ToInt32(row["Price"]) : 0,
        //                           DstpItemDesc = Convert.ToString(row["ProductDescription"])
        //                       }).ToList();
        //    XmlDocument xml = new XmlDocument();
        //    XmlElement root = xml.CreateElement("Products");
        //    xml.AppendChild(root);
        //    foreach (var product in listProduct)
        //    {
        //        XmlElement child = xml.CreateElement("Product");
        //        child.SetAttribute("ProductID", product.DstpSrl.ToString());
        //        child.SetAttribute("ProductName", product.Market_name);
        //        child.SetAttribute("Price", product.DstpItemsNo.ToString());
        //        child.SetAttribute("ProductDescription", product.DstpItemDesc);
        //        root.AppendChild(child);
        //    }
        //    byte[] byteArray = ASCIIEncoding.ASCII.GetBytes(xml.OuterXml.ToString());

        //    Response.Clear();
        //    Response.Headers.Clear();
        //    Response.ContentType = "application/xml";
        //    Response.Headers.Add("Content-Disposition", "attachment; filename=ProductDetails.xml;");
        //    Response.Body.WriteAsync(byteArray);
        //    Response.Body.Flush();
        //}
        //private void ExportToText(DataTable products)
        //{
        //    var delimeter = ",";
        //    var lineEndDelimeter = ";";


        //    StringBuilder sb = new StringBuilder();
        //    string Columns = string.Empty;

        //    foreach (DataColumn column in products.Columns)
        //    {
        //        Columns += column.ColumnName + delimeter;
        //    }
        //    sb.Append(Columns.Remove(Columns.Length - 1, 1) + lineEndDelimeter);
        //    foreach (DataRow datarow in products.Rows)
        //    {
        //        string row = string.Empty;
        //        foreach (object items in datarow.ItemArray)
        //        {
        //            row += items.ToString() + delimeter;
        //        }

        //        sb.Append(row.Remove(row.Length - 1, 1) + lineEndDelimeter);
        //    }
        //    byte[] byteArray = ASCIIEncoding.ASCII.GetBytes(sb.ToString());

        //    Response.Clear();
        //    Response.Headers.Clear();
        //    Response.ContentType = "application/Text";
        //    Response.Headers.Add("Content-Disposition", "attachment; filename=ProductDetails.txt;");
        //    Response.Body.WriteAsync(byteArray);
        //    Response.Body.FlushAsync();
        //}
        //private void ExportToCsv(DataTable products)
        //{
        //    StringBuilder sb = new StringBuilder();

        //    IEnumerable<string> columnNames = products.Columns.Cast<DataColumn>().
        //                                      Select(column => column.ColumnName);
        //    sb.AppendLine(string.Join(",", columnNames));

        //    foreach (DataRow row in products.Rows)
        //    {
        //        IEnumerable<string> fields = row.ItemArray.Select(field =>
        //          string.Concat("\"", field.ToString().Replace("\"", "\"\""), "\""));
        //        sb.AppendLine(string.Join(",", fields));
        //    }
        //    byte[] byteArray = ASCIIEncoding.ASCII.GetBytes(sb.ToString());
        //    Response.Clear();
        //    Response.Headers.Add("content-disposition", "attachment;filename=ProductDetails.csv");
        //    Response.ContentType = "application/text";
        //    Response.Body.WriteAsync(byteArray);
        //    Response.Body.Flush();
        //}


        public static string MapPath(string path)
        {
            return Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json");
        }



        //**************************************ruselt***************************************

        [HttpPost]
        public IActionResult update(Mixed_Check_Hd_Dtl DTL, Mixed_Check_Hd_Dtl MHD)
        {
            StoreCheckItemsDtl result_update = _context.StoreCheckItemsDtls.FirstOrDefault(x => x.Seq == DTL.Seq && x.Captureno == DTL.Captureno && x.BatchNo == DTL.BatchNo);
            if (result_update != null)
            {
                result_update.TEST_RESULT = DTL.TEST_RESULT;
                result_update.RESULT_BOOKNO = DTL.RESULT_BOOKNO;
                result_update.RESULT_NOTE = DTL.RESULT_NOTE;
                result_update.ResultBookDate = DTL.ResultBookDate;

                _context.Update(result_update);
                _context.SaveChanges();

                // Get the corresponding header record
                var header = _context.StoreCheckItemsHds.FirstOrDefault(h => h.Captureno == result_update.Captureno);

                if (header != null)
                {
                    // Check conditions and perform operations هاي لازم تتغير لـ TEST_RESULT  == 1
                    if (result_update.TEST_RESULT == 1 && result_update.Result == "1")
                    {
                        // Add a new row to MOH table
                        DeleteRowFromMOH(result_update.Itemno, header.Aggno ?? 0, header.Captureno ?? 0);
                    }

                    //if (result_update.TEST_RESULT == 2 && result_update.Result == "1")
                    //{
                    //    // Delete the previously added row from MOH table
                    //    AddRowToMOH(result_update, header);
                    //}
                    if (result_update.TEST_RESULT == 2 && result_update.Result == "1")
                    {
                        // Add a new row to MOH table
                        AddRowToMOH(result_update, header);
                    }

                    if (result_update.Result == "2" && result_update.TEST_RESULT == 2)
                    {
                        // Add a new row to MOH table
                        AddRowToMOH(result_update, header);
                    }
                }

                TempData["Message"] = "تم الحفظ بنجاح";
            }
            else
            {
                TempData["Message"] = "رقم التشغيلة مختلف";
            }

            return View("Insert_Result", Get_Header_Detailss(MHD));
        }

        private void AddRowToMOH(StoreCheckItemsDtl dtl, StoreCheckItemsHd hd)
        {
            var item = _context.Items.FirstOrDefault(i => i.ItemCode == dtl.Itemno);
            string itemName = item?.ShortName ?? string.Empty;
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                connection.Open();

                // Fetch AGRMNT_START_DATE and AGRMNT_END_DATE from AGREEMENTS table
                DateTime? agrmntStartDate = null;
                DateTime? agrmntEndDate = null;

                string agreementQuery = @"SELECT AGRMNT_START_DATE, AGRMNT_END_DATE 

                                      FROM AGREEMENTS 

                                      WHERE AGRMNT_NO = :AgreementNo";

                using (OracleCommand agreementCommand = new OracleCommand(agreementQuery, connection))
                {
                    agreementCommand.Parameters.Add(":AgreementNo", OracleDbType.Int64).Value = hd.Aggno ?? 0;

                    using (OracleDataReader reader = agreementCommand.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            //agrmntStartDate = reader.IsDBNull(0) ? (DateTime?)null : reader.GetDateTime(0).Date;
                            agrmntEndDate = reader.IsDBNull(1) ? (DateTime?)null : reader.GetDateTime(1).Date;

                            string agrmntId = reader["AGRMNT_START_DATE"].ToString();
                            DateTime agrmntStartDate1 = DateTime.Parse(agrmntId);

                            // تحويل إلى نص بصيغة التاريخ القصير
                            string shortDate = agrmntStartDate1.ToShortDateString();
                            agrmntEndDate = DateTime.Parse(agrmntId);

                        }
                    }
                }

                string formattedDate = DateTime.Now.ToString("yyyy-MM-dd HH");

                // Check if the row already exists
                string checkExistingQuery = @"SELECT COUNT(*) FROM JEHADJ.MOH 
                                      WHERE J_LINLKNO = :J_LINLKNO 
                                      AND NVL(J_NNN, ' ') = NVL(:J_NNN, ' ') 
                                      AND SYS_MINOR = :SYS_MINOR 
                                      AND JEHAD_NO = :JEHAD_NO";

                int existingRowCount = 0;
                using (OracleCommand checkCommand = new OracleCommand(checkExistingQuery, connection))
                {
                    checkCommand.Parameters.Add(":J_LINLKNO", OracleDbType.Int64).Value = hd.Aggno ?? 0;
                    checkCommand.Parameters.Add(":J_NNN", OracleDbType.Varchar2).Value = dtl.BatchNo ?? (object)DBNull.Value;
                    checkCommand.Parameters.Add(":SYS_MINOR", OracleDbType.Varchar2).Value = dtl.Itemno ?? string.Empty;
                    checkCommand.Parameters.Add(":JEHAD_NO", OracleDbType.Int64).Value = dtl.Captureno;

                    existingRowCount = Convert.ToInt32(checkCommand.ExecuteScalar());
                }

                string upsertQuery;
                if (existingRowCount > 0)
                {
                    // Update existing row
                    upsertQuery = @"UPDATE JEHADJ.MOH 
+                            SET J_SDATE = :J_SDATE, 
+                                J_EXDATE = :J_EXDATE, 
+                                ENTER_DATEE = :ENTER_DATEE, 
+                                SYS_DESC = :SYS_DESC
+                            WHERE J_LINLKNO = :J_LINLKNO 
+                            AND NVL(J_NNN, ' ') = NVL(:J_NNN, ' ')
+                            AND SYS_MINOR = :SYS_MINOR 
+                            AND JEHAD_NO = :JEHAD_NO";
                }
                else
                {
                    // Insert new row
                    upsertQuery = @"INSERT INTO JEHADJ.MOH 
+                            (J_LINLKNO, SYS_MINOR, J_NNN, J_SDATE, J_EXDATE, ENTER_DATEE, SYS_DESC, JEHAD_NO) 
+                            VALUES 
+                            (:J_LINLKNO, :SYS_MINOR, :J_NNN, :J_SDATE, :J_EXDATE, :ENTER_DATEE, :SYS_DESC, :JEHAD_NO)";
                }
                try
                {
                    using (OracleCommand command = new OracleCommand(upsertQuery, connection))
                    {
                        command.Parameters.Add(":J_LINLKNO", OracleDbType.Int64).Value = hd.Aggno ?? 0;
                        command.Parameters.Add(":SYS_MINOR", OracleDbType.Int64).Value = dtl.Itemno ?? string.Empty;
                        command.Parameters.Add(":J_NNN", OracleDbType.Varchar2).Value = dtl.BatchNo ?? (object)DBNull.Value;
                        command.Parameters.Add(":J_SDATE", OracleDbType.Date).Value = agrmntStartDate ?? (object)DBNull.Value;
                        command.Parameters.Add(":J_EXDATE", OracleDbType.Date).Value = agrmntEndDate ?? (object)DBNull.Value;
                        command.Parameters.Add(":ENTER_DATEE", OracleDbType.Varchar2, 20).Value = formattedDate;
                        command.Parameters.Add(":SYS_DESC", OracleDbType.Varchar2).Value = itemName;
                        command.Parameters.Add(":JEHAD_NO", OracleDbType.Int64).Value = dtl.Captureno;

                        command.ExecuteNonQuery();
                    }
                }
                catch (OracleException ex)
                {
                    Console.WriteLine($"Oracle error code: {ex.ErrorCode}");
                    Console.WriteLine($"Oracle error message: {ex.InnerException.ToString()}");
                    // يمكنك طباعة استعلام الإدخال أو المعاملات لمعرفة أي عمود يسبب الخطأ
                    Console.WriteLine($"Query: {upsertQuery}");
                    // قد ترغب أيضًا في طباعة القيم المستخدمة في المعاملات
                }
            }
        }

        private void DeleteRowFromMOH(string itemNo, long aggno, long Captureno)
        {
            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                connection.Open();
                string deleteQuery = "DELETE FROM JEHADJ.MOH WHERE SYS_MINOR = :SYS_MINOR AND J_LINLKNO = :J_LINLKNO AND JEHAD_NO = :JEHAD_NO ";

                using (OracleCommand command = new OracleCommand(deleteQuery, connection))
                {
                    command.Parameters.Add(":SYS_MINOR", OracleDbType.Varchar2).Value = itemNo;
                    command.Parameters.Add(":J_LINLKNO", OracleDbType.Int64).Value = aggno;
                    command.Parameters.Add(":JEHAD_NO", OracleDbType.Int64).Value = Captureno;


                    command.ExecuteNonQuery();
                }
            }
        }
        [HttpPost]
        public IActionResult update1(Mixed_Check_Hd_Dtl DTL, Mixed_Check_Hd_Dtl MHD)
        {
            StoreCheckItemsDtl result_update = _context.StoreCheckItemsDtls.FirstOrDefault(x => x.BatchNo == DTL.BatchNo && x.Itemno == DTL.Itemno);

            if (result_update != null)
            {
                result_update.LAPRESULT = DTL.LAPRESULT;
                result_update.LAPBOOKNO = DTL.LAPBOOKNO;
                result_update.LAPNOTS = DTL.LAPNOTS;

                _context.Update(result_update);
                _context.SaveChanges();

                TempData["Message"] = "تم الحفظ بنجاح";
            }
            else
            {
                TempData["Message"] = "رقم التشغيلة مختلف";
            }

            return View("result", Get_Header_Detailss(MHD)); // Replace with your actual action and controller names
        }





        //public IActionResult result(Mixed_Check_Hd_Dtl MHD)
        //{

        //    return View(Get_Header_Detailss(MHD));

        //}

        public Mixed_Check_Hd_Dtl Get_Header_Detailss(Mixed_Check_Hd_Dtl MHD)
        {

            var _resulttype = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(r => r.Type == 12 && r.Code != 0).OrderBy(v => v.Code).Distinct();
            ViewBag.resulttype = new SelectList(_resulttype, "Code", "Descertion");
            //var _Status = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(x => x.Code == code && x.Type == type).OrderBy(v => v.Type);
            //var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            //ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");
            List<StoreCheckItemsDtl> query = (from d in _context.StoreCheckItemsDtls
                                                  //join h in _context.ElDstpOrderHds on d.DstpDtlSer equals h.DstpSrl
                                                  //where h.Status == status && d.Flag == flag
                                              select d).ToList();

            //List<ElDstpOrderHd> query2 = (from d in _context.ElDstpOrderHds
            //                              join h in _context.ElDstpOrderDtls on d.DstpSrl equals h.DstpDtlSer
            //                              where h.Flag == flag && d.Status == status
            //                              select d).Distinct().ToList();
            var model = new Mixed_Check_Hd_Dtl()
            {
                //ElD_HD_Collection = query2.AsEnumerable(),
                DTLS_Collection = query.AsEnumerable(),
                //Market_Collection = _context.OrdersMarkets.ToList(),
                OrdersLookupTables = _context.OrdersLookupTables.ToList()

            };
            return (model);

        }

        public IActionResult result(Mixed_Check_Hd_Dtl MHD, int type, int code)
        {
            return View("result", Get_Header_Detailss(MHD));
            //return View(Get_Header_Details_Companies(MHD, type, code));
            //return View(Get_Header_Detailss(MHD));

        }


        public IActionResult Insert_Result(string seq, string captureNo, int result, long qty)
        {

            return View(Get_Collections_Sotres(seq, captureNo, result, qty));


        }

        //******************************Update_Store_ID ***********************************************
        [HttpPost]
        public IActionResult updateStoreId(Mixed_Check_Hd_Dtl DTL, Mixed_Check_Hd_Dtl MHD)
        {
            StoreCheckItemsDtl result_update = _context.StoreCheckItemsDtls.FirstOrDefault(x => x.Seq == DTL.Seq);

            if (result_update != null)
            {
                result_update.Storeid = DTL.Storeid;
            }

            _context.Update(result_update);
            _context.SaveChanges();
            //return Json(new { message = "تم الحفظ بنجاح" });
            return RedirectToAction("store_check_accept", "MarketBranchHds");


        }

        public IActionResult Add_StoreID(string seq, string captureNo, int result, long qty)
        {

            return View(Get_Collections_Sotres(seq, captureNo, result, qty));


        }

        public Mixed_Check_Hd_Dtl Get_Collections_Sotres(string seq, string captureNo, int result, long qty)
        {
            var _resulttype = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(r => r.Type == 12 && r.Code != 0).OrderBy(v => v.Code).Distinct();
            ViewBag.resulttype = new SelectList(_resulttype, "Code", "Descertion");
            var Received_qty = _context.StoreCheckItemsReceivedDtls.Select(r => new { r.SeqDtl, r.CaptureNo, r.ReceivedQty }).Where(r => r.CaptureNo == long.Parse(captureNo) && r.SeqDtl == long.Parse(seq)).Sum(c => c.ReceivedQty);
            ViewData["SeqDtl"] = seq;
            var staatus_result = _context.OrdersLookupTables.Where(r => r.Type == 12 && r.Code == result).OrderByDescending(c => c.Code).FirstOrDefault();
            ViewData["Result"] = staatus_result.Descertion;
            var batchno = _context.StoreCheckItemsDtls.Where(r => r.Captureno == long.Parse(captureNo) && r.Seq == long.Parse(seq) && r.Itemqty == qty).FirstOrDefault();

            ViewData["BatchNo"] = batchno.BatchNo;
            try
            {
                ViewData["Received_qty"] = Received_qty;

            }
            catch (Exception)
            {
                ViewData["Received_qty"] = 0;


            }

            ViewData["Total_qty"] = qty;
            ViewData["capture_no"] = captureNo;

            if (result == 1)
            {
                ViewData["store_no"] = new SelectList(_context.MceStores.Where(x => x.StoreStatus == 1 && x.StoreNo != 28), "StoreNo", "StoreDesc");

            }
            //ظهور زر تحديد مستودع بعد ادخال نتيجة الفحص المخبري للمادة في مستودع الامانات
            //else if (result == 2 && batchno.Result=="2")
            //{
            //    ViewData["store_no"] = new SelectList(_context.MceStores.Where(x => x.StoreStatus == 1 ), "StoreNo", "StoreDesc");

            //}
            else
            {
                ViewData["store_no"] = new SelectList(_context.MceStores.Where(x => x.StoreStatus == 1 && x.StoreNo == 28), "StoreNo", "StoreDesc");

            }

            var model = new Mixed_Check_Hd_Dtl()
            {

                DTLS_Collection = _context.StoreCheckItemsDtls.Where(r => r.Captureno == long.Parse(captureNo) && r.Seq == long.Parse(seq)).ToList(),
                OrdersLookupTables = _context.OrdersLookupTables.Where(r => r.Type == 12 && r.Code != 0).OrderByDescending(c => c.Code).ToList()

            };


            return model;


        }




        public IActionResult Report_Print(Mixed_Header_Details MHD, int type, int code)
        {
            var store = _context.MceStores.Select(o => new { o.StoreNo, o.StoreDesc }).Distinct();
            ViewBag.store = new SelectList(store, "StoreNo", "StoreDesc");



            //var Userid = User.Identity.GetUserId().FirstOrDefault();
            //var user = userManager.FindByIdAsync(Userid.ToString()).ToString();
            //var role = userManager.GetRolesAsync(user);
            var curr_flag = 0;
            if (User.IsInRole("supply_inv"))
            {
                curr_flag = 1;
            }
            else if (User.IsInRole("superviser_store"))
            {
                curr_flag = 2;

            }
            else if (User.IsInRole("div_head"))
            {
                curr_flag = 1;

            }
            else if (User.IsInRole("examin_comm"))
            {
                curr_flag = 1;

            }
            else
            {
                curr_flag = 0;

            }


            List<StoreCheckItemsDtl> query = (from i in _context.StoreCheckItemsDtls
                                              join h in _context.StoreCheckItemsHds on i.Captureno equals h.Captureno
                                              where h.Flag == curr_flag
                                              select i).ToList();

            var model = new Mixed_Check_Hd_Dtl()
            {

                HdR_Collection = _context.StoreCheckItemsHds.Where(c => c.Flag == curr_flag).OrderByDescending(v => v.Captureno).ToList(),

                DTLS_Collection = query.AsEnumerable(),
                OrdersLookupTables = _context.OrdersLookupTables.Where(r => r.Type == 2 && r.Code != 0 || r.Type == 11 && r.Code != 0).ToList(),
                CommdivViews = _context.CommdivViews.ToList()
            };




            return View(model);

        }
        public IActionResult recycling(Mixed_Header_Details MHD, int type, int code, int itemqty, string itemCode)
        {
            var store = _context.MceStores.Select(o => new { o.StoreNo, o.StoreDesc }).Distinct();
            ViewBag.store = new SelectList(store, "StoreNo", "StoreDesc");


            var recyclingData = _context.StoreRecyclings.ToList();







            return View();

        }
        public IActionResult recycling2(Mixed_Header_Details MHD, int type, int code, int itemqty, string itemCode)
        {
            var store = _context.MceStores.Select(o => new { o.StoreNo, o.StoreDesc }).Distinct();
            ViewBag.store = new SelectList(store, "StoreNo", "StoreDesc");


            var recyclingData = _context.StoreRecyclings.ToList();







            return View();

        }

        [HttpGet]
        public IActionResult GetItemDetails_stor(string itemNo)
        {
            var itemDetails = _context.ItemsTotalTransactions
                .Where(item => item.ItemNo == itemNo)
                .Select(item => new
                {
                    item.OriginalQty,
                    item.NetQty,
                    item.Storeid
                })
                .FirstOrDefault();

            if (itemDetails == null)
            {
                return NotFound(); // إرجاع 404 إذا لم يتم العثور على التفاصيل
            }

            return Json(itemDetails); // إرجاع التفاصيل بتنسيق JSON
        }

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> savedata1(StoreRecycling storeRecycling, Mixed_Check_Hd_Dtl DTL)
        //{
        //    try
        //    {
        //        if (ModelState.IsValid)
        //        {
        //            // التحقق من أن DTL.Itemno ليس فارغًا
        //            if (DTL.Itemno.Any())
        //            {
        //                // استخدام FirstOrDefault بدلاً من SingleOrDefault
        //                storeRecycling.ItemCode = DTL.Itemno.FirstOrDefault();
        //                storeRecycling.ItemParcode = DTL.Barcode;
        //                storeRecycling.StoredFrom = DTL.Storeid;
        //                storeRecycling.StoredTo = DTL.Storeid2;
        //                storeRecycling.ItemQty = DTL.Itemqty;

        //                _context.StoreRecyclings.Add(storeRecycling);
        //                await _context.SaveChangesAsync();

        //                // تحديث recycling قبل إرجاعه
        //                EDT();

        //                return View("Mixed_Check_Hd_Dtl");
        //            }
        //            else
        //            {
        //                // يمكنك إرجاع رسالة أو التعامل بأي شكل آخر في حالة عدم وجود Itemno
        //                return View("Error");
        //            }
        //        }
        //        else
        //        {
        //            // يمكنك إرجاع رسالة أو التعامل بأي شكل آخر في حالة عدم صحة النموذج
        //            return View("Error");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(StatusCodes.Status500InternalServerError, ex);
        //    }
        //}

        [HttpPost]
        public IActionResult SaveDataAction(Mixed_Check_Hd_Dtl model, StoreRecycling store)
        {
            try
            {
                //var storeRecycling = new StoreRecycling
                {
                    store.ItemCode = decimal.Parse(model.Itemno);
                    store.ItemParcode = model.Barcode;
                    store.StoredFrom = model.Storeid;
                    store.StoredTo = model.Storeid2;
                    store.ItemQty = model.Itemqty;
                    store.TransStatues = 1;
                    store.TransDate = DateTime.Now;
                    //ItemParcode = model.Barcode,
                    //ItemCode = decimal.Parse(model.Itemno),
                    //StoredFrom = model.Storeid,
                    //StoredTo = model.Storeid2,
                    //ItemQty = model.Itemqty,
                    //TransDate = DateTime.Now,
                    //TransStatues = 1
                };

                // قم بحفظ storeRecycling في قاعدة البيانات هنا

                _context.StoreRecyclings.Add(store);
                _context.SaveChanges();

                return RedirectToAction("recycling", store);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "حدث خطأ أثناء حفظ البيانات" });
            }
        }



        [HttpGet]
        public JsonResult GetNetQty(string itemCode, Int64 enteredQty, Int64 Storeid)
        {
            // جلب net_qty حسب itemCode
            var netQty = _context.ItemsTotalTransactions
                .Where(i => i.ItemNo == itemCode)
                .Select(i => i.NetQty)
                .FirstOrDefault();


            // إعادة netQty كنتيجة JSON
            return Json(netQty);
        }

        public IActionResult store_recycling()
        {
            var storeRecyclings = _context.StoreRecyclings.Where(c => c.TransStatues == 1 || c.TransStatues == 2).OrderByDescending(v => v.TransDate).ToList();


            return View(storeRecyclings);
        }
        [HttpPost]
        public IActionResult ReceiveOrder(decimal orderNumber, decimal StoredFrom, DateTime TransDate)
        {
            try
            {
                var orderToUpdate = _context.StoreRecyclings
                    .FirstOrDefault(o => o.ItemCode == orderNumber && o.TransStatues == 1 && o.StoredFrom == StoredFrom && o.TransDate == TransDate);

                if (orderToUpdate != null)
                {
                    orderToUpdate.TransStatues = 2;
                    _context.SaveChanges();
                    return Json(new { success = true, message = "تم استلام الطلب بنجاح" });
                }
                else
                {
                    return Json(new { success = false, message = "لا يمكن العثور على الطلب أو تم استلامه بالفعل" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.ToString() });
            }
        }

        [HttpPost]
        //public IActionResult UpdateQuantity(decimal itemCode, decimal newQty)
        //{
        //    try
        //    {
        //        var orderToUpdate = _context.StoreRecyclings
        //            .FirstOrDefault(o => o.ItemCode == itemCode && o.TransStatues != 2);

        //        if (orderToUpdate != null)
        //        {
        //            orderToUpdate.ItemQty = newQty;
        //            _context.SaveChanges();
        //            return Json(new { success = true, message = "تم تحديث الكمية بنجاح" });
        //        }
        //        else
        //        {
        //            return Json(new { success = false, message = "لا يمكن تحديث الكمية للمادة المحددة" });
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = "حدث خطأ أثناء تحديث الكمية" });
        //    }
        //}
        public IActionResult YourActionMethod()
        {
            // جلب كل العناصر
            var allItems = _context.StoreRecyclings.ToList();

            // تحديث حالة العناصر التي تم استلامها
            var receivedItems = allItems.Where(item => item.TransStatues == 2).ToList();

            // إعادة النموذج مع العناصر المحدثة
            return View("store_recycling", receivedItems);
        }
        public IActionResult AllItems(string Barcode, long Storeid, long Comp_No, string itemo)
        {
            var allItems = _context.StoreRecyclings.ToList();
            return View(allItems);
        }



        public async Task<IActionResult> SaveData(
[FromForm] StoreCheckItemsHd storeCheckItemsHd,
[FromForm] string dtlList,
[FromForm] string result,
[FromForm] string storeId,
[FromForm] string agrmntNo)
        {
            try
             {
                // Validate required fields
                if (result == null || storeCheckItemsHd.Bookdate == null || storeCheckItemsHd.Bookno == null)
                {
                    return Json(new { success = false, message = "يرجى تعبئة الحقول المطلوبة" });
                }

                if (!ModelState.IsValid)
                {
                    return Json(new
                    {
                        success = false,
                        message = "خطأ في إضافة البيانات!",
                        errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)
                    });
                }

                if (string.IsNullOrEmpty(dtlList))
                {
                    return Json(new { success = false, message = "لا يوجد تفاصيل للحفظ" });
                }

                // Begin a transaction
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // 1. Save main data in STORE_CHECK_ITEMS_HD
                    using var connection = _context.Database.GetDbConnection() as OracleConnection;
                    if (connection.State != ConnectionState.Open)
                    {
                        await connection.OpenAsync();
                    }

                    // Generate a new CaptureNo if it's not provided
                    if (storeCheckItemsHd.Captureno == 0)
                    {
                        var nextCaptureNoCommand = connection.CreateCommand();
                        nextCaptureNoCommand.CommandText = "SELECT STORE_CHECK_ITEMS_CAPTURENO.NEXTVAL FROM DUAL";
                        var resultCapture = await nextCaptureNoCommand.ExecuteScalarAsync();
                        storeCheckItemsHd.Captureno = Convert.ToInt32(resultCapture);
                    }

                    // Set additional fields for the header
                    storeCheckItemsHd.Flag = 1;
                    storeCheckItemsHd.Enterdate = DateTime.Now;
                    storeCheckItemsHd.Createduser = User.Identity.Name;

                    // Add the header to the context and save
                    _context.StoreCheckItemsHds.Add(storeCheckItemsHd);
                    await _context.SaveChangesAsync();

                    // 2. Save all details in STORE_CHECK_ITEMS_DTL
                    var itemDetails = JsonConvert.DeserializeObject<List<StoreCheckItemsDtl>>(dtlList);
                    if (itemDetails == null || !itemDetails.Any())
                    {
                        return Json(new { success = false, message = "لا يوجد تفاصيل صالحة للحفظ" });
                    }

                    foreach (var dtl in itemDetails)
                    {
                        dtl.Captureno = storeCheckItemsHd.Captureno;
                        dtl.Result = result;
                        _context.StoreCheckItemsDtls.Add(dtl);
                    }
                    await _context.SaveChangesAsync();

                    // 3. Retrieve agreement dates
                    string agrmntStartDate = "";
                    string agrmntEndDate = "";

                    using (var command = connection.CreateCommand())
                    {
                        command.CommandText = @"
                SELECT TO_CHAR(AGRMNT_START_DATE, 'DD/MM/YYYY') AS AGRMNT_START_DATE,
                       TO_CHAR(AGRMNT_END_DATE, 'DD/MM/YYYY') AS AGRMNT_END_DATE
                FROM AGREEMENTS
                WHERE AGRMNT_NO = :AgreementNo";

                        command.Parameters.Add(new OracleParameter("AgreementNo", agrmntNo));
                        command.Transaction = transaction.GetDbTransaction() as OracleTransaction;

                        using var reader = await command.ExecuteReaderAsync();
                        if (await reader.ReadAsync())
                        {
                            agrmntStartDate = reader["AGRMNT_START_DATE"].ToString();
                            agrmntEndDate = reader["AGRMNT_END_DATE"].ToString();
                        }
                    }

                    // 4. Process item details for MASTER_STORE updates
                    var addedItems = new List<string>();
                    var updatedItems = new List<string>();
                    var unchangedItems = new List<string>();

                    foreach (var item in itemDetails)
                    {
                        string convertedStoreId = item.Storeid.ToString().Trim() == "1000" ? "17" : item.Storeid.ToString();

                        // Check if the item exists in MASTER_STORE
                        using (var checkCommand = connection.CreateCommand())
                        {
                            checkCommand.CommandText = @"
    SELECT MSS_STNO AS ItemNo, 
           MSS_STORE AS StoreId, 
           MSS_LINKNO AS OldAgreementNo,
           MSS_PRICE AS OldPrice
    FROM ARMYINV.MASTER_STORE
    WHERE MSS_STNO = :ItemCode
    AND MSS_STORE = :StoreId
    AND MSS_STOP IS NULL";

                            checkCommand.Parameters.Add("ItemCode", OracleDbType.Varchar2).Value = item.Itemno;
                            checkCommand.Parameters.Add("StoreId", OracleDbType.Varchar2).Value = convertedStoreId;

                            // تسجيل الاستعلام والمعاملات
                            Console.WriteLine("Executing Query with Parameters:");
                            Console.WriteLine(JsonConvert.SerializeObject(new
                            {
                                Query = checkCommand.CommandText,
                                Parameters = new
                                {
                                    ItemCode = item.Itemno,
                                    StoreId = convertedStoreId
                                }
                            }, Formatting.Indented));

                            using var reader = await checkCommand.ExecuteReaderAsync();
                            if (await reader.ReadAsync())
                            {
                                // تحقق من وجود قيم NULL
                                var itemNo = reader["ItemNo"];
                                var storeId1 = reader["StoreId"];
                                var oldAgreementNo = reader["OldAgreementNo"];
                                var oldPrice = reader["OldPrice"];

                                if (itemNo == DBNull.Value || storeId1 == DBNull.Value || oldAgreementNo == DBNull.Value || oldPrice == DBNull.Value)
                                {
                                    var nullFields = new List<string>();
                                    if (itemNo == DBNull.Value) nullFields.Add("ItemNo");
                                    if (storeId1 == DBNull.Value) nullFields.Add("StoreId");
                                    if (oldAgreementNo == DBNull.Value) nullFields.Add("OldAgreementNo");
                                    if (oldPrice == DBNull.Value) nullFields.Add("OldPrice");

                                    return Json(new
                                    {
                                        success = false,
                                        message = $"القيم التالية تحتوي على NULL: {string.Join(", ", nullFields)}"
                                    });
                                }

                                // تسجيل نتيجة الاستعلام إذا كانت كل القيم موجودة
                                var queryResult = new
                                {
                                    ItemNo = itemNo.ToString(),
                                    StoreId = storeId.ToString(),
                                    OldAgreementNo = oldAgreementNo.ToString(),
                                    OldPrice = oldPrice.ToString()
                                };

                                Console.WriteLine("Query Result:");
                                Console.WriteLine(JsonConvert.SerializeObject(queryResult, Formatting.Indented));

                                // Update existing item in MASTER_STORE
                                using (var updateCommand = connection.CreateCommand())
                                {
                                    updateCommand.CommandText = @"
        UPDATE ARMYINV.MASTER_STORE
        SET MSS_PRICE = :NewPrice,
            MSS_ENTER_DATE = SYSDATE,
            MSS_USERID = :MssUserId,
            MSS_EXDATE = TO_DATE(:AgreementEndDate, 'DD/MM/YYYY'),
            MSS_STDATE = TO_DATE(:AgreementStartDate, 'DD/MM/YYYY'),
            MSS_ORDER = :CaptureNo,           -- رقم التوريدة
            MSS_LINKNO = :AgreementNo        -- رقم الاتفاقية
        WHERE MSS_STNO = :ItemCode 
        AND MSS_STORE = :StoreId
        AND MSS_STOP IS NULL";

                                    updateCommand.Parameters.Clear();
                                    updateCommand.Parameters.Add("NewPrice", OracleDbType.Decimal).Value = item.CostPrice;
                                    updateCommand.Parameters.Add("MssUserId", OracleDbType.Varchar2).Value = User.Identity.Name;
                                    updateCommand.Parameters.Add("AgreementEndDate", OracleDbType.Varchar2).Value = agrmntEndDate;
                                    updateCommand.Parameters.Add("AgreementStartDate", OracleDbType.Varchar2).Value = agrmntStartDate;
                                    updateCommand.Parameters.Add("CaptureNo", OracleDbType.Int32).Value = storeCheckItemsHd.Captureno;
                                    updateCommand.Parameters.Add("AgreementNo", OracleDbType.Varchar2).Value = agrmntNo;
                                    updateCommand.Parameters.Add("ItemCode", OracleDbType.Varchar2).Value = item.Itemno;
                                    updateCommand.Parameters.Add("StoreId", OracleDbType.Varchar2).Value = convertedStoreId;

                                    // تسجيل عملية التحديث
                                    Console.WriteLine("Executing Update with Parameters:");
                                    Console.WriteLine(JsonConvert.SerializeObject(new
                                    {
                                        UpdateQuery = updateCommand.CommandText,
                                        UpdateParameters = new
                                        {
                                            NewPrice = item.CostPrice,
                                            MssUserId = User.Identity.Name,
                                            AgreementEndDate = agrmntEndDate,
                                            AgreementStartDate = agrmntStartDate,
                                            CaptureNo = storeCheckItemsHd.Captureno,
                                            AgreementNo = agrmntNo,
                                            ItemCode = item.Itemno,
                                            StoreId = convertedStoreId
                                        }
                                    }, Formatting.Indented));

                                    await updateCommand.ExecuteNonQueryAsync();
                                    updatedItems.Add($"{item.Itemno} (تم التحديث)");
                                    Console.WriteLine($"Item updated successfully: {item.Itemno}");
                                }
                            }
                            else
                            {
                                Console.WriteLine($"No existing record found for ItemCode: {item.Itemno}, StoreId: {convertedStoreId}");

                                // Insert new item into MASTER_STORE
                                using (var insertCommand = connection.CreateCommand())
                                {
                                    insertCommand.CommandText = @"
            INSERT INTO ARMYINV.MASTER_STORE
            (MSS_STNO, MSS_STORE, MSS_LINKNO, MSS_EXDATE, MSS_STDATE, 
             MSS_ORDER, MSS_ENTER_DATE, MSS_USERID, MSS_PRICE)
            VALUES
            (:ItemCode, :StoreId, :AgreementNo, 
             TO_DATE(:AgreementEndDate, 'DD/MM/YYYY'),
             TO_DATE(:AgreementStartDate, 'DD/MM/YYYY'),
             :CaptureNo, SYSDATE, :MssUserId, :Price)";

                                    insertCommand.Parameters.Add("ItemCode", OracleDbType.Varchar2).Value = item.Itemno;
                                    insertCommand.Parameters.Add("StoreId", OracleDbType.Varchar2).Value = convertedStoreId;
                                    insertCommand.Parameters.Add("AgreementNo", OracleDbType.Varchar2).Value = agrmntNo;
                                    insertCommand.Parameters.Add("AgreementEndDate", OracleDbType.Varchar2).Value = agrmntEndDate;
                                    insertCommand.Parameters.Add("AgreementStartDate", OracleDbType.Varchar2).Value = agrmntStartDate;
                                    insertCommand.Parameters.Add("CaptureNo", OracleDbType.Int32).Value = storeCheckItemsHd.Captureno;
                                    insertCommand.Parameters.Add("MssUserId", OracleDbType.Varchar2).Value = User.Identity.Name;
                                    insertCommand.Parameters.Add("Price", OracleDbType.Decimal).Value = item.CostPrice;

                                    // تسجيل عملية الإدراج
                                    Console.WriteLine("Executing Insert with Parameters:");
                                    Console.WriteLine(JsonConvert.SerializeObject(new
                                    {
                                        InsertQuery = insertCommand.CommandText,
                                        InsertParameters = new
                                        {
                                            ItemCode = item.Itemno,
                                            StoreId = convertedStoreId,
                                            AgreementNo = agrmntNo,
                                            AgreementEndDate = agrmntEndDate,
                                            AgreementStartDate = agrmntStartDate,
                                            CaptureNo = storeCheckItemsHd.Captureno,
                                            MssUserId = User.Identity.Name,
                                            Price = item.CostPrice
                                        }
                                    }, Formatting.Indented));

                                    await insertCommand.ExecuteNonQueryAsync();
                                    addedItems.Add($"{item.Itemno} (تمت الإضافة)");
                                    Console.WriteLine($"Item inserted successfully: {item.Itemno}");
                                }
                            }
                        }
                    }

                    // Commit the transaction
                    await transaction.CommitAsync();
                    return Json(new { success = true, message = "تم الحفظ بنجاح", addedItems, updatedItems, unchangedItems });
                }
                catch (Exception ex)
                {
                    // Rollback the transaction in case of an error
                    await transaction.RollbackAsync();
                    return Json(new { success = false, message = $"خطأ في العملية: {ex.InnerException.ToString()}" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"خطأ غير متوقع: {ex.InnerException.ToString()}" });
            }
        }



        [HttpPost]
        //        public async Task<IActionResult> HandleConflictingMasterStoreItems([FromBody] HandleConflictingItemsRequest request)
        //        {
        //            using var transaction = await _context.Database.BeginTransactionAsync();
        //            try
        //            {
        //                var connection = _context.Database.GetDbConnection() as OracleConnection;
        //                if (connection?.State != System.Data.ConnectionState.Open)
        //                {
        //                    await connection!.OpenAsync();
        //                }

        //                var buttonId = request.ButtonId;
        //                int processedRecords = 0;

        //                if (request.ConflictingItems == null || !request.ConflictingItems.Any())
        //                {
        //                    return Json(new { success = false, message = "لا توجد عناصر للمعالجة" });
        //                }

        //                foreach (var item in request.ConflictingItems)
        //                {
        //                    // تحديد قيمة QTY_P بناءً على الزر
        //                    string qtyPValue = buttonId switch
        //                    {
        //                        "1" => "تحويل رصيد غير المورد",
        //                        "2" => "اعفاء الشركة من الرصيد",
        //                        "3" => "نقل رصيد غير المورد",
        //                        "4" => "تغريم رصيد غير المورد",
        //                        _ => string.Empty
        //                    };

        //                    if (string.IsNullOrEmpty(qtyPValue)) continue;

        //                    // تحديث QTY_P في STORE_CHECK_ITEMS_HD
        //                    using var updateQTYCommand = connection.CreateCommand();
        //                    updateQTYCommand.Transaction = transaction.GetDbTransaction() as OracleTransaction;
        //                    updateQTYCommand.CommandText = @"
        //                UPDATE COMMDIV.STORE_CHECK_ITEMS_HD
        //                SET QTY_P = :ButtonName
        //                WHERE CAPTURENO = :CaptureNo";

        //                    AddOracleParameter(updateQTYCommand, "ButtonName", OracleDbType.Varchar2, qtyPValue);
        //                    AddOracleParameter(updateQTYCommand, "CaptureNo", OracleDbType.Varchar2, item.Captureno);
        //                    await updateQTYCommand.ExecuteNonQueryAsync();

        //                    if (buttonId is "2" or "4") // إعفاء أو تغريم
        //                    {
        //                        using var updateOldCommand = connection.CreateCommand();
        //                        updateOldCommand.Transaction = transaction.GetDbTransaction() as OracleTransaction;
        //                        updateOldCommand.CommandText = @"
        //                    UPDATE ARMYINV.MASTER_STORE
        //                    SET MSS_CQTY = 0,
        //                        MSS_QTY = 0,
        //                        MSS_STOP = 'S'
        //                    WHERE MSS_LINKNO = :OldAgreementNo 
        //                    AND MSS_STNO = :ItemNo 
        //                    AND MSS_STORE = :StoreId";

        //                        AddOracleParameter(updateOldCommand, "OldAgreementNo", OracleDbType.Varchar2, item.OldAgreementNo);
        //                        AddOracleParameter(updateOldCommand, "ItemNo", OracleDbType.Varchar2, item.ItemNo);
        //                        AddOracleParameter(updateOldCommand, "StoreId", OracleDbType.Varchar2, item.StoreId);

        //                        await updateOldCommand.ExecuteNonQueryAsync();
        //                    }
        //                    else if (buttonId is "1" or "3") // تحويل أو نقل الرصيد
        //                    {



        //                        DateTime? agrmntStartDate = null;
        //                        DateTime? agrmntEndDate = null;

        //                        using (var command = connection.CreateCommand() as OracleCommand)
        //                        {
        //                            command.CommandText = @"
        //                        SELECT AGRMNT_START_DATE, AGRMNT_END_DATE 
        //                        FROM AGREEMENTS 
        //                        WHERE AGRMNT_NO = :AgreementNo";

        //                            command.Parameters.Add(new OracleParameter("AgreementNo", item.CurrentAgreementNo));
        //                            command.Transaction = transaction.GetDbTransaction() as OracleTransaction;

        //                            using var agrmntReader = await command.ExecuteReaderAsync();
        //                            if (await agrmntReader.ReadAsync())
        //                            {
        //                                agrmntStartDate = agrmntReader.IsDBNull(0) ? null : agrmntReader.GetDateTime(0);
        //                                agrmntEndDate = agrmntReader.IsDBNull(1) ? null : agrmntReader.GetDateTime(1);
        //                            }
        //                        }

        //                        // جلب جميع المواد المرتبطة بالاتفاقية القديمة
        //                        using var selectAllCommand = connection.CreateCommand();
        //                        selectAllCommand.Transaction = transaction.GetDbTransaction() as OracleTransaction;
        //                        selectAllCommand.CommandText = @"
        //                    SELECT MSS_STNO, MSS_STORE, MSS_CQTY, MSS_QTY 
        //                    FROM ARMYINV.MASTER_STORE
        //                    WHERE MSS_LINKNO = :OldAgreementNo";

        //                        AddOracleParameter(selectAllCommand, "OldAgreementNo", OracleDbType.Varchar2, item.OldAgreementNo);

        //                        using var materialReader = await selectAllCommand.ExecuteReaderAsync();
        //                        var itemsList = new List<MaterialItem>();
        //                        while (await materialReader.ReadAsync())
        //                        {
        //                            itemsList.Add(new MaterialItem
        //                            {
        //                                ItemNo = materialReader.GetString(0),
        //                                StoreId = materialReader.GetString(1),
        //                                CQTY = materialReader.IsDBNull(2) ? 0 : materialReader.GetDecimal(2),
        //                                QTY = materialReader.IsDBNull(3) ? 0 : materialReader.GetDecimal(3)
        //                            });
        //                        }

        //                        if (!itemsList.Any())
        //                        {
        //                            throw new Exception("لم يتم العثور على مواد مرتبطة بالاتفاقية القديمة.");
        //                        }

        //                        string query = "SELECT ITEM_SALES_PRICE FROM AGREEMENT_ITEMS WHERE ITEM_CODE = :itemno AND AGRMNT_NO = :agrno";
        //                        using (OracleCommand command = new OracleCommand(query, connection))
        //                        {

        //                            command.Parameters.Add(new OracleParameter("itemno", OracleDbType.Int32)).Value = item.ItemNo;
        //                            command.Parameters.Add(new OracleParameter("agrno", OracleDbType.Int32)).Value = item.CurrentAgreementNo;


        //                            object result = command.ExecuteScalar();
        //                            item.CostPrice =Convert.ToDecimal(result);
        //                        }

        //                            foreach (var material in itemsList)
        //                        {
        //                            // إدخال السجل الجديد بناءً على المواد المستردة
        //                            // إدخال السجل الجديد بناءً على المواد المستردة
        //                            using var insertCommand = connection.CreateCommand();
        //                            insertCommand.Transaction = transaction.GetDbTransaction() as OracleTransaction;
        //                            insertCommand.CommandText = @"
        //    INSERT INTO ARMYINV.MASTER_STORE
        //    (MSS_STNO, MSS_STORE, MSS_LINKNO, MSS_CQTY, MSS_QTY, MSS_STDATE, MSS_EXDATE, MSS_USERID, MSS_ENTER_DATE, MSS_PRICE,MSS_ORDER)
        //    VALUES
        //    (:ItemNo, :StoreId, :NewAgreementNo, :CQTY, :QTY, :StartDate, :EndDate, :UserId, SYSDATE, :Price,:CaptureNo)";

        //                            AddOracleParameter(insertCommand, "ItemNo", OracleDbType.Varchar2, material.ItemNo);                          
        //                            AddOracleParameter(insertCommand, "StoreId", OracleDbType.Varchar2, material.StoreId);
        //                            AddOracleParameter(insertCommand, "NewAgreementNo", OracleDbType.Varchar2, item.CurrentAgreementNo);
        //                            AddOracleParameter(insertCommand, "CQTY", OracleDbType.Decimal, material.CQTY);
        //                            AddOracleParameter(insertCommand, "QTY", OracleDbType.Decimal, material.QTY);
        //                            AddOracleParameter(insertCommand, "StartDate", OracleDbType.Date, agrmntStartDate);
        //                            AddOracleParameter(insertCommand, "EndDate", OracleDbType.Date, agrmntEndDate);
        //                            AddOracleParameter(insertCommand, "UserId", OracleDbType.Varchar2, User.Identity?.Name);
        //                            AddOracleParameter(insertCommand, "Price", OracleDbType.Decimal, item.CostPrice);
        //                            AddOracleParameter(insertCommand, "CaptureNo", OracleDbType.Varchar2, item.Captureno);







        //                            await insertCommand.ExecuteNonQueryAsync();
        //                            using var updateOldCommand = connection.CreateCommand();
        //                            updateOldCommand.Transaction = transaction.GetDbTransaction() as OracleTransaction;
        //                            updateOldCommand.CommandText = @"
        //UPDATE ARMYINV.MASTER_STORE
        //SET MSS_CQTY = 0,
        //    MSS_QTY = 0,
        //   MSS_STOP= 'S'
        //WHERE MSS_LINKNO = :OldAgreementNo 
        //AND MSS_STNO = :ItemNo 
        //AND MSS_STORE = :StoreId";

        //                            AddOracleParameter(updateOldCommand, "OldAgreementNo", OracleDbType.Varchar2, item.OldAgreementNo);
        //                            AddOracleParameter(updateOldCommand, "ItemNo", OracleDbType.Varchar2, item.ItemNo);
        //                            AddOracleParameter(updateOldCommand, "StoreId", OracleDbType.Varchar2, item.StoreId);

        //                            await updateOldCommand.ExecuteNonQueryAsync();

        //                        }
        //                    }

        //                    processedRecords++;
        //                }

        //                await transaction.CommitAsync();
        //                return Json(new { success = true, message = $"تمت معالجة {processedRecords} سجل بنجاح" });
        //            }
        //            catch (Exception ex)
        //            {
        //                await transaction.RollbackAsync();
        //                return Json(new { success = false, message = $"خطأ: {ex.InnerException.ToString()}" });
        //            }
        //        }


        private void AddOracleParameter(OracleCommand command, string name, OracleDbType type, object? value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.OracleDbType = type;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        public class MaterialItem
        {
            public string ItemNo { get; set; }
            public string StoreId { get; set; }
            public decimal CQTY { get; set; }
            public decimal QTY { get; set; }
        }


        public class HandleConflictingItemsRequest
        {
            public string AgreementNo { get; set; }
            public string Action { get; set; }
            public List<ConflictingItemDetail> ConflictingItems { get; set; }
            public int Captureno { get; set; }
            public string ButtonId { get; set; }
            public DateTime? AgreementStartDate { get; set; }
            public DateTime? AgreementEndDate { get; set; }
        }

        public class ConflictingItemDetail
        {
            public string ItemNo { get; set; }                // رقم المادة
            public string ItemName { get; set; }              // اسم المادة
            public string StoreId { get; set; }               // رقم المستودع
            public string OldAgreementNo { get; set; }        // رقم الاتفاقية القديمة
            public string CurrentAgreementNo { get; set; }    // رقم الاتفاقية الجديدة
            public decimal CostPrice { get; set; }            // سعر التكلفة
            public int Captureno { get; set; }                // رقم التوريدة
            public decimal CQTY { get; set; }                 // الكمية المحجوزة
            public decimal Quantity { get; set; }             // الكمية الكلية
            public string CompanyName { get; set; }           // اسم الشركة
            public decimal OldPrice { get; set; }             // السعر القديم
        }



    }


}

