using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNet.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class Dest_MarketController : Controller
    {
        private readonly ModelContext _context;
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();


        public Dest_MarketController(ModelContext context, AppIdentityDbContext iden)
        {
            _context = context;
            _contextUsers = iden;

        }

        [Authorize(Roles = "superviser_store,market,admin")]

        public ActionResult Index(Mixed_Dstp_HD_DTL DTL)
        {

            return View(Get_Header_Details(DTL));
        }

        //[Authorize(Roles = "store,admin")]
        public ActionResult Fineshed_Dest_Store(Mixed_Dstp_HD_DTL DTL)
        {
            return View(Get_Header_Details(DTL));
        }


        [HttpPost]
        public IActionResult Fineshed_Dest_Store(decimal OrderNo)
        {
            var order = _context.ElDstpOrderHds.SingleOrDefault(o => o.DstpSrl == OrderNo);
            if (order != null)
            {
                order.Status = 3;
                order.DstpCreateDate = DateTime.Now;
                var userid1 = User.Identity.GetUserId();
                var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email, o.UserName }).Where(m => m.Id == userid1).SingleOrDefault();
                order.DstpCreateUser = username.UserName.ToString();
                _context.SaveChanges();
                return Json(new { success = true, message = "تم استلام الطلب." });
            }
            else
            {
                return Json(new { success = false, message = "لم يتم العثور على الطلب." });
            }
        }


        public JsonResult GetCurr_Status(int type, int code)
        {
            var _Status = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(x => x.Code == code && x.Type == type).OrderBy(v => v.Type);

            return new JsonResult(_Status);

        }


        public Mixed_Dstp_HD_DTL Indexpages(int p = 1, int s = 10)
        {


            var tabless = new Mixed_Dstp_HD_DTL
            {
                ElD_DTL_Collection = _context.ElDstpOrderDtls.ToList(),

                ElD_HD_Collection = _context.ElDstpOrderHds.OrderBy(x => x.DstpCreateDate).Skip((p - 1) * s).Take(s),

                Market_Collection = _context.OrdersMarkets.ToList(),

                OrdersLookupTable = _context.OrdersLookupTables.ToList()

            };

            ViewBag.TotalRecords = _context.ElDstpOrderHds.Count();
            ViewBag.PageNo = p;
            ViewBag.PageSize = s;


            return tabless;
        }

        public IActionResult Index2()
        {
            // اعرض الصفحة الخاصة بالتأكيد من قبل المستخدم
            return View();
        }


        [HttpPost]
        public IActionResult Index(ElDstpOrderHd id)
        {
            ElDstpOrderHd u = (from c in this._context.ElDstpOrderHds
                               where (c.DstpSrl == _context.ElDstpOrderHds.SingleOrDefault().DstpSrl && c.Status == 3)
                               select c).FirstOrDefault();
            GetUserBranch();



            //MarketBranchHd u = _context.MarketBranchHds.Where(c => c.OrderNo == _context.MarketBranchHds.SingleOrDefault().OrderNo && c.Flag == 1).FirstOrDefault();


            if (u != null)
            {
                u.Status = 1;

                this._context.SaveChanges();
                ViewBag.Message = "Customer record updated.";
            }
            else
            {
                ViewBag.Message = "Customer not found.";
            }

            return View();
        }
        public IActionResult Edit_check_flag(Int64 cap, Mixed_Dstp_HD_DTL DTLS)
        {

            try
            {

                //StoreCheckItemsHd edt_flag = _context.StoreCheckItemsHds.Where(f => f.Flag==0).FirstOrDefault();


                ElDstpOrderHd flag_update = _context.ElDstpOrderHds.FirstOrDefault(x => x.DstpSrl == cap && x.Status == 3);
                var flag_update1 = _context.ElDstpOrderHds.Select(o => new { o.DstpSrl, o.Status }).Where(m => m.DstpSrl == cap && m.Status == 3).SingleOrDefault();

                if (flag_update != null)
                {

                    flag_update.Status = 4;
                    //throw new Exception("");
                }
                //edt_flag.Flag = 1;

                _context.Update(flag_update);
                _context.SaveChanges();
            }
            catch (Exception)
            {


            }

            return View("Index", Get_Header_Details(DTLS));
        }

        public IActionResult GetDetails(decimal orderNo)
        {
            var details = _context.ElDstpOrderDtls
                .Where(d => d.DstpDtlSer == orderNo && d.Flag==1 && d.DstpDtlMarketId == GetUserBranch())
                .ToList();
            var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 1).ToList();
            return Json(details);
        }



        //public IActionResult EditQuantity(decimal itemNo, int newQuantity, decimal OrderNo)
        //{
        //    //var Ordern = _context.MarketBranchDtls.Select(s => s.OrderNo).Where(x => x.Equals(itemNo)).ToString().SingleOrDefault();
        //    var item = _context.ElDstpOrderDtls.Where(d => d.Dstpitennum == itemNo
        //    && d.DstpDtlSer == OrderNo).SingleOrDefault();

        //    if (item != null)
        //    {
        //        // إجراء التحقق من عدم تجاوز الكمية المتاحة هنا
        //        if (newQuantity <= item.DstpItemQty && newQuantity != 0) // ضع هنا الشرط المناسب
        //        {
        //            item.DstpItemQty = newQuantity;
        //            _context.SaveChanges();
        //            return Json(new { success = true, message = "تم تحديث الكمية بنجاح." });
        //        }
        //        else
        //        {
        //            return Json(new { success = false, message = "الكمية المطلوبة تتجاوز الكمية المتاحة." });
        //        }
        //    }
        //    else
        //    {
        //        return Json(new { success = false, message = "العنصر غير موجود." });
        //    }
        //}

        [HttpPost]
        public IActionResult FinishOrder(decimal OrderNo)
        {
            var order = _context.ElDstpOrderHds.SingleOrDefault(o => o.DstpSrl == OrderNo);
            if (order != null)
            {
                order.Status = 2;
                order.DstpCreateDate = DateTime.Now;
                var userid1 = User.Identity.GetUserId();
                var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email, o.UserName }).Where(m => m.Id == userid1).SingleOrDefault();
                order.DstpCreateUser = username.UserName.ToString();
                _context.SaveChanges();
                return Json(new { success = true, message = "تم إنهاء الطلب بنجاح." });
            }
            else
            {
                return Json(new { success = false, message = "لم يتم العثور على الطلب." });
            }
        }




        public Int64 GetUserBranch()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            ViewBag.Branch_id = username.BRANCHID.ToString();
            return (Int64.Parse(username.BRANCHID.ToString()));

        }



        [HttpPost]
        public JsonResult GetUserBranch1()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            long BRANCHID = long.Parse(username.BRANCHID.ToString());
            return new JsonResult(BRANCHID);

        }


        public Mixed_Dstp_HD_DTL Get_Header_Details(Mixed_Dstp_HD_DTL MHD)
        {

            var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");

            List<ElDstpOrderDtl> query = (from d in _context.ElDstpOrderDtls
                                          join h in _context.ElDstpOrderHds on d.DstpDtlSer equals h.DstpSrl
                                          where (h.Status == 3 || h.Status == 2) && d.DstpDtlMarketId == GetUserBranch() && d.Flag==1
                                          select d).ToList();

            List<ElDstpOrderHd> query2 = (from h in _context.ElDstpOrderHds
                                         join d in _context.ElDstpOrderDtls on h.DstpSrl equals d.DstpDtlSer
                                          where (h.Status == 3 || h.Status == 2) && d.DstpDtlMarketId == GetUserBranch() && d.Flag == 1
                                          select h).ToList();




            //var query = (from d in _context.ElDstpOrderDtls
            //                 join h in _context.ElDstpOrderHds on d.DstpDtlSer equals h.DstpSrl
            //                 where h.Flag == 2 && d.DstpDtlMarketId==GetUserBranch()
            //                 select new
            //                 {
            //                     DstpDtlSer = d.DstpDtlSer,
            //                     DstpDtlItemName = d.DstpDtlItemName,
            //                     DstpDtlMarketId = d.DstpDtlMarketId,
            //                     DstpDtlMarketName = d.DstpDtlMarketName,
            //                     DstpItemQty = d.DstpItemQty,
            //                     DstpSeq = d.DstpSeq,
            //                     Dstpitennum = d.Dstpitennum,
            //                     DstpSrl = h.DstpSrl,
            //                     DstpItemsNo = h.DstpItemsNo,
            //                     DstpItemBar = h.DstpItemBar,
            //                     DstpItemDesc = h.DstpItemDesc,
            //                     DstpMarketId = h.DstpMarketId,
            //                     DstpMarketName = h.DstpMarketName,
            //                     DstpCreateUser = h.DstpCreateUser,
            //                     Flag = h.Flag,
            //                     Status = h.Status,
            //                     DstpStoreNo = h.DstpStoreNo
            //                 }).ToList();



            var model = new Mixed_Dstp_HD_DTL()
            {
                //ElD_HD_Collection = _context.ElDstpOrderHds.Where(e => e.Flag == 2).ToList(),
                ElD_HD_Collection = query2.AsEnumerable(),
                ElD_DTL_Collection = query.AsEnumerable(),
                Market_Collection = _context.OrdersMarkets.ToList(),
                OrdersLookupTable= _context.OrdersLookupTables.ToList()

            };

            return (model);

        }
    }

}
