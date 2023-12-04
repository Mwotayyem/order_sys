using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNet.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using Microsoft.AspNetCore.Authorization;

namespace MCE_Electronic_Orders.Controllers
{
    //[Authorize(Roles = "fin,market,trade,admin")]
    [Authorize]
    public class Voucher_MastersController : Controller
    {
        private readonly ModelContext _context;
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();
        private readonly IConfiguration _configuration;
        public Voucher_MastersController(ModelContext context, AppIdentityDbContext iden, IConfiguration configuration)
        {
            _context = context;
            _contextUsers = iden;
            _configuration = configuration;
        }

        // GET: Voucher_Masters
        //public async Task<IActionResult> Index()
        //{
        //    return View(await _context.OrdersFinMasters.ToListAsync());
        //}


        // GET: Voucher_Masters
        public IActionResult RPT_Main_Vouchers(string id)
        {
            return View(Get_Master_Details_ForReport(id));
        }

        [Authorize(Roles = "admin")]
        public IActionResult Voucher_TransToFin(Mixed_Vouchers_HD VHD)
        {
            return View(Get_Master_Details_Companies(VHD));
        }

        [HttpPost]
        [Authorize(Roles = "admin")]
        public IActionResult Voucher_TransToFin(string PayNo)
        {
            return View();
        }



        [Authorize(Roles = "trade,fin,admin")]
        public IActionResult Voucher_Query(Mixed_Vouchers_HD VHD)
        {
            return View(Get_Master_Details_Companies(VHD));
        }

        [HttpPost]
        [Authorize(Roles = "trade,fin,admin")]
        public IActionResult Voucher_Query()
        {
            string VoucherNo = Request.Form["VoucherNo"].First();
            string MarketNo = Request.Form["MarketNo"].First();
            var VoucherType_DDL = Request.Form["VoucherType"].First();
            var VoucherStatus_DDL = Request.Form["VoucherStatus"].First();
            string df = Request.Form["DateFrom"];
            DateTime DateFrom = DateTime.Parse(df);
            string dt = Request.Form["DateTo"];
            DateTime DateTo = DateTime.Parse(dt);
            //var DateFrom = new DateTime(long.Parse(Request.Form["DateFrom"].First().ToString()));
            //var DateTo = new DateTime(long.Parse(Request.Query["DateTo"].First().ToString()));
            var SupplierNo = Request.Form["SupplierNo"].First();
            var PayNo = Request.Form["PayNo"].First();
            if (PayNo=="")
            {
                PayNo = "0";
            }

            List<OrdersFinDetail> query = (from i in _context.OrdersFinDetails
                                           join h in _context.OrdersFinMasters on i.DtlsVoucherNo equals h.VoucherNo
                                           where (h.VoucherNo == VoucherNo || h.VoucherNo=="0")
                                           && (h.MarketNo == int.Parse(MarketNo) || h.MarketNo ==0)
                                           && (h.VoucherType == int.Parse(VoucherType_DDL) || h.VoucherType == 0)
                                           && (h.VoucherStatus == int.Parse(VoucherStatus_DDL)|| h.VoucherStatus==0)
                                           && ((h.DateTrn >= DateFrom && h.DateTrn <= DateTo) || h.DateTrn == null)
                                           && (h.SupplierNo == int.Parse(SupplierNo) || h.SupplierNo == 0)
                                           && (h.PayNo == int.Parse(PayNo) || h.PayNo == 0)

                                           select i).ToList();
            Mixed_Vouchers_HD VHD = new Mixed_Vouchers_HD();
            Get_Master_Details_Companies(VHD);
            return View(query);
        }

        //// GET: Voucher_Masters/Details/5
        //public async Task<IActionResult> Details(string id)
        //{
        //    if (id == null)
        //    {
        //        return NotFound();
        //    }

        //    var ordersFinMaster = await _context.OrdersFinMasters
        //        .FirstOrDefaultAsync(m => m.VoucherNo == id);
        //    if (ordersFinMaster == null)
        //    {
        //        return NotFound();
        //    }

        //    return View(ordersFinMaster);
        //}

