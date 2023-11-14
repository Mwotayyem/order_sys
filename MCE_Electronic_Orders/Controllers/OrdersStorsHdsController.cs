using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNet.Identity;

namespace MCE_Electronic_Orders.Controllers
{
    //[Authorize(Roles = "market,store,admin")]
    [Authorize]
    public class OrdersStorsHdsController : Controller
    {
        long Max;
        private readonly ModelContext _context;
        private Microsoft.AspNetCore.Identity.UserManager<AppUser> userManager;
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();


        public OrdersStorsHdsController(ModelContext context, AppIdentityDbContext iden)
        {
            _context = context;
            _contextUsers = iden;
        }

        //// GET: OrdersStorsHds
        //public async Task<IActionResult> Index()
        //{
        //    return View(await _context.OrdersStorsHds.ToListAsync());
        //}

        //// GET: OrdersStorsHds/Details/5
        //public async Task<IActionResult> Details(decimal? id)
        //{
        //    if (id == null)
        //    {
        //        return NotFound();
        //    }

        //    var ordersStorsHd = await _context.OrdersStorsHds
        //        .FirstOrDefaultAsync(m => m.OrdersReqNo == id);
        //    if (ordersStorsHd == null)
        //    {
        //        return NotFound();
        //    }

        //    return View(ordersStorsHd);
        //}

        // GET: OrdersStorsHds/Create
        [Authorize(Roles = "admin,market")]
        public IActionResult Create(Mixed_Stors_Hd_Dtls HD)
        {
            return View(GetHeaderDetails(HD));

        }


        //public IActionResult Create()
        //{
        //    return View();
        //}


        // POST: OrdersStorsHds/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "admin,market")]
        //public async Task<IActionResult> Create([Bind("OrdersReqNo,OrdersLinkNo,OrdersStartDate,OrdersExdate,OrdersStoreNo,OrdersCqty,OrdersQty,OrdersStatus,OrdersStatusDesc,OrdersUnit,OrdersUnitDesc,OrdersRequsetDate,OrdersReceiptSer,OrdersCreateduser,OrdersCreateddate,OrdersModifieduser,OrdersMarketid,OrdersFlag,OrderMarketName")] OrdersStorsHd ordersStorsHd)
        public async Task<IActionResult> Create(OrdersStorsHd ordersStorsHd, Mixed_Stors_Hd_Dtls HD)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    long _Flag1;
                    long ordersReqNo;
                    try
                    {
                        ordersReqNo = long.Parse(_context.OrdersStorsHds.Where(m => m.OrdersFlag == 0).Max(o => o.OrdersReqNo).ToString());
                        if (ordersReqNo == 0)
                        {
                            ordersReqNo = long.Parse(_context.OrdersStorsHds.Max(o => o.OrdersReqNo + 1).ToString());

                        }
                        var cc = _context.OrdersStorsHds.Select(o => new { o.OrdersFlag, o.OrdersReqNo, o.OrdersMarketid, o.OrderMarketName }).Where(m => m.OrdersMarketid == GetUserBranch() && m.OrdersReqNo == ordersReqNo).SingleOrDefault();
                        if (cc is null)
                        {
                            _Flag1 = -1;
                        }
                        else
                        {
                            _Flag1 = long.Parse(cc.OrdersFlag.ToString());

                        }

                    }
                    catch (Exception)
                    {

                        _Flag1 = -1;
                    }

