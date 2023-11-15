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
        [Authorize(Roles = "trade,admin")]
        public IActionResult Mixed_Check_Hd_Dtl(Mixed_Header_Details MHD, int type, int code)
        {

            return View(Get_Header_Details_Companies(MHD, type, code));

        }


        // GET: MarketBranchHds
        //public async Task<IActionResult> Index()
        //{
        //    return View(await _context.MarketBranchHds.ToListAsync());
        //}

        //// GET: MarketBranchHds/Details/5
        //public async Task<IActionResult> Details(decimal? id)
        //{
        //    if (id == null)
        //    {
        //        return NotFound();
        //    }

        //    var marketBranchHd = await _context.MarketBranchHds
        //        .FirstOrDefaultAsync(m => m.OrderNo == id);
        //    if (marketBranchHd == null)
        //    {
        //        return NotFound();
        //    }

        //    return View(marketBranchHd);
        //}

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

                    string StoreId = "";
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


                        // إضافة بيانات إلى الجدول MarketBranchDtl
                        var marketBranchDtl = new MarketBranchDtl
                        {
                            OrderNo = marketBranchHd.OrderNo,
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
                    return BadRequest("Failed to insert!");
                }
            }
            catch (Exception ex)
            {
                return BadRequest("Failed to insert!");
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


        [HttpPost]
        public JsonResult GetData(string Barcode, Int64 CompNo)
        {
            if (Barcode != null && Barcode.Length >= 13)
            {

                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo }).Where(m => m.Barcode == Barcode).Max(d => d.AgrmntNo);
                if (CompNo == 0)
                {
                    CompNo = _context.CommdivViews.Select(o => new { o.Barcode, o.AgrmntCompCode }).Where(m => m.Barcode == Barcode).Max(d => d.AgrmntCompCode);

                }
                var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode, o.CompName }).Where(m => m.Barcode == Barcode && m.AgrmntNo == _AggNo && m.AgrmntCompCode == CompNo);


                //var _Item = (from d in _context.CommdivViews
                //             join h in _context.ItemsTotalTransactions on d.ItemCode equals h.ItemNo
                //             where d.Barcode == Barcode && d.AgrmntNo == _AggNo && d.AgrmntCompCode == _CompNo
                //             select new
                //             {
                //                 FullName = d.FullName,
                //                 ItemCode = d.ItemCode,
                //                 ItemSalesPrice = d.ItemSalesPrice,
                //                 Barcode = d.Barcode,
                //                 AgrmntNo = d.AgrmntNo,
                //                 AgrmntCompCode = d.AgrmntCompCode,
                //                 CompName = d.CompName,
                //                 StoreNo = h.Storeid
                //             }).ToList();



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

        [HttpPost]
        public JsonResult GetData1(string Barcode, long Comp_No)
        {
            if (Barcode != null && Barcode.Length >= 13)
            {
                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo }).Where(m => m.Barcode.Contains(Barcode)).Max(d => d.AgrmntNo);
                var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode }).Where(m => m.Barcode.Contains(Barcode) && m.AgrmntNo == _AggNo && m.AgrmntCompCode == Comp_No);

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



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> savedata(StoreCheckItemsHd StoreCheckItemsHd, Mixed_Check_Hd_Dtl DTL)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    long _Flag;
                    long capno;
                    try
                    {
                        capno = long.Parse(_context.StoreCheckItemsHds.Where(m => m.Flag == 0).Max(o => o.Captureno).ToString());
                        if (capno == 0)
                        {
                            capno = long.Parse(_context.StoreCheckItemsHds.Max(o => o.Captureno + 1).ToString());

                        }
                        var cc = _context.StoreCheckItemsHds.Select(o => new { o.Flag, o.Captureno }).Where(m => m.Captureno == capno).SingleOrDefault();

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



                        StoreCheckItemsHd.Flag = _Flag;
                        StoreCheckItemsHd.Enterdate = DateTime.Now;
                        StoreCheckItemsHd.Createduser = HttpContext.User.Identity.Name;
                        //StoreCheckItemsHd.BranchNo = GetUserBranch();
                        //DTL.CreatedUser2 = HttpContext.User.Identity.Name;
                        //DTL.CreatedDate2 = DateTime.Now;
                        // إضافة بيانات إلى الجدول MarketBranchHd

                        _context.StoreCheckItemsHds.Add(StoreCheckItemsHd);
                        //capno = long.Parse(_context.StoreCheckItemsHds.Where(m => m.Flag == 0).Max(o => o.Captureno).ToString());

                        _context.SaveChanges();
                        EDT();
                        // إضافة بيانات إلى الجدول MarketBranchDtl
                        var StoreCheckItemsDtls = new StoreCheckItemsDtl
                        { //add capno
                          //
                            CAPTURENO = DTL.CAPTURENO,
                            Itemno = DTL.Itemno,
                            Itemname = DTL.Itemname,
                            Itemqty = DTL.Itemqty,
                            //ItemStatus = 1,
                            //CreatedDate = DTL.CreatedDate2,
                            //CreatedUser = DTL.CreatedUser2,
                            //ModifiedUser = DTL.ModifiedUser2,
                            //ModifiedDate = DTL.ModifiedDate2,
                            Batchno = DTL.Batchno,
                            Result = DTL.Result,
                            Note = DTL.Note,
                            Bookno = DTL.Bookno


                        };


                        _context.StoreCheckItemsDtls.Add(StoreCheckItemsDtls);

                        await _context.SaveChangesAsync();
                        return View("Mixed_Check_Hd_Dtl", Get_Header_Details_Companies1(DTL));

                        //return RedirectToAction(nameof(Create));
                        //return RedirectToAction("Create", Get_Header_Details(MHD));
                    }
                    else
                    {
                        //    MHD.CreatedUser2 = HttpContext.User.Identity.Name;
                        //    MHD.CreatedDate2 = DateTime.Now;


                        //    MHD.CreatedDate2 = DateTime.Now;

                        long cap2 = long.Parse(_context.StoreCheckItemsHds.Max(o => o.Captureno).ToString());

                        //إضافة بيانات إلى الجدول MarketBranchDtl
                        var marketstoreDtl = new StoreCheckItemsDtl
                        {


                            CAPTURENO = DTL.Captureno,
                            Itemno = DTL.Itemno,
                            Itemname = DTL.Itemname,
                            Itemqty = DTL.Itemqty,
                            //ItemStatus = 1,
                            //CreatedDate = MHD.CreatedDate2,
                            //CreatedUser = MHD.CreatedUser2,
                            //ModifiedUser = MHD.ModifiedUser2,
                            //ModifiedDate = MHD.ModifiedDate2,
                            Note = DTL.Note,
                            Bookno = DTL.Bookno,
                            Result = DTL.Result,
                            Batchno = DTL.Batchno
                        };

                        _context.StoreCheckItemsDtls.Add(marketstoreDtl);

                        await _context.SaveChangesAsync();

                        return View("Mixed_Check_Hd_Dtl", Get_Header_Details_Companies1(DTL));
                        //return View("Mixed_Check_Hd_Dtl", DTL);
                        //return RedirectToAction(nameof(Create));
                        //return RedirectToAction("Create", Get_Header_Details(MHD));
                    }

                }
                else
                {
                    return BadRequest("Failed to insert!");
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex);
            }
        }


        [HttpPost]
        public IActionResult Edit_check_flag(Int64 cap, StoreCheckItemsHd MHD, Mixed_Check_Hd_Dtl DTL)
        {


            //StoreCheckItemsHd edt_flag = _context.StoreCheckItemsHds.Where(f => f.Flag==0).FirstOrDefault();
            StoreCheckItemsHd flag_update = _context.StoreCheckItemsHds.FirstOrDefault(x => x.Captureno == x.Captureno && x.Flag == 0);
            var flag_update1 = _context.StoreCheckItemsHds.Select(o => new { o.Captureno, o.Flag }).Where(m => m.Captureno == m.Captureno && m.Flag == 0).SingleOrDefault();

            if (flag_update != null)
            {

                flag_update.Flag = 1;
                //throw new Exception("");
            }
            //edt_flag.Flag = 1;

            _context.Update(flag_update);

            try
            {
                OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                using (constr)
                {
                    OracleCommand cmd = new OracleCommand();
                    constr.Open();
                    cmd.Connection = constr;
                    cmd.CommandText = "ORDERS_STORE_CHECK_ITEMS";
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("ORDER_NO", OracleDbType.Int64).Value = flag_update.Captureno;
                    cmd.ExecuteNonQuery();
                    constr.Close();
                    _context.SaveChanges();
                    return Json(new { success = true, message = "تم الحفظ بنجاح" });
                }
            }
            catch (Exception ex)
            {

                return Json(new { success = false, message = "لقد وصلت الكمية الى الحد الادنى المسموح صرفه" });

            }




            return View("Mixed_Check_Hd_Dtl", Get_Header_Details_Companies1(DTL));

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

            try
            {
                OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                using (constr)
                {
                    OracleCommand cmd = new OracleCommand();
                    constr.Open();
                    cmd.Connection = constr;
                    cmd.CommandText = "ORDERS_STORE_CHECK_ITEMS";
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("ORDER_NO", OracleDbType.Int64).Value = flag_update.Captureno;
                    cmd.ExecuteNonQuery();
                    constr.Close();
                    _context.SaveChanges();
                    return Json(new { success = true, message = "تم الحفظ بنجاح" });
                }
            }
            catch (Exception ex)
            {

                return Json(new { success = false, message = "لقد وصلت الكمية الى الحد الادنى المسموح صرفه" });

            }



            return RedirectToAction("store_check_accept", "MarketBranchHds");

        }



        [HttpPost]
        public JsonResult GetMaxCap()
        {
            try
            {

                Max = long.Parse(_context.StoreCheckItemsHds.Where(m => m.Flag == 1).Max(o => o.Captureno).ToString());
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
                Details_Collection = query.AsEnumerable()
            };
            return (model);

        }

        public Mixed_Check_Hd_Dtl Get_Header_Details_Companies(Mixed_Header_Details MHD, int type, int code)
        {
            var _Companies2 = _context.CommdivViews.Select(o => new { o.CompName, o.AgrmntCompCode }).OrderBy(v => v.CompName).Distinct();
            ViewBag.CompNo = new SelectList(_Companies2, "AgrmntCompCode", "CompName");
            var _Status = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(x => x.Code == code && x.Type == type).OrderBy(v => v.Type);
            List<StoreCheckItemsDtl> query = (from i in _context.StoreCheckItemsDtls
                                              join h in _context.StoreCheckItemsHds on i.CAPTURENO equals h.Captureno
                                              where h.Flag == 0
                                              select i).ToList();
            var model = new Mixed_Check_Hd_Dtl()
            {

                HdR_Collection = _context.StoreCheckItemsHds.Where(c => c.Flag == 0).ToList(),
                DTLS_Collection = query.AsEnumerable()
            };
            return model;


        }
        public Mixed_Check_Hd_Dtl Get_Header_Details_Companies1(Mixed_Check_Hd_Dtl MHD)
        {
            var _Companies2 = _context.CommdivViews.Select(o => new { o.CompName, o.AgrmntCompCode }).OrderBy(v => v.CompName).Distinct();
            ViewBag.CompNo = new SelectList(_Companies2, "AgrmntCompCode", "CompName");

            List<StoreCheckItemsDtl> query = (from i in _context.StoreCheckItemsDtls
                                              join h in _context.StoreCheckItemsHds on i.CAPTURENO equals h.Captureno
                                              where h.Flag == 0
                                              select i).ToList();
            var model = new Mixed_Check_Hd_Dtl()
            {

                HdR_Collection = _context.StoreCheckItemsHds.Where(c => c.Flag == 0).ToList(),
                DTLS_Collection = query.AsEnumerable()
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


        [Authorize(Roles = "superviser_store,supply_inv,trade,admin")]
        public IActionResult store_check_accept(Mixed_Header_Details MHD, int type, int code)
        {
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
            else
            {
                curr_flag = 0;

            }


            List<StoreCheckItemsDtl> query = (from i in _context.StoreCheckItemsDtls
                                              join h in _context.StoreCheckItemsHds on i.CAPTURENO equals h.Captureno
                                              where h.Flag == curr_flag
                                              select i).ToList();
            var _Status = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(x => x.Code == code && x.Type == type).OrderBy(v => v.Type);

            var model = new Mixed_Check_Hd_Dtl()
            {

                HdR_Collection = _context.StoreCheckItemsHds.Where(c => c.Flag == curr_flag).ToList(),
                DTLS_Collection = query.AsEnumerable(),
                OrdersLookupTables = _context.OrdersLookupTables.Where(r => r.Type == 3 && r.Code == 2)
            };




            return View(model);

        }

    }
}









