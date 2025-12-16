
using MCE_Electronic_Orders.Auth;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNet.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "view_orders,view_finished_orders,admin")]
    public class OrdersController : Controller
    {
        private readonly ModelContext _context;
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();
        private readonly IConfiguration _configuration;

        public OrdersController(ModelContext context, AppIdentityDbContext iden, IConfiguration configuration)
        {
            _context = context;
            _contextUsers = iden;
            _configuration = configuration;
        }

        [Authorize(Roles = "view_orders,admin")]
        public ActionResult Index()
        {
            return View(GetHeaderDetails2());
        }

        [Authorize(Roles = "view_finished_orders,admin")]
        public ActionResult getfinshedorders()
        {

            return View(GetHeaderDetails());
        }

        [HttpPost]
        public IActionResult getfinshedorders(decimal OrderNo)
        {
            var order = _context.MarketBranchHds.SingleOrDefault(o => o.OrderNo == OrderNo);
            if (order != null)
            {
                order.Status = 3;
                order.ModifiedDate = DateTime.Now;
                var userid1 = User.Identity.GetUserId();
                var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email, o.UserName }).Where(m => m.Id == userid1).SingleOrDefault();
                order.ModifiedUser = username.UserName.ToString();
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


        public Mixed GetHeaderDetails()
        {
            GetUserBranch();
            List<MarketBranchDtl> query = (from d in _context.MarketBranchDtls
                                            join h in _context.MarketBranchHds on d.OrderNo equals h.OrderNo
                                          where h.Flag == 1
                                          select d).ToList();
            var tables = new Mixed
            {
                MarketBranchHds = _context.MarketBranchHds.Where(a => a.BranchNo == GetUserBranch() && a.Flag==1).OrderByDescending(x => x.OrderNo),

                MarketBranchDtls = query.AsEnumerable(),

                OrdersMarket = _context.OrdersMarkets.ToList(),

                OrdersLookupTable = _context.OrdersLookupTables.ToList()

            };

            return tables;
        }

        public Mixed GetHeaderDetails2()
        {
            var branchno = GetUserBranch();
            List<MarketBranchDtl> query = (from d in _context.MarketBranchDtls
                                           join h in _context.MarketBranchHds on d.OrderNo equals h.OrderNo
                                           where h.Flag == 1 && h.CompNo == branchno
                                           select d).ToList();
            var tables = new Mixed
            {
                MarketBranchHds = _context.MarketBranchHds.Where(a => a.CompNo == branchno && a.Flag == 1).OrderByDescending(x => x.OrderNo),

                MarketBranchDtls = query.AsEnumerable(),

                OrdersMarket = _context.OrdersMarkets.ToList(),

                OrdersLookupTable = _context.OrdersLookupTables.ToList()

            };

            return tables;
        }


        [HttpPost]
        public IActionResult Index(MarketBranchHd id)
        {
            MarketBranchHd u = (from c in this._context.MarketBranchHds
                                where (c.OrderNo == _context.MarketBranchHds.SingleOrDefault().OrderNo && c.Flag == 1)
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

        public IActionResult GetDetails(decimal orderNo)
        {
            var details = _context.MarketBranchDtls
                .Where(d => d.OrderNo == orderNo)
                .ToList();
            var header = _context.MarketBranchHds
               .Where(d => d.OrderNo == orderNo)
               .ToList();
            for (int i = 0; i < details.Count; i++)
            {
                var itm_name = _context.CommdivViews.Where(a => a.ItemCode == details[i].ItemNo.ToString()).ToList();
                details[i].ItemName = itm_name[0].FullName;

                details[i].flag = header[0].Flag;
        var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 1 && a.Code == details[i].ItemStatus).FirstOrDefault();

                details[i].ItemStatus2 = itm_status.Descertion;
            details[i].OrderStatus = header[0].Status;
            }
        

            return Json(details);
    }

    public IActionResult EditQuantity(decimal itemNo, int newQuantity, decimal OrderNo)
    {
        //var Ordern = _context.MarketBranchDtls.Select(s => s.OrderNo).Where(x => x.Equals(itemNo)).ToString().SingleOrDefault();
        var item = _context.MarketBranchDtls.Where(d => d.ItemNo == itemNo
        && d.OrderNo == OrderNo && d.ItemStatus == 1).SingleOrDefault();

        if (item != null)
        {
            // إجراء التحقق من عدم تجاوز الكمية المتاحة هنا
            if (newQuantity <= item.ItemQty && newQuantity != 0) // ضع هنا الشرط المناسب
            {
                item.ItemQty = newQuantity;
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
    public IActionResult FinishOrder(decimal OrderNo)
    {
        var order = _context.MarketBranchHds.SingleOrDefault(o => o.OrderNo == OrderNo);
        if (order != null)
        {
            order.Status = 2;
            order.ModifiedDate = DateTime.Now;
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email, o.UserName }).Where(m => m.Id == userid1).SingleOrDefault();
            order.ModifiedUser = username.UserName.ToString();

            try
            {
//                OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
//                using (constr)
//                {
//                    OracleCommand cmd = new OracleCommand();
//                    constr.Open();
//                    cmd.Connection = constr;
//                    cmd.CommandText = "ORDERS_MARKET_BRANCH";

//                    cmd.CommandType = CommandType.StoredProcedure;
//cmd.Parameters.Add("BRANCH_ORDER_NO", OracleDbType.Int64).Value = Convert.ToInt64(OrderNo);

//                    cmd.ExecuteNonQuery();
//                    constr.Close();
                    _context.SaveChanges();
                    return Json(new { success = true, message = "تم إنهاء الطلب بنجاح." });

                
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

    public IActionResult Delete(Int64 itemId, Int64 orderno, Mixed_Header_Details MHD)
    {
        MarketBranchDtl DTL2 = _context.MarketBranchDtls.Where(f => f.ItemNo == itemId && f.OrderNo == orderno).FirstOrDefault();
        if (DTL2 == null)
        {
            throw new Exception("");
        }
        DTL2.ItemStatus = 3;
        DTL2.ModifiedDate = DateTime.Now;
        DTL2.ModifiedUser = HttpContext.User.Identity.Name;
        _context.SaveChanges();

        return View(GetHeaderDetails());

    }

    public IActionResult UnDelete(Int64 itemId, Int64 orderno, Mixed_Header_Details MHD)
    {
        MarketBranchDtl DTL2 = _context.MarketBranchDtls.Where(f => f.ItemNo == itemId && f.OrderNo == orderno).FirstOrDefault();
        if (DTL2 == null)
        {
            throw new Exception("");
        }
        DTL2.ItemStatus = 1;
        DTL2.ModifiedDate = DateTime.Now;
        DTL2.ModifiedUser = HttpContext.User.Identity.Name;
        _context.SaveChanges();
        GetUserBranch();


        return View(GetHeaderDetails());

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