                    if (int.Parse(_Flag1.ToString()) == -1)
                    {


                        ordersStorsHd.OrdersCreateddate = DateTime.Now;
                        ordersStorsHd.OrdersRequsetDate = DateTime.Now;
                        ordersStorsHd.OrdersCreateduser = HttpContext.User.Identity.Name;
                        ordersStorsHd.OrdersMarketid = GetUserBranch();
                        HD.CreatedUser = HttpContext.User.Identity.Name;
                        HD.CreatedDate = DateTime.Now;
                        // إضافة بيانات إلى الجدول MarketBranchHd
                        _context.OrdersStorsHds.Add(ordersStorsHd);


                        // إضافة بيانات إلى الجدول OrdersStoreDtl
                        var ordersStoreDtl = new OrdersStoreDtl
                        {
                            OrderDtlNo = HD.OrdersReqNo,
                            DtlItembar = HD.DtlItembar,
                            DtlItemno = HD.DtlItemno,
                            DtlItemDesc = HD.DtlItemDesc,
                            DtlItemQty = HD.DtlItemQty,
                            DtlStoreNo = HD.DtlStoreNo,
                            DtlItemstatus = 1,
                            CreatedDate = HD.CreatedDate,
                            CreatedUser = HD.CreatedUser,
                            DtlModifiedUser = HD.DtlModifiedUser,
                            DtlModifiedDate = HD.DtlModifiedDate,
                            //ItemPrice = HD.ItemPrice,
                            //ItemTotalPrice = HD.ItemTotalPrice


                        };
                        _context.OrdersStoreDtls.Add(ordersStoreDtl);

                        await _context.SaveChangesAsync();


                        return View(GetHeaderDetails(HD));
                        //return RedirectToAction(nameof(Create));
                        //return RedirectToAction("Create", Get_Header_Details(MHD));
                    }
                    else
                    {
                        HD.CreatedUser = HttpContext.User.Identity.Name;
                        HD.CreatedDate = DateTime.Now;


                        HD.CreatedDate = DateTime.Now;

                        long OrderDtlNo = long.Parse(_context.OrdersStorsHds.Max(o => o.OrdersReqNo).ToString());

                        //إضافة بيانات إلى الجدول OrdersStoreDtl
                        var ordersStoreDtl = new OrdersStoreDtl
                        {
                            OrderDtlNo = OrderDtlNo,
                            DtlItembar = HD.DtlItembar,
                            DtlItemno = HD.DtlItemno,
                            DtlItemDesc = HD.DtlItemDesc,
                            DtlItemQty = HD.DtlItemQty,
                            DtlStoreNo = HD.DtlStoreNo,
                            DtlItemstatus = 1,
                            CreatedDate = HD.CreatedDate,
                            CreatedUser = HD.CreatedUser,
                            DtlModifiedUser = HD.DtlModifiedUser,
                            DtlModifiedDate = HD.DtlModifiedDate,
                            //ItemPrice = HD.ItemPrice,
                            //ItemTotalPrice = HD.ItemTotalPrice

                        };

                        _context.OrdersStoreDtls.Add(ordersStoreDtl);

                        await _context.SaveChangesAsync();
                        return View(GetHeaderDetails(HD));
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

        // GET: OrdersStorsHds/Delete/5
        public async Task<IActionResult> Delete(Int64? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var ordersStorsHd = await _context.OrdersStorsHds
                .FirstOrDefaultAsync(m => m.OrdersReqNo == id);
            if (ordersStorsHd == null)
            {
                return NotFound();
            }

            return View(ordersStorsHd);
        }

        // POST: OrdersStorsHds/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(Int64 id)
        {
            try
            {


                var ordersStorsHd = _context.OrdersStorsHds.Find(id);
                var orderno = ordersStorsHd.OrdersReqNo;

                var ordersStoreDtl = _context.OrdersStoreDtls.Where(x => x.OrderDtlNo == orderno).ToList();
                _context.OrdersStoreDtls.RemoveRange(ordersStoreDtl);
                _context.OrdersStorsHds.Remove(ordersStorsHd);
                _context.SaveChanges();
                return RedirectToAction(nameof(Create));
            }
            catch (Exception)
            {
                var ordersStorsHd = _context.OrdersStorsHds.Find(id);
                _context.OrdersStorsHds.Remove(ordersStorsHd);
                _context.SaveChanges();
                return RedirectToAction(nameof(Create));
            }
        }

        private bool OrdersStorsHdExists(Int64 id)
        {
            return _context.OrdersStorsHds.Any(e => e.OrdersReqNo == id);
        }

        [HttpPost]
        public JsonResult GetMaxOrder()
        {
            try
            {

                Max = long.Parse(_context.OrdersStorsHds.Max(o => o.OrdersReqNo).ToString());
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

                long receipt_ser = long.Parse(_context.OrdarsSerials.Where(m => m.SerUnit == (GetUserBranch().ToString())).Max(o => o.SerV2serial).ToString());
                if (receipt_ser.ToString().Length > 0)
                {
                    return new JsonResult(receipt_ser + 1);
                }
                else
                {
                    return Json(1);
                }
            }
            catch (Exception ex)
            {

                return Json("null");
            }

        }

        //public class AA
        //{
        //    public string MssStno { get; set; }
        //    public string MssCqty { get; set; }
        //    public string MssStore { get; set; }
        //    public string ItemCode { get; set; }
        //    public string FullName { get; set; }
        //    public string Barcode { get; set; }
        //}
        [HttpPost]
        public JsonResult GetData(string Barcode)
        {
            if (Barcode != null && Barcode.Length >= 13)
            {

                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo }).Where(m => m.Barcode==Barcode).Max(d => d.AgrmntNo);

                var _MssStno = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo }).Where(m => m.Barcode == Barcode && m.AgrmntNo ==_AggNo.ToString()).ToList();
                //var _MssStno = (from d in _context.StoreViewMs
                //                join h in _context.CommdivViews on d.MssStno equals h.ItemCode
                //                where h.Barcode == Barcode && h.AgrmntNo == _AggNo.ToString()
                //                select new
                //                {
                //                    ItmNo = h.ItemCode,
                //                    ItmName = h.FullName,
                //                    MssCqty = d.MssCqty,
                //                    MssStore = d.MssStore
                //                }).ToList();

               