//// GET: MarketBranchHds/Edit/5
//public async Task<IActionResult> Edit(decimal? id)
//{
//    if (id == null)
//    {
//        return NotFound();
//    }

//    var marketBranchHd = await _context.MarketBranchHds.FindAsync(id);
//    if (marketBranchHd == null)
//    {
//        return NotFound();
//    }
//    return View(marketBranchHd);
//}





//[HttpPost]
//[ValidateAntiForgeryToken]
//public async Task<IActionResult> Edit(decimal id, [Bind("OrderNo,CompNo,CompName,AggNo,RequsetDate,ReceiptSer,Status,CreatedUser,CreatedDate,ModifiedDate,ModifiedUser")] MarketBranchHd marketBranchHd)
//{

//    if (id != marketBranchHd.OrderNo)
//    {
//        return NotFound();
//    }

//    if (ModelState.IsValid)
//    {
//        try
//        {
//            _context.Update(marketBranchHd);
//            await _context.SaveChangesAsync();
//        }
//        catch (DbUpdateConcurrencyException)
//        {
//            if (!MarketBranchHdExists(marketBranchHd.OrderNo))
//            {
//                return NotFound();
//            }
//            else
//            {
//                throw;
//            }
//        }
//        return RedirectToAction(nameof(Index));
//    }
//    return View(marketBranchHd);
//}