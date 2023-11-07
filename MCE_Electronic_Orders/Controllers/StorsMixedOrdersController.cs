using MCE_Electronic_Orders.Models;
using Microsoft.AspNet.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin,comp,store")]
    public class StorsMixedOrdersController : Controller
    {
        private readonly ModelContext _context;
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();
        private readonly IConfiguration _configuration;

        public StorsMixedOrdersController(ModelContext context, AppIdentityDbContext iden, IConfiguration configuration)
        {
            _context = context;
            _contextUsers = iden;
            _configuration = configuration;
        }

        [Authorize(Roles = "comp,admin")]
        public ActionResult Index()
        {

            int pp, ss;
            try
            {
                var xx = Request.QueryString.Value;
                // Get a substring between two strings
                int firstStringPosition = xx.ToString().IndexOf("p=");
                int secondStringPosition = xx.ToString().IndexOf("s=");
                int thirdStringPosition = xx.ToString().IndexOf("&");
                string p = xx.ToString().Substring(firstStringPosition + 2, thirdStringPosition - 3);
                string s = xx.ToString().Substring(secondStringPosition + 2);

                pp = int.Parse(p);
                ss = int.Parse(s);
                GetUserBranch();
            }
            catch (Exception)
            {

                pp = 1;
                ss = 10;

                GetUserBranch();

            }
            return View(Indexpages(pp, ss));
        }

        [Authorize(Roles = "store,admin")]
        public ActionResult FineshedOrderStore()
        {

            int pp, ss;
            try
            {
                var xx = Request.QueryString.Value;
                // Get a substring between two strings
                int firstStringPosition = xx.ToString().IndexOf("p=");
                int secondStringPosition = xx.ToString().IndexOf("s=");
                int thirdStringPosition = xx.ToString().IndexOf("&");
                string p = xx.ToString().Substring(firstStringPosition + 2, thirdStringPosition - 3);
                string s = xx.ToString().Substring(secondStringPosition + 2);

                pp = int.Parse(p);
                ss = int.Parse(s);
                GetUserBranch();
            }
            catch (Exception)
            {

                pp = 1;
                ss = 10;

                GetUserBranch();

            }
            return View(Indexpages(pp, ss));
        }

        [HttpPost]
        [Authorize(Roles = "store,admin")]
        public IActionResult FineshedOrderStore(decimal OrderNo)
        {
            var order = _context.OrdersStorsHds.SingleOrDefault(o => o.OrdersReqNo == OrderNo);
            if (order != null)
            {
                order.OrdersStatus = 3;
                order.OrdersCreateddate = DateTime.Now;
                var userid1 = User.Identity.GetUserId();
                var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email, o.UserName }).Where(m => m.Id == userid1).SingleOrDefault();
                order.OrdersModifieduser = username.UserName.ToString();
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


        public StoresMixedViews Indexpages(int p = 1, int s = 10)
        {
           
            var tables = new StoresMixedViews
            {
                OrdersStoreDtls = _context.OrdersStoreDtls.ToList(),

                OrdersStorsHds = _context.OrdersStorsHds.OrderBy(x => x.OrdersCreateddate),
                //OrdersStorsHds = _context.OrdersStorsHds.OrderBy(x => x.OrdersCreateddate).Skip((p - 1) * s).Take(s),

                OrdersMarket = _context.OrdersMarkets.ToList(),

                OrdersLookupTable = _context.OrdersLookupTables.ToList()

            };

            ViewBag.TotalRecords = _context.OrdersStorsHds.Count();
            ViewBag.PageNo = p;
            ViewBag.PageSize = s;


            return tables;
        }



        [HttpPost]
        public IActionResult Index(OrdersStorsHd id)
        {
            OrdersStorsHd u = (from c in this._context.OrdersStorsHds
                               where (c.OrdersReqNo == _context.OrdersStorsHds.SingleOrDefault().OrdersReqNo && c.OrdersFlag == 1)
                               select c).FirstOrDefault();
            GetUserBranch();



            //OrdersStorsHd u = _context.OrdersStorsHds.Where(c => c.OrdersReqNo == _context.OrdersStorsHds.SingleOrDefault().OrdersReqNo && c.OrdersFlag == 1).FirstOrDefault();


            if (u != null)
            {
                u.OrdersStatus = 1;

                this._context.SaveChanges();
                ViewBag.Message = "Customer record updated.";
            }
            else
            {
                ViewBag.Message = "Customer not found.";
            }

            return View();
        }



        //public IActionResult GetDetails(decimal orderNo)
        //{
        //    var details = _context.OrdersStoreDtls
        //        .Where(d => d.OrderDtlNo == orderNo)
        //        .ToList();

        //    return Json(details);
        //}

        public IActionResult GetDetails(decimal orderDtlNo)
        {
            var details = _context.OrdersStoreDtls
                .Where(d => d.OrderDtlNo == orderDtlNo)
                .ToList();
            var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 1 && a.Code == details[0].DtlItemstatus).ToList();
            details[0].DtlItItemStatus2 = itm_status[0].Descertion;
            return Json(details);
        }

        public IActionResult EditQuantity(decimal itemNo, int newQuantity, decimal OrderNo)
        {
            
            var item = _context.OrdersStoreDtls.Where(d => d.DtlItemno == itemNo
            && d.OrderDtlNo == OrderNo && d.DtlItemstatus == 1).SingleOrDefault();

            if (item != null)
            {
                // إجراء التحقق من عدم تجاوز الكمية المتاحة هنا
                if (newQuantity <= item.DtlItemQty && newQuantity != 0) // ضع هنا الشرط المناسب
                {
                    item.DtlItemQty = newQuantity;
                    _context.SaveChanges();
                    return Json(new { success = true, message = "تم تحديث الكمية بنجاح." });
                }
                else
                {
                    return Json(new { success = false, message = "الكمية المطلوبة تتجاوز الكمية المتاحة." });
                }
            }
            else
            {
                return Json(new { success = false, message = "العنصر غير موجود." });
            }
        }

        [HttpPost]
        public IActionResult FinishOrder(decimal ordersReqNo)
        {
            var order = _context.OrdersStorsHds.SingleOrDefault(o => o.OrdersReqNo == ordersReqNo);
            if (order != null)
            {
                order.OrdersStatus = 2;
                order.OrdersCreateddate = DateTime.Now;
                var userid1 = User.Identity.GetUserId();
                var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email, o.UserName }).Where(m => m.Id == userid1).SingleOrDefault();
                order.OrdersModifieduser = username.UserName.ToString();
                try
                {
                    OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                    using (constr)
                    {
                        OracleCommand cmd = new OracleCommand();
                        constr.Open();
                        cmd.Connection = constr;
                        cmd.CommandText = "ORDERS_STORES_TRANSACTION";
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("ORDER_NO", OracleDbType.Int64).Value = ordersReqNo;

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

        public IActionResult Delete(Int64 itemId, Int64 orderno, Mixed_Stors_Hd_Dtls HD)
        {
            OrdersStoreDtl DTL2 = _context.OrdersStoreDtls.Where(f => f.DtlItemno == itemId && f.OrderDtlNo == orderno).FirstOrDefault();
            if (DTL2 == null)
            {
                throw new Exception("");
            }
            DTL2.DtlItemstatus = 3;
            DTL2.DtlModifiedDate = DateTime.Now;
            DTL2.DtlModifiedUser = HttpContext.User.Identity.Name;
            _context.SaveChanges();


            int pp, ss;
            try
            {
                var xx = Request.QueryString.Value;
                // Get a substring between two strings
                int firstStringPosition = xx.ToString().IndexOf("p=");
                int secondStringPosition = xx.ToString().IndexOf("s=");
                int thirdStringPosition = xx.ToString().IndexOf("&");
                string p = xx.ToString().Substring(firstStringPosition + 2, thirdStringPosition - 3);
                string s = xx.ToString().Substring(secondStringPosition + 2);

                pp = int.Parse(p);
                ss = int.Parse(s);
                GetUserBranch();
            }
            catch (Exception)
            {

                pp = 1;
                ss = 10;

                GetUserBranch();

            }
            return View(Indexpages(pp, ss));

        }

        public IActionResult UnDelete(Int64 itemId, Int64 orderno, Mixed_Stors_Hd_Dtls HD)
        {
            OrdersStoreDtl DTL2 = _context.OrdersStoreDtls.Where(f => f.DtlItemno == itemId && f.OrderDtlNo == orderno).FirstOrDefault();
            if (DTL2 == null)
            {
                throw new Exception("");
            }
            DTL2.DtlItemstatus = 1;
            DTL2.DtlModifiedDate = DateTime.Now;
            DTL2.DtlModifiedUser = HttpContext.User.Identity.Name;
            _context.SaveChanges();
            GetUserBranch();

            int pp, ss;
            try
            {
                var xx = Request.QueryString.Value;
                // Get a substring between two strings
                int firstStringPosition = xx.ToString().IndexOf("p=");
                int secondStringPosition = xx.ToString().IndexOf("s=");
                int thirdStringPosition = xx.ToString().IndexOf("&");
                string p = xx.ToString().Substring(firstStringPosition + 2, thirdStringPosition - 3);
                string s = xx.ToString().Substring(secondStringPosition + 2);

                pp = int.Parse(p);
                ss = int.Parse(s);
                GetUserBranch();
            }
            catch (Exception)
            {

                pp = 1;
                ss = 10;

                GetUserBranch();

            }
            return View(Indexpages(pp, ss));

        }

        [HttpPost]
        public JsonResult GetUserBranch1()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            long BRANCHID = long.Parse(username.BRANCHID.ToString());
            return new JsonResult(BRANCHID);

        }

        [AllowAnonymous]
        public ActionResult Datatable()
        {
            return View();
        }
    }

}










