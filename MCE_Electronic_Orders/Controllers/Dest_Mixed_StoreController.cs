using MCE_Electronic_Orders.Models;
using Microsoft.AspNet.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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
    [Authorize]
    public class Dest_Mixed_StoreController : Controller
    {
        private readonly ModelContext _context;
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _HttpContextAccessor;



        public Dest_Mixed_StoreController(ModelContext context, AppIdentityDbContext iden, IConfiguration configuration,IHttpContextAccessor HttpContextAccessor)
        {
            _context = context;
            _contextUsers = iden;
            _configuration = configuration;
            _HttpContextAccessor = HttpContextAccessor;

        }

        [Authorize(Roles = "market,admin,supply_inv")]
        public ActionResult Index(distrputionmix DTL)
        {


            return View(Get_Header_Details(DTL));
        }


        public IActionResult GetDetails_Market(decimal marketid)
        {
            var details = _context.ElDstpOrderDtls
                .Where(d => d.DstpDtlMarketId == marketid)
                .ToList();
            var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 1).ToList();
            return Json(details);
        }

        [Authorize(Roles = "store,admin")]
        public ActionResult Fineshed_Dest_Store()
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


        public distrputionmix Indexpages(int p = 1, int s = 10)
        {
            //         var x =
            //from d in _context.MarketBranchHds
            //join m in _context.OrdersMarkets on d.BranchNo equals m.MarketId
            //select d.AggNo + d.BranchNo + d.CompName + d.CompNo + d.CreatedDate + d.CreatedUser +
            //            d.Flag + d.ModifiedDate + d.ModifiedUser + d.OrderNo + d.ReceiptSer + d.RequsetDate + d.Status + m.MarketId + m.MarketName;

            var tables = new distrputionmix
            {
                ElDstpOrderDtls = _context.ElDstpOrderDtls.ToList(),

                ElDstpOrderHds = _context.ElDstpOrderHds.OrderBy(x => x.DstpCreateDate).Skip((p - 1) * s).Take(s),

                OrdersMarket = _context.OrdersMarkets.ToList(),

                OrdersLookupTable = _context.OrdersLookupTables.ToList()

            };

            ViewBag.TotalRecords = _context.ElDstpOrderHds.Count();
            ViewBag.PageNo = p;
            ViewBag.PageSize = s;


            return tables;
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
                               where (c.DstpSrl == _context.ElDstpOrderHds.SingleOrDefault().DstpSrl && c.Status == 2)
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
        public List<SelectListItem> _market1 { get; set; }
        [HttpPost]
        public IActionResult Edit_check_flag(Int64 cap, List<string> Checked_Markets, distrputionmix DTL, ElDstpOrderHd MHD)
        {

            try
            {
                for (int i = 0; i < Checked_Markets.Count; i++)
                {


                    ElDstpOrderDtl flag_update = _context.ElDstpOrderDtls.FirstOrDefault(x => x.DstpDtlSer == cap && x.Flag == 0 && x.DstpDtlMarketId == long.Parse(Checked_Markets[i].ToString()));
                    //ElDstpOrderHd flag_update = _context.ElDstpOrderHds.FirstOrDefault(x => x.DstpSrl == cap && x.Status == 2 && x.DstpMarketId== long.Parse(Checked_Markets[i].ToString()));

                    if (flag_update != null)
                    {

                        flag_update.Flag = 1;
                    }

                    _context.Update(flag_update);

                    try
                    {
                        int m_id = int.Parse(Checked_Markets[i]);
                        OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
                        using (constr)
                        {
                            OracleCommand cmd = new OracleCommand();
                            constr.Open();
                            cmd.Connection = constr;
                            cmd.CommandText = "ORDERS_EL_DSTP_ORDER";
                            cmd.CommandType = CommandType.StoredProcedure;
                            cmd.Parameters.Add("ORDER_NO", OracleDbType.Int64).Value = cap;
                            cmd.Parameters.Add("MARKET_ID", OracleDbType.Int64).Value = m_id;
                            cmd.ExecuteNonQuery();
                            constr.Close();
                            _context.SaveChanges();
                        }
                    }
                    catch (Exception ex)
                    {

                        return Json(new { success = false, message = "لقد وصلت الكمية الى الحد الادنى المسموح صرفه" });

                    }

                    
                }
                var details_rest = _context.ElDstpOrderDtls.Where(x => x.DstpDtlSer == cap && x.Flag == 0).ToList();
                ElDstpOrderHd header = _context.ElDstpOrderHds.FirstOrDefault(x => x.DstpSrl == cap);

                if (details_rest.Count == 0)
                {
                    header.Status = 3;
                    _context.Update(header);
                    _context.SaveChanges();

                }



                ViewBag.Checked_Markets = Checked_Markets;
                ViewBag.cap = cap;
                return Json(new { success = true, message = "تم الحفظ بنجاح" });

            }
            catch (Exception ex)
            {

            }

            //return View("Spend_Income_EL_Orders_Supply_RPT", "Reporting");
            return View("Index", Get_Header_Details(DTL));
            //distrputionmix DTL = new distrputionmix();

        }

        public IActionResult GetDetails(decimal orderNo)
        {
            var details = _context.ElDstpOrderDtls
                .Where(d => d.DstpDtlSer == orderNo && d.Flag == 0)
                .ToList();
            var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 1).ToList();
            return Json(details);
        }



        //public IActionResult GetDetails(decimal orderNo)
        //{
        //    var details = _context.ElDstpOrderDtls
        //        .Where(d => d.DstpDtlSer == orderNo)
        //        .ToList();

        //    return Json(details);
        //}

        public IActionResult EditQuantity(decimal itemNo, int newQuantity, decimal OrderNo)
        {
            //var Ordern = _context.MarketBranchDtls.Select(s => s.OrderNo).Where(x => x.Equals(itemNo)).ToString().SingleOrDefault();
            var item = _context.ElDstpOrderDtls.Where(d => d.Dstpitennum == itemNo.ToString()
            && d.DstpDtlSer == OrderNo).SingleOrDefault();

            if (item != null)
            {
                // إجراء التحقق من عدم تجاوز الكمية المتاحة هنا
                if (newQuantity <= item.DstpItemQty && newQuantity != 0) // ضع هنا الشرط المناسب
                {
                    item.DstpItemQty = newQuantity;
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

        public distrputionmix Get_Header_Details(distrputionmix MHD)
        {
            var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");
            List<ElDstpOrderDtl> query = (from d in _context.ElDstpOrderDtls
                                          join h in _context.ElDstpOrderHds on d.DstpDtlSer equals h.DstpSrl
                                          where h.Status == 2
                                          select d).ToList();


            var model = new distrputionmix()
            {
                ElDstpOrderHds = _context.ElDstpOrderHds.Where(e => e.Status == 2).ToList(),
                ElDstpOrderDtls = query.AsEnumerable(),
                OrdersMarket = _context.OrdersMarkets.ToList(),

            };

            return (model);

        }


        [HttpPost]
        public JsonResult GetUserBranch1()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            long BRANCHID = long.Parse(username.BRANCHID.ToString());
            return new JsonResult(BRANCHID);

        }


    }

}