        // GET: Voucher_Masters/Create
        [Authorize(Roles = "market,admin")]
        public IActionResult Create(Mixed_Vouchers_HD VHD)
        {
            return View(Get_Master_Details_Companies(VHD));
        }

        // POST: Voucher_Masters/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "market,admin")]
        public async Task<IActionResult> Create([Bind("MasterSeq,MarketNo,MarketDesc,SupplierNo,SupplierDesc,TotalVal,DateTrn,UserMan,VoucherNo,SumCostVal,SumPriceVal,VoucherNote,VoucherStatus,VoucherType,CircleFlag,PayNo,ToTradeUser,ToTradeDate,ToFincUser,ToFincDate,UpdateFlag,SupplierNatId,CompVouno")] OrdersFinMaster VM, Mixed_Vouchers_HD VHD)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    long _Flag;
                    string VoucherNo;
                    try
                    {
                        VoucherNo = _context.OrdersFinMasters.Where(m => m.Flag == 0).Max(o => o.VoucherNo).ToString();
                        if (VoucherNo == "0")
                        {
                            VoucherNo = _context.OrdersFinMasters.Max(o => o.VoucherNo + 1).ToString();

                        }
                        var cc = _context.OrdersFinMasters.Select(o => new { o.Flag, o.VoucherNo, o.MarketNo }).Where(m => m.MarketNo == GetUserBranch() && m.VoucherNo == VoucherNo).SingleOrDefault();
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

                        VM.PayNo = int.Parse(DateTime.Now.Month.ToString() + DateTime.Now.Year.ToString());
                        VM.UpdateFlag = 1;
                        VM.VoucherStatus = 2;
                        VM.Deletenote = " ";
                        // إضافة بيانات إلى الجدول ORDERS_FIN_MASTER
                        _context.OrdersFinMasters.Add(VM);
                        await _context.SaveChangesAsync();
                        var VM2 = _context.OrdersFinMasters.Select(o => new { o.MasterSeq, o.VoucherNo }).Where(c => c.VoucherNo == VM.VoucherNo).SingleOrDefault();


                        // إضافة بيانات إلى الجدول V_Dtl
                        var VD = new OrdersFinDetail
                        {
                            DtlsReqno = VHD.DtlsReqno,
                            DtlsVoucherNo = VM.VoucherNo,
                            ItemNo = VHD.ItemNo,
                            ItemDesc = VHD.ItemDesc,
                            CostVal = VHD.CostVal,
                            PriceVal = VHD.PriceVal,
                            Qty = VHD.Qty,
                            TotalVal = VHD.TotalVal,
                            DtlsSeq = VM2.MasterSeq,
                            CostDiff = VHD.CostDiff,
                            PriceDiff = VHD.PriceDiff,
                            ReturnReason = VHD.ReturnReason,
                            Barcode = VHD.Barcode,
                        };


                        _context.OrdersFinDetails.Add(VD);

                        await _context.SaveChangesAsync();


                        return View(Get_Master_Details_Companies(VHD));
                        //return RedirectToAction(nameof(Create));
                        //return RedirectToAction("Create", Get_Header_Details(VHD));
                    }
                    else
                    {


                        string VoucherNo2 = _context.OrdersFinMasters.Max(o => o.VoucherNo).ToString();

                        var VM2 = _context.OrdersFinMasters.Select(o => new { o.MasterSeq, o.VoucherNo }).Where(c => c.VoucherNo == VoucherNo2).SingleOrDefault();
                        // إضافة بيانات إلى الجدول MarketBranchDtl
                        var VD = new OrdersFinDetail
                        {
                            DtlsReqno = VHD.DtlsReqno,
                            DtlsVoucherNo = VoucherNo2,
                            ItemNo = VHD.ItemNo,
                            ItemDesc = VHD.ItemDesc,
                            CostVal = VHD.CostVal,
                            PriceVal = VHD.PriceVal,
                            Qty = VHD.Qty,
                            TotalVal = VHD.TotalVal,
                            DtlsSeq = VM2.MasterSeq,
                            CostDiff = VHD.CostDiff,
                            PriceDiff = VHD.PriceDiff,
                            ReturnReason = VHD.ReturnReason,
                            Barcode = VHD.Barcode,
                        };


                        _context.OrdersFinDetails.Add(VD);

                        await _context.SaveChangesAsync();
                        return View(Get_Master_Details_Companies(VHD));
                        //return RedirectToAction(nameof(Create));
                        //return RedirectToAction("Create", Get_Header_Details(VHD));
                    }

                }
                else
                {
                    return BadRequest("خطأ في عملية الاضافة !");
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "لا يمكن تكرار المادة في نفس الضبط مرتين" });
                //return StatusCode(StatusCodes.Status500InternalServerError, ex);
            }






        }
        [Authorize(Roles = "market,admin")]
        public IActionResult Edit_Flag(string VoucherNo, Mixed_Vouchers_HD VHD)
        {


            OrdersFinMaster VM = _context.OrdersFinMasters.Where(f => f.VoucherNo == VoucherNo).FirstOrDefault();
            if (VM == null)
            {
                throw new Exception("");
            }
            VM.Flag = 1;
            OrdersFinDetail VD = _context.OrdersFinDetails.Where(f => f.DtlsVoucherNo == VM.VoucherNo).FirstOrDefault();
            VD.DtlsSeq = VM.MasterSeq;
            try
            {
                OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                using (constr)
                {
                    OracleCommand cmd = new OracleCommand();
                    constr.Open();
                    cmd.Connection = constr;
                    cmd.CommandText = "ORDERS_VOUCHERS";
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("VOUCHER_NO", OracleDbType.Int64).Value = VoucherNo;
                    cmd.ExecuteNonQuery();
                    constr.Close();
                    _context.SaveChanges();
                    return Json(new { success = true, message = "تم إنهاء الطلب بنجاح." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "لقد وصلت الكمية الى الحد الادنى المسموح صرفه" });
            }

            //---------------------------------------------
            return View("Create", Get_Master_Details_Companies(VHD));

        }

        public Int64 GetUserBranch()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            ViewBag.Branch_id = username.BRANCHID.ToString();
            return (Int64.Parse(username.BRANCHID.ToString()));

        }

        //// GET: Voucher_Masters/Edit/5
        //public async Task<IActionResult> Edit(string id)
        //{
        //    if (id == null)
        //    {
        //        return NotFound();
        //    }

        //    var ordersFinMaster = await _context.OrdersFinMasters.FindAsync(id);
        //    if (ordersFinMaster == null)
        //    {
        //        return NotFound();
        //    }
        //    return View(ordersFinMaster);
        //}

        // POST: Voucher_Masters/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Edit(string id, [Bind("VoucherNo,VoucherStatus,CircleFlag,Usernamedeleted,Datedeleted,Deletenote")] OrdersFinMaster ordersFinMaster)
        //{
        //    id = Request.Form["VoucherNo"].First();
        //    if (id != ordersFinMaster.VoucherNo)
        //    {
        //        return NotFound();
        //    }

        //    if (ModelState.IsValid)
        //    {
        //        try
        //        {
        //            _context.Update(ordersFinMaster);
        //            await _context.SaveChangesAsync();
        //        }
        //        catch (DbUpdateConcurrencyException)
        //        {
        //            if (!OrdersFinMasterExists(ordersFinMaster.VoucherNo))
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
        //    return View(ordersFinMaster);
        //}

        // GET: Voucher_Masters/Delete/5
        [Authorize(Roles = "trade,admin")]
        public IActionResult Delete(Mixed_Vouchers_HD VHD)
        {
            return View(Get_Master_Details_Companies(VHD));
        }

        //POST: Voucher_Masters/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "trade,admin")]
        public IActionResult DeleteConfirmed(string id, [Bind("VoucherNo,VoucherStatus,CircleFlag,Usernamedeleted,Datedeleted,Deletenote")] OrdersFinMaster ordersFinMaster)
        {
            id = Request.Form["VoucherNo"].First();
            if (id != ordersFinMaster.VoucherNo)
            {
                return NotFound();
            }
            if (ModelState.IsValid)
            {
                try
                {
                    OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                    using (constr)
                    {
                        OracleCommand cmd = new OracleCommand();
                        constr.Open();
                        cmd.Connection = constr;
                        cmd.CommandText = "UPDATE ORDERS_FIN_MASTER SET USERNAME_DELETED=N'" + ordersFinMaster.Usernamedeleted + "' , DATE_DELETED = sysdate, DELETE_NOTE = N'" + ordersFinMaster.Deletenote + "', VOUCHER_STATUS=1 WHERE VOUCHER_NO=" + id + "";
                        cmd.CommandType = CommandType.Text;
                        cmd.ExecuteNonQuery();
                        constr.Close();
                        _context.SaveChanges();
                        TempData["Message"] = "تم حذف الضبط بنجاح";
                        //return Json(new { success = true, message = "تم إنهاء الطلب بنجاح." });
                        return RedirectToAction("Delete");
                    }
                    //ordersFinMaster.VoucherStatus = 1;
                    //_context.Update(ordersFinMaster);
                    //await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!OrdersFinMasterExists(ordersFinMaster.VoucherNo))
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
            return View(ordersFinMaster);
            //var ordersFinMaster = await _context.OrdersFinMasters.FindAsync(id);
            //_context.OrdersFinMasters.Remove(ordersFinMaster);
            //await _context.SaveChangesAsync();
            //return RedirectToAction(nameof(Index));
        }

        private bool OrdersFinMasterExists(string id)
        {
            return _context.OrdersFinMasters.Any(e => e.VoucherNo == id);
        }



        public Mixed_Vouchers_HD Get_Master_Details_Companies(Mixed_Vouchers_HD VHD)
        {




            var _Companies2 = _context.MarketBranchHds.Select(o => new { o.CompName, o.CompNo, o.BranchNo, o.Status }).Where(w => w.BranchNo == GetUserBranch() && w.Status == 3).OrderBy(v => v.CompName).Distinct();
            ViewBag.CompNo = new SelectList(_Companies2, "CompNo", "CompName");


            var _Companies = _context.MarketBranchHds.Select(o => new { o.CompName, o.CompNo, o.BranchNo, o.Status }).Where(w => w.Status == 3).OrderBy(v => v.CompName).Distinct();
            ViewBag.CompNo_search = new SelectList(_Companies, "CompNo", "CompName");


            var _VoucherType = _context.OrdersLookupTables.Select(o => new { o.Type, o.Descertion, o.Code }).Where(r => r.Type == 6).Distinct();
            ViewBag.VoucherType = new SelectList(_VoucherType, "Code", "Descertion");

            var _VoucherReason = _context.OrdersLookupTables.Select(o => new { o.Type, o.Descertion, o.Code }).Where(r => r.Type == 7).Distinct();
            ViewBag.VoucherReason = new SelectList(_VoucherReason, "Code", "Descertion");

            var _VoucherStatus = _context.OrdersLookupTables.Select(o => new { o.Type, o.Descertion, o.Code }).Where(r => r.Type == 8).Distinct();
            ViewBag.VoucherStatus = new SelectList(_VoucherStatus, "Code", "Descertion");


            var _Markets = _context.OrdersMarkets.Select(o => new { o.MarketId, o.MarketName }).Distinct();
            ViewBag.Markets = new SelectList(_Markets, "MarketId", "MarketName");

            List<OrdersFinDetail> query = (from i in _context.OrdersFinDetails
                                           join h in _context.OrdersFinMasters on i.DtlsVoucherNo equals h.VoucherNo
                                           where h.Flag == 0
                                           select i).ToList();

            var model = new Mixed_Vouchers_HD()
            {
                LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 6 || r.Type == 7 || r.Type == 8).ToList(),
                //LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 6).ToList(),
                Master_Collections = _context.OrdersFinMasters.Where(c => c.Flag == 0).ToList(),
                OrdersFinMasters = _context.OrdersFinMasters.ToList(),

                Details_Collections = query.AsEnumerable()
            };

            return model;


        }

        public Mixed_Vouchers_HD Get_Master_Details_ForReport(string VoucherNo)
        {

            List<OrdersFinDetail> query = (from i in _context.OrdersFinDetails
                                           join h in _context.OrdersFinMasters on i.DtlsVoucherNo equals h.VoucherNo
                                           where h.VoucherNo == VoucherNo
                                           select i).ToList();

            var model = new Mixed_Vouchers_HD()
            {
                LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 6 || r.Type == 7 || r.Type == 8).ToList(),
                //LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 6).ToList(),
                Master_Collections = _context.OrdersFinMasters.Where(c => c.VoucherNo == VoucherNo).ToList(),
                Details_Collections = query.AsEnumerable()
            };

            return model;


        }
        [HttpPost]
        public JsonResult Fill_CompVouno(long CompNo)
        {

            var _CompVouno = _context.MarketBranchHds.Select(o => new { o.CompName, o.CompNo, o.BranchNo, o.Status, o.OrderNo }).Where(w => w.BranchNo == GetUserBranch() && w.Status == 3 && w.CompNo == CompNo).OrderBy(v => v.CompName);
            ViewBag.CompVouno = new SelectList(_CompVouno, "OrderNo", "OrderNo");

            if (_CompVouno.Count() > 0)
            {
                return new JsonResult(_CompVouno.ToList());
            }
            else
            {
                return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);


            }

        }




        public JsonResult GetUserBranch1()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            long BRANCHID = long.Parse(username.BRANCHID.ToString());
            var MarketDetails = _context.OrdersMarkets.Select(o => new { o.MarketName, o.MarketId }).Where(x => x.MarketId == BRANCHID).ToList();
            string MarketName = MarketDetails.Select(o => o.MarketName).ToString();
            return new JsonResult(MarketDetails);

        }

        [HttpPost]
        public JsonResult GetMaxVoucherNo()
        {
            long Max;
            try
            {

                Max = long.Parse(_context.OrdersFinMasters.Where(m => m.MarketNo == GetUserBranch()).Max(o => o.VoucherNo).ToString());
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
        public JsonResult GetData(string Barcode, Int64 CompNo)
        {
            if (Barcode != null && Barcode.Length >= 13)
            {
                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.COST_PRICE }).Where(m => m.Barcode.Contains(Barcode)).Max(d => d.AgrmntNo);
                var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode, o.COST_PRICE }).Where(m => m.Barcode == Barcode && m.AgrmntNo == _AggNo && m.AgrmntCompCode == CompNo);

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
        public JsonResult GetVoucherData(string VoucherNo)
        {

            var _Voucher = _context.OrdersFinMasters.Select(o => new { o.VoucherNo, o.MarketNo, o.MarketDesc, o.VoucherType, o.VoucherStatus, o.VoucherNote, o.SupplierNo, o.SupplierDesc, o.SumCostVal, o.SumPriceVal, o.TotalVal }).Where(m => m.VoucherNo == VoucherNo && m.VoucherStatus != 1).SingleOrDefault();
            var _voucher_type = _context.OrdersLookupTables.Select(o => new { o.Code, o.Type, o.Descertion }).Where(r => r.Type == 6 && r.Code == _Voucher.VoucherType).SingleOrDefault();
            var _voucher_Status = _context.OrdersLookupTables.Select(o => new { o.Code, o.Type, o.Descertion }).Where(r => r.Type == 8 && r.Code == _Voucher.VoucherStatus).SingleOrDefault();

            var query = (from m in _context.OrdersFinMasters
                         join l in _context.OrdersFinMasters on m.VoucherNo equals l.VoucherNo
                         select new
                         {
                             VoucherNo = m.VoucherNo,
                             MarketNo = m.MarketNo,
                             MarketDesc = m.MarketDesc,
                             VoucherType = _voucher_type.Descertion,
                             VoucherStatus = _voucher_Status.Descertion,
                             VoucherNote = m.VoucherNote,
                             SupplierNo = m.SupplierNo,
                             SupplierDesc = m.SupplierDesc,
                             SumCostVal = m.SumCostVal,
                             SumPriceVal = m.SumPriceVal,
                             TotalVal = m.TotalVal
                         }).SingleOrDefault();


            if (query.VoucherNo != null)
            {
                return new JsonResult(query);
            }
            else
            {
                return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);


            }



        }
    }
}
