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

namespace MCE_Electronic_Orders.Controllers
{
[Authorize]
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

        [Authorize(Roles = "trade,admin")]
        public IActionResult Create(Mixed_Dstp_HD_DTL des)
        {
            return View(Get_Header_Details(des));

        }
        public Int64 ExecuteStoredProcedure(Int64 mrkno, Int64 itmno)
        {
            OracleConnection constr = new OracleConnection(_configuration.GetConnectionString("MarketsData"));
            using (constr)
            {
                OracleCommand cmd = new OracleCommand();
                constr.Open();
                cmd.Connection = constr;
                cmd.CommandText = "select GetSaleQty("+ mrkno + "," + itmno + ") from dual";
                cmd.CommandType = CommandType.Text;
                //cmd.Parameters.Add("v_Market", OracleDbType.Int64).Value = mrkno;
                //cmd.Parameters.Add("v_ItemNo", OracleDbType.NVarchar2).Value = itmno;
             var QTY =   cmd.ExecuteScalar();
                constr.Close();
                return (long)Math.Ceiling(double.Parse(QTY.ToString()));
            }
            //_context.Database.ExecuteSqlInterpolated($"EXEC GetSaleQty {mrkno}, {itmno}");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "trade,admin")]
        public async Task<IActionResult> Create(ElDstpOrderHd elDstpOrderHd, Mixed_Dstp_HD_DTL MHD)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    long _Flag;
                    long orderNo;
                    try
                    {

                        orderNo = long.Parse(_context.ElDstpOrderHds.Where(m => m.Flag == 0).Max(o => o.DstpSrl).ToString());
                        if (orderNo == 0)
                        {
                            orderNo = long.Parse(_context.ElDstpOrderHds.Max(o => o.DstpSrl + 1).ToString());

                        }
                        var cc = _context.ElDstpOrderHds.Select(o => new { o.Flag, o.DstpSrl, o.DstpMarketId }).Where(m => m.DstpMarketId == GetUserBranch() && m.DstpSrl == orderNo).SingleOrDefault();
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
                        _market1 = (from OrdersMarkets in _context.OrdersMarkets
                                    select new SelectListItem
                                    {
                                        Text = OrdersMarkets.MarketName,
                                        Value = OrdersMarkets.StoreCode.ToString()
                                    }).ToList();
                        _market1 = _market1.OrderBy(v => v.Text).Distinct().ToList();
                        string[] MarketId = Request.Form["lstMarkets"].ToString().Split(",");
                        {


                            if (int.Parse(_Flag.ToString()) == -1)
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
                                    var QTY=ExecuteStoredProcedure(long.Parse(id), ab);
                                    elDstpOrderDtl2 = new ElDstpOrderDtl
                                    {
                                        DstpDtlSer = elDstpOrderHd.DstpSrl,
                                        DstpDtlItemName = elDstpOrderHd.DstpItemDesc,
                                        DstpDtlMarketName = name.ToString(),
                                        DstpDtlMarketId = long.Parse(id.ToString()),
                                        DstpItemQty = QTY,
                                        Dstpitennum = elDstpOrderHd.DstpItemsNo,
                                        DstpSeq = int.Parse(id.ToString())

                                    //};
                                    };
                                    //_context.ElDstpOrderDtls.Attach(elDstpOrderDtl2).State= EntityState.Added;
                                    _context.ElDstpOrderDtls.Add(elDstpOrderDtl2);



                                }
                                //return View(Get_Header_Details(MHD));
                            }
                            await _context.SaveChangesAsync();

                        }
                        return View("Create",Get_Header_Details(MHD));

                    }

                    else
                    {


                        long orderNo2 = long.Parse(_context.ElDstpOrderHds.Max(o => o.DstpSrl).ToString());

                        //إضافة بيانات إلى الجدول MarketBranchDtl
                        var elDstpOrderDtl = new ElDstpOrderDtl
                        {
                            DstpDtlSer = orderNo2,
                            DstpDtlItemName = MHD.DstpDtlItemName,
                            DstpDtlMarketName = MHD.DstpDtlMarketName,
                            DstpDtlMarketId = MHD.DstpDtlMarketId,
                            DstpItemQty = MHD.DstpItemQty,
                            DstpSeq = MHD.DstpSeq


                        };

                        _context.ElDstpOrderDtls.Add(elDstpOrderDtl);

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
                return StatusCode(StatusCodes.Status500InternalServerError, ex);
            }
        }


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




        public IActionResult Edit_check_flag(Int64 cap, ElDstpOrderHd MHD, Mixed_Dstp_HD_DTL DTL)
        {

            try
            {

                //StoreCheckItemsHd edt_flag = _context.StoreCheckItemsHds.Where(f => f.Flag==0).FirstOrDefault();

                var Max1 = long.Parse(_context.ElDstpOrderHds.Where(e => e.Flag == null).Max(o => o.DstpSrl).ToString());
                ElDstpOrderHd flag_update = _context.ElDstpOrderHds.FirstOrDefault(x => x.DstpSrl == Max1 && x.Flag == null);
                var flag_update1 = _context.ElDstpOrderHds.Select(o => new { o.DstpSrl, o.Flag }).Where(m => m.DstpSrl == Max1 && m.Flag == null).SingleOrDefault();

                if (flag_update != null)
                {

                    flag_update.Flag = 1;
                    //throw new Exception("");
                }
                //edt_flag.Flag = 1;

                _context.Update(flag_update);
                _context.SaveChanges();
            }
            catch (Exception)
            {


            }
            return View("Create",Get_Header_Details(DTL));
        }

        [HttpPost]
        public JsonResult GetData(string Barcode, Int64 CompNo)

        {
            if (Barcode != null && Barcode.Length >= 13)
            {
                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo });
                var _Item = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.AgrmntCompCode }).Where(m => m.Barcode.Contains(Barcode));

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
        public async Task<IActionResult> DeleteConfirmed(decimal id)
        {
            var elDstpOrderHd = await _context.ElDstpOrderHds.FindAsync(id);
            _context.ElDstpOrderHds.Remove(elDstpOrderHd);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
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


        public void OnGet()
        {
            //var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();


            _market1 = (from OrdersMarkets in _context.OrdersMarkets
                        select new SelectListItem
                        {
                            Text = OrdersMarkets.MarketName,
                            Value = OrdersMarkets.StoreCode.ToString()
                        }).ToList();
            _market1 = _market1.OrderBy(v => v.Text).Distinct().ToList();
            ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");

        }


        //public class UserRepository
        //{

        //    private readonly DbContext _context;
        //    public UserRepository(DbContext context)
        //    {
        //        _context = context;
        //    }

      



        public Mixed_Dstp_HD_DTL Get_Header_Details(Mixed_Dstp_HD_DTL MHD)
        {
            var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).OrderBy(v => v.MarketName).Distinct();
            ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");
            List<ElDstpOrderDtl> query = (from d in _context.ElDstpOrderDtls
                                          join h in _context.ElDstpOrderHds on d.DstpDtlSer equals h.DstpSrl
                                          where h.Flag == null
                                          select d).ToList();


            var model = new Mixed_Dstp_HD_DTL()
            {
                ElD_HD_Collection = _context.ElDstpOrderHds.Where(e => e.Flag == null).ToList(),
                ElD_DTL_Collection = query.AsEnumerable(),
                Market_Collection = _context.OrdersMarkets.ToList(),

            };
            return (model);

        }



    }
}


