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
using MCE_Electronic_Orders.Auth;

namespace MCE_Electronic_Orders.Controllers
{
    //[Authorize(Roles = "fin,market,trade,admin")]
    [Authorize(Roles = "enter_voucher,transferred_vouchers,inquiry_voucher,delete_voucher,admin")]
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
        //    return View(await _context.OrdersVoucherMasters.ToListAsync());
        //}


        // GET: Voucher_Masters
        public IActionResult RPT_Main_Vouchers(string id)
        {
            return View(Get_Master_Details_ForReport(id));
        }

        [Authorize(Roles = "transferred_vouchers,admin")]

        public IActionResult Voucher_TransToFin(Mixed_Vouchers_HD VHD)
        {
            return View(Get_Master_Details_Companies(VHD));
        }

        [HttpPost]
        [Authorize(Roles = "transferred_vouchers,admin")]


        public IActionResult Voucher_TransToFin(string PayNo)
        {
            return View();
        }



        [Authorize(Roles = "inquiry_voucher,admin")]
        public IActionResult Voucher_Query(Mixed_Vouchers_HD VHD)
        {
            return View(Get_Master_Details_Companies(VHD));
        }



        [HttpPost]
        [Authorize(Roles = "inquiry_voucher,admin")]
        public IActionResult Voucher_Query()
        {
            Response.Cookies.Delete("VoucherNo");
            Response.Cookies.Delete("MarketNo");
            Response.Cookies.Delete("DateFrom");
            Response.Cookies.Delete("DateTo");
            Response.Cookies.Delete("VoucherStatus");
            Response.Cookies.Delete("VoucherType");
            Response.Cookies.Delete("SupplierNo");



            CookieOptions option = new CookieOptions();
            option.Expires = DateTime.Now.AddMinutes(10);

            string VoucherNo = Request.Form["VoucherNo"].FirstOrDefault();
            if (VoucherNo == "")
            {
                VoucherNo = "";
            }
            Response.Cookies.Append("VoucherNo", VoucherNo, option);


            string MarketNo = Request.Form["MarketNo"].FirstOrDefault();
            if (MarketNo == "0")
            {
                MarketNo = "";
            }
            Response.Cookies.Append("MarketNo", MarketNo, option);


            string VoucherType = Request.Form["VoucherType"].FirstOrDefault();
            if (VoucherType == "0")
            {
                VoucherType = "";
            }
            Response.Cookies.Append("VoucherType", VoucherType, option);


            string df = Request.Form["DateFrom"];
            DateTime? DateFrom = string.IsNullOrEmpty(df) ? (DateTime?)null : DateTime.Parse(df);

            Response.Cookies.Append("DateFrom", DateFrom.ToString(), option);


            string dt = Request.Form["DateTo"];
            DateTime? DateTo = string.IsNullOrEmpty(dt) ? (DateTime?)null : DateTime.Parse(dt);
            Response.Cookies.Append("DateTo", DateTo.ToString(), option);



            string VoucherStatus = Request.Form["VoucherStatus"].FirstOrDefault();
            if (VoucherStatus == "0")
            {
                VoucherStatus = "";
            }
            Response.Cookies.Append("VoucherStatus", VoucherStatus, option);


            string SupplierNo = Request.Form["SupplierNo"].FirstOrDefault();
            if (SupplierNo == "0")
            {
                SupplierNo = "";
            }
            Response.Cookies.Append("SupplierNo", SupplierNo, option);



            //List<OrdersVoucherMaster> queryMaster = new List<OrdersVoucherMaster>();

            var queryMaster = _context.OrdersVoucherMasters
                .Where(h => (string.IsNullOrEmpty(VoucherNo) || h.VoucherNo == VoucherNo)
                    && (string.IsNullOrEmpty(MarketNo) || h.MarketNo == int.Parse(MarketNo))
                    && (string.IsNullOrEmpty(VoucherType) || h.VoucherType == int.Parse(VoucherType))
                    && (string.IsNullOrEmpty(VoucherStatus) || h.VoucherStatus == int.Parse(VoucherStatus))
                    && (string.IsNullOrEmpty(SupplierNo) || h.SupplierNo == int.Parse(SupplierNo))
                    && (!DateFrom.HasValue || (h.DateTrn >= DateFrom && h.DateTrn <= DateTo))
                    && (h.Flag != 0))
                .ToList();

            for (int i = 0; i < queryMaster.Count; i++)
            {
                var LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 6 && r.Code == queryMaster[i].VoucherType).FirstOrDefault();
                queryMaster[i].VoucherTypeDesc = LookupTable_Collections.Descertion;
                var LookupTable_Collections2 = _context.OrdersLookupTables.Where(r => r.Type == 13 && r.Code == queryMaster[i].VoucherStatus).FirstOrDefault();

                queryMaster[i].VoucherStatusDesc = LookupTable_Collections2.Descertion;

            }
            var model = new Mixed_Vouchers_HD()
            {
                Master_Collections = queryMaster.AsEnumerable(),
                LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 6 || r.Type == 7 || r.Type == 8).OrderBy(c => c.Code).ToList(),
            };


            var _Companies2 = _context.MarketBranchHds.Select(o => new { o.CompName, o.CompNo, o.BranchNo, o.Status }).Where(w => w.BranchNo == GetUserBranch() && w.Status == 3).OrderBy(v => v.CompName).Distinct();
            ViewBag.CompNo = new SelectList(_Companies2, "CompNo", "CompName");


            var _Companies = _context.OrdersVoucherMasters.Select(o => new { o.SupplierNo, o.SupplierDesc, o.MarketNo }).OrderBy(v => v.SupplierNo).Distinct();
            ViewBag.CompNo_search = new SelectList(_Companies, "SupplierNo", "SupplierDesc");


            var _VoucherType = _context.OrdersLookupTables.Select(o => new { o.Type, o.Descertion, o.Code }).Where(r => r.Type == 6).OrderBy(c => c.Code).Distinct();
            ViewBag.VoucherType = new SelectList(_VoucherType, "Code", "Descertion");

            var _VoucherReason = _context.OrdersLookupTables.Select(o => new { o.Type, o.Descertion, o.Code }).Where(r => r.Type == 7).OrderBy(c => c.Code).Distinct();
            ViewBag.VoucherReason = new SelectList(_VoucherReason, "Code", "Descertion");

            var _VoucherStatus = _context.OrdersLookupTables.Select(o => new { o.Type, o.Descertion, o.Code }).Where(r => r.Type == 13).OrderBy(c => c.Code).Distinct();
            ViewBag.VoucherStatus = new SelectList(_VoucherStatus, "Code", "Descertion");


            var _Markets = _context.OrdersMarkets.Select(o => new { o.MarketId, o.MarketName }).Distinct();

            ViewBag.Markets = new SelectList(_Markets, "MarketId", "MarketName");




            return View("Voucher_Query", model);

        }




        //// GET: Voucher_Masters/Details/5
        //public async Task<IActionResult> Details(string id)
        //{
        //    if (id == null)
        //    {
        //        return NotFound();
        //    }

        //    var ordersFinMaster = await _context.OrdersVoucherMasters
        //        .FirstOrDefaultAsync(m => m.VoucherNo == id);
        //    if (ordersFinMaster == null)
        //    {
        //        return NotFound();
        //    }

        //    return View(ordersFinMaster);
        //}

        // GET: Voucher_Masters/Create
        [Authorize(Roles = "enter_voucher,admin")]
        public IActionResult Create(Mixed_Vouchers_HD VHD)
        {
            return View(Get_Master_Details_Companies(VHD));
        }

        // POST: Voucher_Masters/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "enter_voucher,admin")]
        public async Task<IActionResult> Create([Bind("MasterSeq,MarketNo,MarketDesc,SupplierNo,SupplierDesc,TotalVal,DateTrn,UserMan,VoucherNo,SumCostVal,SumPriceVal,VoucherNote,VoucherStatus,VoucherType,CircleFlag,PayNo,ToTradeUser,ToTradeDate,ToFincUser,ToFincDate,UpdateFlag,SupplierNatId,CompVouno")] OrdersVoucherMaster VM, Mixed_Vouchers_HD VHD)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    long _Flag;
                    string VoucherNo;
                    try
                    {
                        VoucherNo = _context.OrdersVoucherMasters.Where(m => m.Flag == 0).Max(o => o.VoucherNo).ToString();
                        if (VoucherNo == "0")
                        {
                            VoucherNo = _context.OrdersVoucherMasters.Max(o => o.VoucherNo + 1).ToString();

                        }
                        var cc = _context.OrdersVoucherMasters.Select(o => new { o.Flag, o.VoucherNo, o.MarketNo }).Where(m => m.MarketNo == GetUserBranch() && m.VoucherNo == VoucherNo).SingleOrDefault();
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

                        VM.BatchNo = (DateTime.Now.Month.ToString() + DateTime.Now.Year.ToString()).ToString();
                        VM.UpdateFlag = 1;
                        VM.VoucherStatus = 0;
                        VM.DeleteNote = " ";
                        VM.Flag = 0;
                        // إضافة بيانات إلى الجدول ORDERS_FIN_MASTER
                        _context.OrdersVoucherMasters.Add(VM);
                        await _context.SaveChangesAsync();
                        var VM2 = _context.OrdersVoucherMasters.Select(o => new { o.MasterSeq, o.VoucherNo }).Where(c => c.VoucherNo == VM.VoucherNo).SingleOrDefault();


                        // إضافة بيانات إلى الجدول V_Dtl
                        var VD = new OrdersVoucherDetail
                        {
                            AggNo = VHD.AggNo,
                            DtlsVoucherNo = VM.VoucherNo,
                            ItemNo = VHD.ItemNo,
                            ItemDesc = VHD.ItemDesc,
                            CostVal = VHD.CostVal,
                            PriceVal = VHD.PriceVal,
                            Qty = VHD.Qty,
                            TotalVal = VHD.TotalVal_Details,
                            DtlsSeq = VM2.MasterSeq,
                            CostDiff = VHD.CostDiff,
                            PriceDiff = VHD.PriceDiff,
                            ReturnReason = VHD.ReturnReason,
                            Barcode = VHD.Barcode,
                            Notes = VHD.Notes
                        };


                        _context.OrdersVoucherDetails.Add(VD);

                        await _context.SaveChangesAsync();


                        return View(Get_Master_Details_Companies(VHD));
                        //return RedirectToAction(nameof(Create));
                        //return RedirectToAction("Create", Get_Header_Details(VHD));
                    }
                    else
                    {


                        string VoucherNo2 = _context.OrdersVoucherMasters.Max(o => o.VoucherNo).ToString();

                        var VM2 = _context.OrdersVoucherMasters.Select(o => new { o.MasterSeq, o.VoucherNo }).Where(c => c.VoucherNo == VoucherNo2).SingleOrDefault();
                        var IfExsist = _context.OrdersVoucherDetails.Select(o => new { o.ItemNo, o.DtlsVoucherNo }).Where(c => c.DtlsVoucherNo == VoucherNo2 && c.ItemNo == VHD.ItemNo).SingleOrDefault();
                        if (IfExsist == null)
                        {


                            // إضافة بيانات إلى الجدول MarketBranchDtl
                            var VD = new OrdersVoucherDetail
                            {
                                AggNo = VHD.AggNo,
                                DtlsVoucherNo = VoucherNo2,
                                ItemNo = VHD.ItemNo,
                                ItemDesc = VHD.ItemDesc,
                                CostVal = VHD.CostVal,
                                PriceVal = VHD.PriceVal,
                                Qty = VHD.Qty,
                                TotalVal = VHD.TotalVal_Details,
                                DtlsSeq = VM2.MasterSeq,
                                CostDiff = VHD.CostDiff,
                                PriceDiff = VHD.PriceDiff,
                                ReturnReason = VHD.ReturnReason,
                                Barcode = VHD.Barcode,
                                Notes = VHD.Notes
                            };


                            _context.OrdersVoucherDetails.Add(VD);

                            await _context.SaveChangesAsync();
                        }
                        else
                        {
                            return Json(new { success = false, message = "لا يمكن تكرار المادة في نفس الضبط مرتين" });

                        }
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
        public IActionResult Edit_Flag(string VoucherNo, string SumCostVal, string SumPriceVal, string TotalVal, Mixed_Vouchers_HD VHD)
        {


            OrdersVoucherMaster VM = _context.OrdersVoucherMasters.Where(f => f.VoucherNo == VoucherNo).FirstOrDefault();
            if (VM == null)
            {
                throw new Exception("");
            }
            VM.Flag = 1;
            VM.VoucherStatus = 1;
            VM.SumCostVal = decimal.Parse(SumCostVal);
            VM.SumPriceVal = decimal.Parse(SumPriceVal);
            VM.TotalVal = decimal.Parse(TotalVal);
            OrdersVoucherDetail VD = _context.OrdersVoucherDetails.Where(f => f.DtlsVoucherNo == VM.VoucherNo).FirstOrDefault();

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

        //    var ordersFinMaster = await _context.OrdersVoucherMasters.FindAsync(id);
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
        [Authorize(Roles = "delete_voucher,admin")]
        public IActionResult Delete(Mixed_Vouchers_HD VHD)
        {
            return View(Get_Master_Details_Companies(VHD));
        }

        //POST: Voucher_Masters/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "delete_voucher,admin")]
        public IActionResult DeleteConfirmed(string id, [Bind("VoucherNo,VoucherStatus,CircleFlag,Usernamedeleted,Datedeleted,Deletenote")] OrdersVoucherMaster ordersFinMaster, Mixed_Vouchers_HD Mixed_Vouchers_HDS)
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
                        cmd.CommandText = "UPDATE ORDERS_VOUCHER_MASTER SET USERNAME_DELETED=N'" + Mixed_Vouchers_HDS.UsernameDeleted + "' , DATE_DELETED = sysdate, DELETE_NOTE = N'" + Mixed_Vouchers_HDS.DeleteNote + "', VOUCHER_STATUS=6 WHERE VOUCHER_NO=" + id + "";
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
            //var ordersFinMaster = await _context.OrdersVoucherMasters.FindAsync(id);
            //_context.OrdersVoucherMasters.Remove(ordersFinMaster);
            //await _context.SaveChangesAsync();
            //return RedirectToAction(nameof(Index));
        }



        [Authorize(Roles = "market,admin")]
        public async Task<IActionResult> Delete_BeforeSave(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var voucher_master = await _context.OrdersVoucherMasters
                .FirstOrDefaultAsync(m => m.VoucherNo == id.ToString());
            if (voucher_master == null)
            {
                return NotFound();
            }

            return View(voucher_master);
        }


        //POST: Voucher_Masters/Delete/5
        [HttpPost, ActionName("Delete_BeforeSave")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "market,admin")]
        public async Task<IActionResult> Delete_BeforeSaveConfirmed(string id)
        {
            try
            {


                var voucher_master = await _context.OrdersVoucherMasters.FindAsync(id);
                _context.OrdersVoucherMasters.Remove(voucher_master);
                await _context.SaveChangesAsync();
                TempData["Message"] = "تم حذف الضبط بنجاح";
                return RedirectToAction(nameof(Create));
            }
            catch (Exception ex)
            {
                TempData["Message"] = "خطأ في عملية الحذف";
                return RedirectToAction(nameof(Create));
            }
        }


        private bool OrdersFinMasterExists(string id)
        {
            return _context.OrdersVoucherMasters.Any(e => e.VoucherNo == id);
        }



        public Mixed_Vouchers_HD Get_Master_Details_Companies(Mixed_Vouchers_HD VHD)
        {

            var _Companies2 = _context.MarketBranchHds.Select(o => new { o.CompName, o.CompNo, o.BranchNo, o.Status }).Where(w => w.BranchNo == GetUserBranch() && w.Status == 3).OrderBy(v => v.CompName).Distinct();
            ViewBag.CompNo = new SelectList(_Companies2, "CompNo", "CompName");


            var _Companies = _context.OrdersVoucherMasters.Select(o => new { o.SupplierNo, o.SupplierDesc, o.MarketNo}).OrderBy(v => v.SupplierNo).Distinct();
            ViewBag.CompNo_search = new SelectList(_Companies, "SupplierNo", "SupplierDesc");


            var _VoucherType = _context.OrdersLookupTables.Select(o => new { o.Type, o.Descertion, o.Code }).Where(r => r.Type == 6).OrderBy(c => c.Code).Distinct();
            ViewBag.VoucherType = new SelectList(_VoucherType, "Code", "Descertion");

            var _VoucherReason = _context.OrdersLookupTables.Select(o => new { o.Type, o.Descertion, o.Code }).Where(r => r.Type == 7).OrderBy(c => c.Code).Distinct();
            ViewBag.VoucherReason = new SelectList(_VoucherReason, "Code", "Descertion");

            var _VoucherStatus = _context.OrdersLookupTables.Select(o => new { o.Type, o.Descertion, o.Code }).Where(r => r.Type == 13).OrderBy(c => c.Code).Distinct();
            ViewBag.VoucherStatus = new SelectList(_VoucherStatus, "Code", "Descertion");


            var _Markets = _context.OrdersMarkets.Select(o => new { o.MarketId, o.MarketName }).Distinct();

            ViewBag.Markets = new SelectList(_Markets, "MarketId", "MarketName");

            List<OrdersVoucherDetail> query = (from i in _context.OrdersVoucherDetails
                                               join h in _context.OrdersVoucherMasters on i.DtlsVoucherNo equals h.VoucherNo
                                               where h.Flag == 0
                                               select i).ToList();

            var OrdersVoucherMasters = _context.OrdersVoucherMasters.ToList();

            for (int i = 0; i < OrdersVoucherMasters.Count; i++)
            {
                var LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 13 && r.Code == OrdersVoucherMasters[i].VoucherStatus).OrderBy(c => c.Code).SingleOrDefault();
                OrdersVoucherMasters[i].VoucherStatusDesc = LookupTable_Collections.Descertion;
            }
            var model = new Mixed_Vouchers_HD()
            {
                LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 6 || r.Type == 7 || r.Type == 8).OrderBy(c => c.Code).ToList(),
                //LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 6).ToList(),
                Master_Collections = _context.OrdersVoucherMasters.Where(c => c.Flag == 0).ToList(),
                OrdersVoucherMasters = OrdersVoucherMasters.ToList(),

                Details_Collections = query.AsEnumerable()
            };

            return model;


        }

        public Mixed_Vouchers_HD Get_Master_Details_ForReport(string VoucherNo)
        {

            List<OrdersVoucherDetail> query = (from i in _context.OrdersVoucherDetails
                                               join h in _context.OrdersVoucherMasters on i.DtlsVoucherNo equals h.VoucherNo
                                               where h.VoucherNo == VoucherNo
                                               select i).ToList();

            var model = new Mixed_Vouchers_HD()
            {
                LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 6 || r.Type == 7 || r.Type == 8).ToList(),
                //LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 6).ToList(),
                Master_Collections = _context.OrdersVoucherMasters.Where(c => c.VoucherNo == VoucherNo).ToList(),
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

                Max = long.Parse(_context.OrdersVoucherMasters.Where(m => m.MarketNo == GetUserBranch()).Max(o => o.VoucherNo).ToString());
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
            if (Barcode != null && Barcode.Length >= 8)
            {
                var _CurrVoucher = _context.OrdersVoucherMasters.Where(m => m.Flag == 0).Count();
                if (_CurrVoucher == 0)
                {
                    CompNo = 0;
                }

                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.COST_PRICE }).Where(m => m.Barcode == Barcode || m.ItemCode == Barcode).Max(d => d.AgrmntNo);

                if (CompNo == 0)
                {
                    CompNo = _context.CommdivViews.Select(o => new { o.Barcode, o.AgrmntCompCode, o.ItemCode }).Where(m => m.Barcode == Barcode || m.ItemCode == Barcode).Max(d => d.AgrmntCompCode);

                }
                var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode, o.CompName, o.COST_PRICE }).Where(m => m.AgrmntNo == _AggNo && m.AgrmntCompCode == CompNo && m.Barcode == Barcode || m.ItemCode == Barcode);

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


        [HttpGet]
        public JsonResult GetDetails(string VoucherNo)
        {
            List<OrdersVoucherDetail> query = (from i in _context.OrdersVoucherDetails
                                               join h in _context.OrdersVoucherMasters on i.DtlsVoucherNo equals h.VoucherNo
                                               where h.VoucherNo == VoucherNo
                                               select i).ToList();
            for (int i = 0; i < query.Count; i++)
            {
                var LookupTable_Collections = _context.OrdersLookupTables.Where(r => r.Type == 7 && r.Code == query[i].ReturnReason).FirstOrDefault();
                var master = _context.OrdersVoucherMasters.Where(r => r.VoucherNo == query[i].DtlsVoucherNo).FirstOrDefault();
                query[i].ReturnReasonDesc = LookupTable_Collections.Descertion;
                query[i].VoucherStatus = master.VoucherStatusDesc;

            }
            return new JsonResult(query.ToList());
        }

        [HttpPost]
        public JsonResult GetVoucherData(string VoucherNo)
        {

            var _Voucher = _context.OrdersVoucherMasters.Select(o => new { o.VoucherNo, o.MarketNo, o.MarketDesc, o.VoucherType, o.VoucherStatus, o.VoucherNote, o.SupplierNo, o.SupplierDesc, o.SumCostVal, o.SumPriceVal, o.TotalVal }).Where(m => m.VoucherNo == VoucherNo && m.VoucherStatus != 3).SingleOrDefault();
            var _voucher_type = _context.OrdersLookupTables.Select(o => new { o.Code, o.Type, o.Descertion }).Where(r => r.Type == 13 && r.Code == _Voucher.VoucherType).SingleOrDefault();
            var _voucher_Status = _context.OrdersLookupTables.Select(o => new { o.Code, o.Type, o.Descertion }).Where(r => r.Type == 13 && r.Code == _Voucher.VoucherStatus).SingleOrDefault();

            var query = (from m in _context.OrdersVoucherMasters
                         join l in _context.OrdersVoucherMasters on m.VoucherNo equals l.VoucherNo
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
                         }).FirstOrDefault();


            if (query.VoucherNo != null)
            {
                return new JsonResult(query);
            }
            else
            {
                return Json(null, System.Web.Mvc.JsonRequestBehavior.AllowGet);


            }



        }


        [Authorize(Roles = "market,fin,trade,admin")]
        public IActionResult TransferToFin(string VoucherNo, Mixed_Vouchers_HD VHD)
        {
            var VoucherStatus = 0;
            if (User.IsInRole("trade"))
            {
                VoucherStatus = 0;
            }
            else if (User.IsInRole("trade"))
            {
                VoucherStatus = 3;
            }
            else
            {
                VoucherStatus = 0;
            }

            OrdersVoucherMaster VM = _context.OrdersVoucherMasters.Where(f => f.VoucherNo == VoucherNo).FirstOrDefault();
            if (VM == null)
            {
                throw new Exception("");
            }
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email, o.UserName }).Where(m => m.Id == userid1).SingleOrDefault();
            VM.VoucherStatus = VoucherStatus;
            VM.ToFincUser = username.UserName;
            VM.ToFincDate = DateTime.Now;
            _context.Update(VM);
            _context.SaveChanges();
            return Json(new { success = true, message = "تم استلام الضبط بنجاح" });
            //---------------------------------------------
            return View("Voucher_TransToFin", Get_Master_Details_Companies(VHD));

        }
    }
}
