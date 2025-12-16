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
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Authorization;
using ClosedXML.Excel;
using System.IO;
using System.Text;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.Xml;
using Nancy.Json;
using MCE_Electronic_Orders.Auth;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "create_electronic_distribution,view_distributions,view_market_distributions,inquiry_distributions,admin")]
    public class ElDstpOrderHdsController : Controller
    {
        private readonly IConfiguration _configuration;

        private readonly ModelContext _context;
        long Max;
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();
        public ElDstpOrderHdsController(ModelContext context, AppIdentityDbContext iden, IConfiguration configuration)
        {

            _contextUsers = iden;
            _context = context;
            _configuration = configuration;
        }

        [Authorize(Roles = "exchange_order,admin")]
        public IActionResult Create(Mixed_Dstp_HD_DTL des, int type, int code)
        {
            return View(Get_Header_Details(des, type, code, 0,1));

        }
        public Int64 ExecuteStoredProcedure(Int64 mrkno, Int64 itmno)
        {
            try
            {
                OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("MarketsData"));
                using (constr)
                {
                    OracleCommand cmd = new OracleCommand();
                    constr.Open();
                    cmd.Connection = constr;
                    //cmd.CommandText = "MarketsData.GetSaleQty";
                    cmd.CommandText = "select MARKETSDATA.GetSaleQty(" + mrkno + "," + itmno + ") from dual";
                    cmd.CommandText = "select MARKETSDATA.GetSaleQty(" + mrkno + "," + itmno + ") from dual";
                    //cmd.CommandType = CommandType.StoredProcedure;
                    //cmd.Parameters.Add("v_Market", OracleDbType.Int64).Value = mrkno;
                    //cmd.Parameters.Add("v_ItemNo", OracleDbType.NVarchar2).Value = itmno;
                    OracleDataAdapter da = new OracleDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    var QTY = dt.Rows[0][0]; //cmd.ExecuteScalar();
                    constr.Close();
                    return (long)Math.Ceiling(double.Parse(QTY.ToString()));
                }
                //_context.Database.ExecuteSqlInterpolated($"EXEC GetSaleQty {mrkno}, {itmno}");
            }
            catch (Exception ex)
            {

                throw ex;
            }
            
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "exchange_order,admin")]
        public async Task<IActionResult> Create(ElDstpOrderHd elDstpOrderHd, Mixed_Dstp_HD_DTL MHD, int type, int code)
        {
            long orderNo;
            long _Status;
            try
            {
                if (ModelState.IsValid)
                {

                    try
                    {

                        orderNo = long.Parse(_context.ElDstpOrderHds.Where(m => m.Status == 1).Max(o => o.DstpSrl).ToString());
                        if (orderNo == 0)
                        {
                            orderNo = long.Parse(_context.ElDstpOrderHds.Max(o => o.DstpSrl + 1).ToString());

                        }
                        var cc = _context.ElDstpOrderHds.Select(o => new { o.Status, o.DstpSrl }).Where(m => m.DstpSrl == orderNo).SingleOrDefault();
                        if (cc is null)
                        {
                            _Status = -1;
                        }
                        else
                        {
                            _Status = long.Parse(cc.Status.ToString());

                        }

                    }
                    catch (Exception)
                    {

                        _Status = -1;
                    }



                    if (int.Parse(_Status.ToString()) == -1)
                    {
                        _market1 = (from OrdersMarkets in _context.OrdersMarkets
                                    select new SelectListItem
                                    {
                                        Text = OrdersMarkets.MarketName,
                                        Value = OrdersMarkets.StoreCode.ToString()
                                    }).ToList();
                        _market1 = _market1.OrderBy(v => v.Text).Distinct().ToList();
                        string[] MarketId = Request.Form["lstMarkets"].ToString().Split(",");
                        {


                            if (int.Parse(_Status.ToString()) == -1)
                            {

                                //MHD.DstpMarketId = long.Parse(id.ToString());
                                //MHD.DstpMarketId = long.Parse(id.ToString());
                                elDstpOrderHd.DstpSrl = MHD.DstpSrl;
                                elDstpOrderHd.DstpCreateDate = DateTime.Now;
                                elDstpOrderHd.DstpItemsNo = MHD.DstpItemsNo;
                                elDstpOrderHd.DstpCreateUser = HttpContext.User.Identity.Name;
                                elDstpOrderHd.DstpItemDesc = MHD.DstpItemDesc;
                                elDstpOrderHd.Status = 1;
                                elDstpOrderHd.DstpItemBar = MHD.DstpItemBar;
                                //elDstpOrderHd.DstpMarketId = MHD.DstpMarketId;
                                //elDstpOrderHd.DstpMarketName = MHD.DstpMarketName;
                                elDstpOrderHd.DstpStoreNo = MHD.DstpStoreNo;
                                // إضافة بيانات إلى الجدول MarketBranchHd
                                _context.ElDstpOrderHds.Add(elDstpOrderHd);
                                await _context.SaveChangesAsync();
                            }

                            

                            var elDstpOrderDtl2 = new ElDstpOrderDtl();
                            foreach (string id in MarketId)
                            {
                                if (!string.IsNullOrEmpty(id))
                                {

                                    //var aa = elDstpOrderDtl2.Dstpitennum.ToString();
                                    string name = _market1.Where(x => x.Value == id).FirstOrDefault().Text;
                                    //ExecuteStoredProcedure(long.Parse(id),long.Parse(aa));

                                    //Message += "Id: " + id + "  Fruit Name: " + name + "\\n";

                                    // إضافة بيانات إلى الجدول MarketBranchDtl
                                    var ab = long.Parse(elDstpOrderHd.DstpItemsNo.ToString());
                                    var QTY = ExecuteStoredProcedure(long.Parse(id), ab);
                                   
                                    if (QTY>=0)
                                    {
                                        elDstpOrderDtl2 = new ElDstpOrderDtl
                                        {
                                            DstpDtlSer = elDstpOrderHd.DstpSrl,
                                        DstpDtlItemName = elDstpOrderHd.DstpItemDesc,
                                        DstpDtlMarketName = name.ToString(),
                                        DstpDtlMarketId = long.Parse(id.ToString()),
                                        DstpItemQty = QTY,
                                        Flag = 0,
                                        Dstpitennum = elDstpOrderHd.DstpItemsNo.ToString(),
                                        DstpSeq = int.Parse(id.ToString())
                                     
                                        //};
                                        };
                                        //_context.ElDstpOrderDtls.Attach(elDstpOrderDtl2).State= EntityState.Added;
                                        _context.ElDstpOrderDtls.Add(elDstpOrderDtl2);



                                    }
                                }
                                 
                                //return View(Get_Header_Details(MHD));
                            }
                            await _context.SaveChangesAsync();

                        }
                        return View("Create", Get_Header_Details(MHD, type, code, 0, 1));

                    }

                    else
                    {

                        //إضافة بيانات إلى الجدول MarketBranchDtl


                        _market1 = (from OrdersMarkets in _context.OrdersMarkets
                                    select new SelectListItem
                                    {
                                        Text = OrdersMarkets.MarketName,
                                        Value = OrdersMarkets.StoreCode.ToString()
                                    }).ToList();
                        _market1 = _market1.OrderBy(v => v.Text).Distinct().ToList();
                        string[] MarketId = Request.Form["lstMarkets"].ToString().Split(",");
                        {
                            orderNo = long.Parse(_context.ElDstpOrderHds.Where(m => m.Status == 1).Max(o => o.DstpSrl).ToString());
                            var elDstpOrderDtl2 = new ElDstpOrderDtl();
                            foreach (string id in MarketId)
                            {
                                if (!string.IsNullOrEmpty(id))
                                {
                                    string name = _market1.Where(x => x.Value == id).FirstOrDefault().Text;

                                    // إضافة بيانات إلى الجدول MarketBranchDtl
                                    var ab = long.Parse(elDstpOrderHd.DstpItemsNo.ToString());
                                    var QTY = ExecuteStoredProcedure(long.Parse(id), ab);
                                    { 
                                        elDstpOrderDtl2 = new ElDstpOrderDtl
                                        {
                                            DstpDtlSer = orderNo,
                                            DstpDtlItemName = elDstpOrderHd.DstpItemDesc,
                                            DstpDtlMarketName = name.ToString(),
                                            DstpDtlMarketId = long.Parse(id.ToString()),
                                            DstpItemQty = QTY,
                                            Flag = 0,
                                            Dstpitennum = elDstpOrderHd.DstpItemsNo.ToString(),

                                            //};
                                        };
                                        _context.ElDstpOrderDtls.Add(elDstpOrderDtl2);
                                    }
                                        



                                }
                                //return View(Get_Header_Details(MHD));
                            }

                        }


                        await _context.SaveChangesAsync();
                        return View(Get_Header_Details(MHD, type, code, 0, 1));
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
                return StatusCode(StatusCodes.Status500InternalServerError, ex);
            }
        }


        [Authorize(Roles = "delete_exchange_order,admin")]
        public async Task<IActionResult> Delete(decimal? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var elDstpOrderHd = await _context.ElDstpOrderHds
                .FirstOrDefaultAsync(m => m.DstpSrl == id);
            if (elDstpOrderHd == null)
            {
                return NotFound();
            }

            return View(elDstpOrderHd);
        }




        public IActionResult Edit_check_flag(Int64 cap, ElDstpOrderHd MHD, Mixed_Dstp_HD_DTL DTL, int type, int code)
        {

            try
            {

                //StoreCheckItemsHd edt_flag = _context.StoreCheckItemsHds.Where(f => f.Flag==0).FirstOrDefault();

                var Max1 = long.Parse(_context.ElDstpOrderHds.Where(e => e.Status == 1).Max(o => o.DstpSrl).ToString());
                ElDstpOrderHd flag_update = _context.ElDstpOrderHds.FirstOrDefault(x => x.DstpSrl == Max1 && x.Status == 1);
                var flag_update1 = _context.ElDstpOrderHds.Select(o => new { o.DstpSrl, o.Status }).Where(m => m.DstpSrl == Max1 && m.Status == 1).SingleOrDefault();

                if (flag_update != null)
                {

                    flag_update.Status = 2;
                    //throw new Exception("");
                }
                //edt_flag.Flag = 1;

                _context.Update(flag_update);
                _context.SaveChanges();
            }
            catch (Exception)
            {


            }
            return View("Create", Get_Header_Details(DTL, type, code, 1,1));
        }

        [HttpPost]
        public JsonResult GetData(string Barcode, Int64 CompNo)

        {
            if (Barcode != null && Barcode.Length >= 8)
            {
                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo });
                var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode }).Where(m => m.Barcode==Barcode || m.ItemCode == Barcode);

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
        public JsonResult GetMaxOrder()
        {
            try
            {

                Max = long.Parse(_context.ElDstpOrderHds.Max(o => o.DstpSrl).ToString());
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
        public JsonResult GetCurr_Status(int type, int code)
        {
            var _Status = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(x => x.Code == code && x.Type == type).OrderBy(v => v.Type);

            return new JsonResult(_Status);

        }
        // POST: ElDstpOrderHds/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "delete_exchange_order,admin")]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            var elDstpOrderHd = await _context.ElDstpOrderHds.FindAsync(id);
            _context.ElDstpOrderHds.Remove(elDstpOrderHd);
            await _context.SaveChangesAsync();
            return RedirectToAction("Create");
        }
        [HttpPost]
        public IActionResult GetDetails(decimal orderNo)
        {
            var details = _context.ElDstpOrderDtls
                .Where(d => d.DstpDtlSer == orderNo)
                .ToList();

            return Json(details);
        }

        public Int64 GetUserBranch()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            ViewBag.Branch_id = username.BRANCHID.ToString();
            return (Int64.Parse(username.BRANCHID.ToString()));

        }
        private bool ElDstpOrderHdExists(decimal id)
        {
            return _context.ElDstpOrderHds.Any(e => e.DstpSrl == id);
        }



        public string Message { get; set; }
        public List<SelectListItem> _market1 { get; set; }








        public Mixed_Dstp_HD_DTL Get_Header_Details(Mixed_Dstp_HD_DTL MHD, int type, int code, int flag, int status)
        {
            var _Status = _context.OrdersLookupTables.Select(o => new { o.Type, o.Code, o.Descertion }).Where(x => x.Code == code && x.Type == type).OrderBy(v => v.Type);

            var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");
            List<ElDstpOrderDtl> query = (from d in _context.ElDstpOrderDtls
                                          join h in _context.ElDstpOrderHds on d.DstpDtlSer equals h.DstpSrl
                                          where h.Status == status && d.Flag == flag
                                          select d).ToList();

            List<ElDstpOrderHd> query2 = (from d in _context.ElDstpOrderHds
                                          join h in _context.ElDstpOrderDtls on d.DstpSrl equals h.DstpDtlSer
                                          where h.Flag == flag && d.Status == status
                                          select d).Distinct().ToList();
            var model = new Mixed_Dstp_HD_DTL()
            {
                ElD_HD_Collection = query2.AsEnumerable(),
                ElD_DTL_Collection = query.AsEnumerable(),
                Market_Collection = _context.OrdersMarkets.ToList(),
                OrdersLookupTable = _context.OrdersLookupTables.ToList()

            };
            return (model);

        }


        //Stores ////////////////////////////////////////////// المستودعات

        [Authorize(Roles = "inquiry_exchange_order,admin")]
        public ActionResult Index(Mixed_Dstp_HD_DTL DTL, int type, int code)
        {


            return View(Get_Header_Details(DTL, type, code, 0,2));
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




        public Mixed_Dstp_HD_DTL Indexpages(int p = 1, int s = 10)
        {
            //         var x =
            //from d in _context.MarketBranchHds
            //join m in _context.OrdersMarkets on d.BranchNo equals m.MarketId
            //select d.AggNo + d.BranchNo + d.CompName + d.CompNo + d.CreatedDate + d.CreatedUser +
            //            d.Flag + d.ModifiedDate + d.ModifiedUser + d.OrderNo + d.ReceiptSer + d.RequsetDate + d.Status + m.MarketId + m.MarketName;

            var tables = new Mixed_Dstp_HD_DTL
            {
                ElD_DTL_Collection = _context.ElDstpOrderDtls.ToList(),

                ElD_HD_Collection = _context.ElDstpOrderHds.OrderBy(x => x.DstpCreateDate).Skip((p - 1) * s).Take(s),

                Market_Collection = _context.OrdersMarkets.ToList(),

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

        //public List<SelectListItem> _market1 { get; set; }

        public IActionResult Edit_check_flag2(long cap, Mixed_Dstp_HD_DTL DTL, ElDstpOrderHd MHD, int type, int code)
        {
            try
            {
                var orderDetails = _context.ElDstpOrderDtls.Where(x => x.DstpDtlSer == cap);
                foreach (var detail in orderDetails)
                {
                    detail.Flag = 1; // Set the flag to 1 for all records
                }

                //StoreCheckItemsHd edt_flag = _context.StoreCheckItemsHds.Where(f => f.Flag==0).FirstOrDefault();

                var Max1 = long.Parse(_context.ElDstpOrderHds.Where(e => e.Status == 2).Max(o => o.DstpSrl).ToString());
                    ElDstpOrderHd flag_update = _context.ElDstpOrderHds.FirstOrDefault(x => x.DstpSrl == Max1 && x.Status == 2);
                    var flag_update1 = _context.ElDstpOrderHds.Select(o => new { o.DstpSrl, o.Status }).Where(m => m.DstpSrl == Max1 && m.Status == 2).SingleOrDefault();

                    if (flag_update != null)
                    {

                        flag_update.Status = 3;
                        //throw new Exception("");
                    }
                    //edt_flag.Flag = 1;

                    _context.Update(flag_update);
                    _context.SaveChanges();
                var header = _context.ElDstpOrderHds.FirstOrDefault(x => x.DstpSrl == cap);
                if (header != null)
                {
                    header.Status = 3;
                    _context.Update(header);
                    _context.SaveChanges();
                }

                
            }
            catch (Exception)
            {

                return View("Index", Get_Header_Details(DTL, type, code, 1, 2));
            }
            //try
            //{
            //    for (int i = 0; i < Checked_Markets.Count; i++)
            //    {


            //        ElDstpOrderDtl flag_update = _context.ElDstpOrderDtls.FirstOrDefault(x => x.DstpDtlSer == cap && x.Flag == 0 && x.DstpDtlMarketId == long.Parse(Checked_Markets[i].ToString()));
            //        //ElDstpOrderHd status_update = _context.ElDstpOrderHds.FirstOrDefault(x => x.DstpSrl == cap);

            //        if (flag_update != null)
            //        {

            //            flag_update.Flag = 1;
            //        }

            //        _context.Update(flag_update);

            //        try
            //        {
            //            int m_id = int.Parse(Checked_Markets[i]);
            //            OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("DefaultConnection"));
            //            using (constr)
            //            {
            //                OracleCommand cmd = new OracleCommand();
            //                constr.Open();
            //                cmd.Connection = constr;
            //                cmd.CommandText = "ORDERS_EL_DSTP_ORDER";
            //                cmd.CommandType = CommandType.StoredProcedure;
            //                cmd.Parameters.Add("ORDER_NO", OracleDbType.Int64).Value = cap;
            //                cmd.Parameters.Add("MARKET_ID", OracleDbType.Int64).Value = m_id;
            //                cmd.ExecuteNonQuery();
            //                constr.Close();
            //                _context.SaveChanges();
            //            }
            //        }
            //        catch (Exception ex)
            //        {

            //            return Json(new { success = false, message = "لقد وصلت الكمية الى الحد الادنى المسموح صرفه" });

            //        }


            //    }
            //    var details_rest = _context.ElDstpOrderDtls.Where(x => x.DstpDtlSer == cap && x.Flag == 0).ToList();
            //    ElDstpOrderHd header = _context.ElDstpOrderHds.FirstOrDefault(x => x.DstpSrl == cap);

            //    if (details_rest.Count == 0)
            //    {
            //        header.Status = 3;
            //        _context.Update(header);
            //        _context.SaveChanges();

            //    }



            //    ViewBag.Checked_Markets = Checked_Markets;
            //    ViewBag.cap = cap;
            //    return Json(new { success = true, message = "تم الحفظ بنجاح" });

            //}
            //catch (Exception ex)
            //{

            //}

            //return View("Spend_Income_EL_Orders_Supply_RPT", "Reporting");
            return View("Index", Get_Header_Details(DTL, type, code, 1,2));
            //distrputionmix DTL = new distrputionmix();

        }

        public IActionResult GetDetails2(decimal orderNo)
        {
            var details = _context.ElDstpOrderDtls
                .Where(d => d.DstpDtlSer == orderNo && d.Flag == 0)
                .ToList();
            var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 1).ToList();
            return Json(details);
        }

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

        public Int64 GetUserBranch2()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            ViewBag.Branch_id = username.BRANCHID.ToString();
            return (Int64.Parse(username.BRANCHID.ToString()));

        }

        public Mixed_Dstp_HD_DTL Get_Header_Details2(Mixed_Dstp_HD_DTL MHD)
        {
            var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");
            List<ElDstpOrderDtl> query = (from d in _context.ElDstpOrderDtls
                                          join h in _context.ElDstpOrderHds on d.DstpDtlSer equals h.DstpSrl
                                          where h.Status == 2
                                          select d).ToList();


            var model = new Mixed_Dstp_HD_DTL()
            {
                ElD_HD_Collection = _context.ElDstpOrderHds.Where(e => e.Status == 2).ToList(),
                ElD_DTL_Collection = query.AsEnumerable(),
                Market_Collection = _context.OrdersMarkets.ToList(),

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

        //////////////////////////markets-----------------الاسواق ////////////////////////////


        [Authorize(Roles = "superviser_store,market,admin")]

        public ActionResult markets(Mixed_Dstp_HD_DTL DTL)
        {

            return View(Get_Header_Details3(DTL));
        }



        [HttpPost]
        public IActionResult Fineshed_Dest_Store3(decimal OrderNo)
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





        public Mixed_Dstp_HD_DTL Indexpages3(int p = 1, int s = 10)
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


        public IActionResult Index3()
        {
            // اعرض الصفحة الخاصة بالتأكيد من قبل المستخدم
            return View();
        }

        [HttpPost]
        public IActionResult Index4(ElDstpOrderHd id)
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
        public IActionResult Edit_check_flag3(Int64 cap, Mixed_Dstp_HD_DTL DTLS)
        {

            try
            {

                //StoreCheckItemsHd edt_flag = _context.StoreCheckItemsHds.Where(f => f.Flag==0).FirstOrDefault();


                ElDstpOrderHd flag_update = _context.ElDstpOrderHds.FirstOrDefault(x => x.DstpSrl == cap && x.Status == 2);
                ElDstpOrderDtl flag_update1 = _context.ElDstpOrderDtls.FirstOrDefault(x => x.DstpDtlSer == cap && x.Flag == 0);

                if (flag_update != null)
                {

                    flag_update.Status = 3;
                    flag_update1.Flag = 1;
                    //throw new Exception("");
                }
                //edt_flag.Flag = 1;

                _context.Update(flag_update);
                _context.Update(flag_update1);
                _context.SaveChanges();
            }
            catch (Exception)
            {


            }

            return View("Index", Get_Header_Details3(DTLS));
        }


        public IActionResult GetDetails3(decimal orderNo)
        {
            var details = _context.ElDstpOrderDtls
                .Where(d => d.DstpDtlSer == orderNo  && d.DstpDtlMarketId == GetUserBranch())
                .ToList();
            var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 1).ToList();
            return Json(details);
        }



        [HttpPost]
        public IActionResult FinishOrder3(decimal OrderNo)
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


        public Int64 GetUserBranch3()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            ViewBag.Branch_id = username.BRANCHID.ToString();
            return (Int64.Parse(username.BRANCHID.ToString()));

        }

        [HttpPost]
        public JsonResult GetUserBranch4()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            long BRANCHID = long.Parse(username.BRANCHID.ToString());
            return new JsonResult(BRANCHID);

        }


        public Mixed_Dstp_HD_DTL Get_Header_Details3(Mixed_Dstp_HD_DTL MHD)
        {

            var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");

            List<ElDstpOrderDtl> query = (from d in _context.ElDstpOrderDtls
                                          join h in _context.ElDstpOrderHds on d.DstpDtlSer equals h.DstpSrl
                                          where (h.Status == 3 || h.Status == 2) && d.DstpDtlMarketId == GetUserBranch() && d.Flag == 0 || d.Flag == 1
                                          select d).ToList();

            List<ElDstpOrderHd> query2 = (from h in _context.ElDstpOrderHds
                                          join d in _context.ElDstpOrderDtls on h.DstpSrl equals d.DstpDtlSer
                                          where (h.Status == 3 || h.Status == 2) && d.DstpDtlMarketId == GetUserBranch() && d.Flag == 0 || d.Flag == 1
                                          select h).ToList();






            var model = new Mixed_Dstp_HD_DTL()
            {
                //ElD_HD_Collection = _context.ElDstpOrderHds.Where(e => e.Flag == 2).ToList(),
                ElD_HD_Collection = query2.AsEnumerable(),
                ElD_DTL_Collection = query.AsEnumerable(),
                Market_Collection = _context.OrdersMarkets.ToList(),
                OrdersLookupTable = _context.OrdersLookupTables.ToList()

            };

            return (model);

        }


        /////////////////search------ البحث///////////////////////////


        public ActionResult search(Mixed_Dstp_HD_DTL DTL, int type, int code)
        {


            return View(Get_Header_Details(DTL, type, code, 1,2));
        }


        [HttpPost]
        [Authorize(Roles = "trade,fin,admin")]
        public IActionResult search()
        {
            Response.Cookies.Delete("DstpSrl");
            Response.Cookies.Delete("DstpItemsNo");
            Response.Cookies.Delete("DateFrom");
            Response.Cookies.Delete("DateTo");
            Response.Cookies.Delete("BookNo");
            Response.Cookies.Delete("DstpItemBar");





            CookieOptions option = new CookieOptions();
            option.Expires = DateTime.Now.AddMinutes(10);

            string DstpSrl = Request.Form["DstpSrl"].FirstOrDefault();
            Response.Cookies.Append("DstpSrl", DstpSrl, option);
            //string DstpDtlMarketName = Request.Form["DstpDtlMarketName"].First();
            string DstpItemsNo = Request.Form["DstpItemsNo"].FirstOrDefault();
            Response.Cookies.Append("DstpItemsNo", DstpItemsNo, option);


            string df = Request.Form["DateFrom"];
            DateTime? DateFrom = string.IsNullOrEmpty(df) ? (DateTime?)null : DateTime.Parse(df);
            Response.Cookies.Append("DateFrom", DateFrom.ToString(), option);

            string dt = Request.Form["DateTo"];
            DateTime? DateTo = string.IsNullOrEmpty(dt) ? (DateTime?)null : DateTime.Parse(dt);
            Response.Cookies.Append("DateTo", DateTo.ToString(), option);


            string BookNo = Request.Form["BookNo"].FirstOrDefault();
            Response.Cookies.Append("BookNo", BookNo, option);

            string DstpItemBar = Request.Form["DstpItemBar"].FirstOrDefault();
            Response.Cookies.Append("DstpItemBar", DstpItemBar, option);







            List<ElDstpOrderDtl> querydtl = new List<ElDstpOrderDtl>();

            var queryHD = _context.ElDstpOrderHds
                .Where(h => (string.IsNullOrEmpty(DstpSrl) || h.DstpSrl == long.Parse(DstpSrl))
                    && (!DateFrom.HasValue || (h.DstpCreateDate >= DateFrom && h.DstpCreateDate <= DateTo))
                    && (string.IsNullOrEmpty(BookNo) || h.BookNo == BookNo)
                    && (string.IsNullOrEmpty(DstpItemBar) || h.DstpItemBar == DstpItemBar)
                    && (string.IsNullOrEmpty(DstpItemsNo) || h.DstpItemsNo == int.Parse(DstpItemsNo)) && (h.Status == 2 || h.Status == 3))
                .ToList();



            if (queryHD.Count > 0)
            {
                for (int i = 0; i < queryHD.Count(); i++)
                {

                    querydtl.AddRange(_context.ElDstpOrderDtls.Where(d => (d.DstpDtlSer == long.Parse(queryHD[i].DstpSrl.ToString()))).ToList());


                }




            }


            else if (queryHD.Count == 0)
            {
                querydtl = _context.ElDstpOrderDtls
                 .Where(d => (string.IsNullOrEmpty(DstpSrl) || d.DstpDtlSer == long.Parse(DstpSrl))
                     && (string.IsNullOrEmpty(DstpItemsNo) || d.Dstpitennum == DstpItemsNo))
                          .ToList();



                queryHD = _context.ElDstpOrderHds
                 .Where(h => (string.IsNullOrEmpty(DstpSrl) || h.DstpSrl == long.Parse(DstpSrl))
                     && (!DateFrom.HasValue || (h.DstpCreateDate >= DateFrom && h.DstpCreateDate <= DateTo))
                     && (string.IsNullOrEmpty(BookNo) || h.BookNo == BookNo)
                     && (string.IsNullOrEmpty(DstpItemBar) || h.DstpItemBar == DstpItemBar)
                     && (string.IsNullOrEmpty(DstpItemsNo) || h.DstpItemsNo == int.Parse(DstpItemsNo))
                     && (h.Status == 2 || h.Status == 3))
                 .ToList();
            }


            var model = new Mixed_Dstp_HD_DTL()
            {
                OrdersLookupTable = _context.OrdersLookupTables.Where(r => r.Type == 10).ToList(),
                ElD_HD_Collection = queryHD.AsEnumerable(),
                ElD_DTL_Collection = querydtl.AsEnumerable()

            };

            return View("search", model);

        }
        public Mixed_Dstp_HD_DTL Get_Master_Details_Companies()
        {
            //var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo });
            //var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode })/*.Where(m => m.Barcode.Contains(barcode ))*/;
            var _VoucherType = _context.OrdersLookupTables.Select(o => new { o.Type, o.Descertion, o.Code }).Where(r => r.Type == 10).Distinct();
            ViewBag.VoucherType = new SelectList(_VoucherType, "Code", "Descertion");
            //var _Markets = _context.OrdersMarkets.Select(o => new { o.MarketId, o.MarketName }).Distinct();
            //ViewBag.Markets = new SelectList(_Markets, "MarketId", "MarketName");

            //List<ElDstpOrderDtl> query = (from i in _context.ElDstpOrderDtls
            //                              join h in _context.ElDstpOrderHds on i.DstpDtlSer equals h.DstpSrl
            //                              where h.Status == 2
            //                              select i).ToList();


            var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");
            List<ElDstpOrderDtl> query = (from d in _context.ElDstpOrderDtls
                                          join h in _context.ElDstpOrderHds on d.DstpDtlSer equals h.DstpSrl
                                          where (h.Status == 2 || h.Status == 3)
                                          select d).ToList();


            var model = new Mixed_Dstp_HD_DTL()
            {
                OrdersLookupTable = _context.OrdersLookupTables.Where(r => r.Type == 10).ToList(),

                ElD_HD_Collection = _context.ElDstpOrderHds.Where(c => c.Status == 2 || c.Status == 3).ToList(),


                ElD_DTL_Collection = query.AsEnumerable()
            };

            return model;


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
                case "Pdf":
                    ExportToPdf(products);
                    break;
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
                worksheet.Cell(currentRow, 1).Value = "ProductID";
                worksheet.Cell(currentRow, 2).Value = "ProductName";
                worksheet.Cell(currentRow, 3).Value = "Price";
                worksheet.Cell(currentRow, 4).Value = "ProductDescription";

                for (int i = 0; i < products.Rows.Count; i++)
                {
                    {
                        currentRow++;
                        worksheet.Cell(currentRow, 1).Value = products.Rows[i]["ProductID"];
                        worksheet.Cell(currentRow, 2).Value = products.Rows[i]["ProductName"];
                        worksheet.Cell(currentRow, 3).Value = products.Rows[i]["Price"];
                        worksheet.Cell(currentRow, 4).Value = products.Rows[i]["ProductDescription"];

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
        private void ExportToPdf(DataTable products)
        {

            if (products.Rows.Count > 0)
            {
                int pdfRowIndex = 1;
                string filename = "ProductDetails-" + DateTime.Now.ToString("dd-MM-yyyy hh_mm_s_tt");
                string filepath = MapPath("\\") + "" + filename + ".pdf";
                Document document = new Document(PageSize.A4, 5f, 5f, 10f, 10f);
                FileStream fs = new FileStream(filepath, FileMode.Create);
                PdfWriter writer = PdfWriter.GetInstance(document, fs);
                document.Open();

                Font font1 = FontFactory.GetFont(FontFactory.COURIER_BOLD, 10);
                Font font2 = FontFactory.GetFont(FontFactory.COURIER, 8);

                float[] columnDefinitionSize = { 2F, 5F, 2F, 5F };
                PdfPTable table;
                PdfPCell cell;

                table = new PdfPTable(columnDefinitionSize)
                {
                    WidthPercentage = 100
                };

                cell = new PdfPCell
                {
                    BackgroundColor = new BaseColor(0xC0, 0xC0, 0xC0)
                };

                table.AddCell(new Phrase("ProductId", font1));
                table.AddCell(new Phrase("ProductName", font1));
                table.AddCell(new Phrase("Price", font1));
                table.AddCell(new Phrase("ProductDescription", font1));
                table.HeaderRows = 1;

                foreach (DataRow data in products.Rows)
                {
                    table.AddCell(new Phrase(data["ProductId"].ToString(), font2));
                    table.AddCell(new Phrase(data["ProductName"].ToString(), font2));
                    table.AddCell(new Phrase(data["Price"].ToString(), font2));
                    table.AddCell(new Phrase(data["ProductDescription"].ToString(), font2));

                    pdfRowIndex++;
                }

                document.Add(table);
                document.Close();
                document.CloseDocument();
                document.Dispose();
                writer.Close();
                writer.Dispose();
                fs.Close();
                fs.Dispose();

                FileStream sourceFile = new FileStream(filepath, FileMode.Open);
                float fileSize = 0;
                fileSize = sourceFile.Length;
                byte[] getContent = new byte[Convert.ToInt32(Math.Truncate(fileSize))];
                sourceFile.Read(getContent, 0, Convert.ToInt32(sourceFile.Length));
                sourceFile.Close();
                Response.Clear();
                Response.Headers.Clear();
                Response.ContentType = "application/pdf";
                Response.Headers.Add("Content-Length", getContent.Length.ToString());
                Response.Headers.Add("Content-Disposition", "attachment; filename=" + filename + ".pdf;");
                Response.Body.WriteAsync(getContent);
                Response.Body.Flush();
            }
        }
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

            var DstpSrl = Request.Cookies["DstpSrl"];
            var DstpItemsNo = Request.Cookies["DstpItemsNo"];
            var DateFrom = DateTime.Parse(Request.Cookies["DateFrom"].ToString());
            var DateTo = DateTime.Parse(Request.Cookies["DateTo"].ToString());
            var BookNo = Request.Cookies["BookNo"];
            var DstpItemBar = Request.Cookies["DstpItemBar"];




            List<ElDstpOrderDtl> querydtl = new List<ElDstpOrderDtl>();



            var queryHD = _context.ElDstpOrderHds
                .Where(h => (string.IsNullOrEmpty(DstpSrl) || h.DstpSrl == long.Parse(DstpSrl))
                    && (DateFrom == null || (h.DstpCreateDate >= DateFrom && h.DstpCreateDate <= DateTo))
                    && (string.IsNullOrEmpty(BookNo) || h.BookNo == BookNo)
                    && (string.IsNullOrEmpty(DstpItemBar) || h.DstpItemBar == DstpItemBar)
                    && (string.IsNullOrEmpty(DstpItemsNo) || h.DstpItemsNo == int.Parse(DstpItemsNo)) && (h.Status == 2 || h.Status == 3))
                .ToList();



            if (queryHD.Count > 0)
            {
                for (int i = 0; i < queryHD.Count(); i++)
                {

                    querydtl.AddRange(_context.ElDstpOrderDtls.Where(d => (d.DstpDtlSer == long.Parse(queryHD[i].DstpSrl.ToString()))).ToList());


                }
            }

            else if (queryHD.Count == 0)
            {
                querydtl = _context.ElDstpOrderDtls
                 .Where(d => (string.IsNullOrEmpty(DstpSrl) || d.DstpDtlSer == long.Parse(DstpSrl))
                     && (string.IsNullOrEmpty(DstpItemsNo) || d.Dstpitennum == DstpItemsNo))
                          .ToList();


                queryHD = _context.ElDstpOrderHds
                 .Where(h => (string.IsNullOrEmpty(DstpSrl) || h.DstpSrl == long.Parse(DstpSrl))
                     && (DateFrom == null || (h.DstpCreateDate >= DateFrom && h.DstpCreateDate <= DateTo))
                     && (string.IsNullOrEmpty(BookNo) || h.BookNo == BookNo)
                     && (string.IsNullOrEmpty(DstpItemBar) || h.DstpItemBar == DstpItemBar)
                     && (string.IsNullOrEmpty(DstpItemsNo) || h.DstpItemsNo == int.Parse(DstpItemsNo))
                     && (h.Status == 2 || h.Status == 3))
                 .ToList();
            }


            var model = new Mixed_Dstp_HD_DTL()
            {
                OrdersLookupTable = _context.OrdersLookupTables.Where(r => r.Type == 10).ToList(),
                ElD_HD_Collection = queryHD.AsEnumerable(),
                ElD_DTL_Collection = querydtl.AsEnumerable()

            };
            //var products = _context.ElDstpOrderHds.ToList();

            DataTable dtProduct = new DataTable("ProductDetails");
            dtProduct.Columns.AddRange(new DataColumn[5] { new DataColumn("DstpSrl"),
                                            new DataColumn("Market_name"),
                                            new DataColumn("BookNo"),
                                            new DataColumn("DstpItemsNo"),
                                            new DataColumn("DstpItemDesc")});
            foreach (var product in model.ElD_HD_Collection)
            {
                dtProduct.Rows.Add(product.DstpSrl, product.Market_name, product.DstpItemsNo, product.DstpItemDesc);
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
        //**************************************Export***************************************

    }
}