                if (_MssStno.Count>0 )
                {
                    return new JsonResult(_MssStno);
                   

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


        public IActionResult Edit_Flag(Int64 order, Mixed_Stors_Hd_Dtls HD)
        {


            OrdersStorsHd HD2 = _context.OrdersStorsHds.Where(f => f.OrdersReqNo == order).FirstOrDefault();
            if (HD2 == null)
            {
                throw new Exception("");
            }
            HD2.OrdersFlag = 1;
            HD2.OrdersCreateddate = DateTime.Now;
            HD2.OrdersModifieduser = HttpContext.User.Identity.Name;
            //_context.Update(marketBranchHd);
            _context.SaveChanges();
            //---------------------------------------------
            return View("Create", GetHeaderDetails(HD));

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


        public Mixed_Stors_Hd_Dtls GetHeaderDetails(Mixed_Stors_Hd_Dtls HD)
        {

            var _Companies2 = _context.StoreViewMs.Select(o => new { o.UnitDesc, o.Uint }).OrderBy(v => v.UnitDesc).Distinct();
            ViewBag.CompNo = new SelectList(_Companies2, "Uint", "UnitDesc");


            List<OrdersStoreDtl> query = (from d in _context.OrdersStoreDtls
                                          join h in _context.OrdersStorsHds on d.OrderDtlNo equals h.OrdersReqNo
                                          where h.OrdersFlag == 0
                                          select d).ToList();

            var model = new Mixed_Stors_Hd_Dtls()
            {
                HD_Collection = _context.OrdersStorsHds.Where(c => c.OrdersFlag == 0).ToList(),
                DTL_Collection = query.AsEnumerable()
            };
            return (model);

        }

        public JsonResult GetCurr_AggNo(string bar)
        {
            var _Companies_AggNo = long.Parse(_context.CommdivViews.Select(o => new { o.AgrmntNo, o.AgrmntCompCode, o.AgrmntEndDate, o.Barcode }).Where(x => x.Barcode == bar ).Max(o => o.AgrmntNo).ToString());
            var _Agg_Details = _context.CommdivViews.Select(o => new { o.AgrmntNo, o.AgrmntCompCode, o.AgrmntEndDate, o.Barcode }).Where(x => x.Barcode == bar && x.AgrmntNo== _Companies_AggNo.ToString()).SingleOrDefault();
            return new JsonResult(_Agg_Details);

        }

        //public JsonResult end_AggNo(DateTime agrmntEndDate)
        //{
        //    DateTime  _end_AggNo = DateTime.Parse(_context.CommdivViews.Select(o => new { o.AgrmntNo, o.AgrmntEndDate, o.Barcode }).Where(x => x.AgrmntEndDate == agrmntEndDate).Max(o => o.AgrmntNo));
        //    return new JsonResult(_end_AggNo);

        //}

        //public JsonResult Agreement(long CompCode1)
        //{
        //    var _Companies_AggNo = long.Parse(_context.StoreViewMs.Select(o => new { o.MssLinkno, o.MssExdate, o.MssQty }).Where(x => x.MssQty == CompCode1).Max(o => o.MssLinkno).ToString());

        //    return new JsonResult(_Companies_AggNo);

        //}


    }
}

