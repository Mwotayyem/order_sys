using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;
using Microsoft.AspNet.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;

namespace MCE_Electronic_Orders.Controllers
{
    public class ReportsController : Controller
    {
        private readonly ModelContext _context;
        public AppIdentityDbContext _contextUsers = new AppIdentityDbContext();
        private readonly IConfiguration _configuration;
        public ReportsController(ModelContext context, AppIdentityDbContext iden, IConfiguration configuration)
        {
            _context = context;
            _contextUsers = iden;
            _configuration = configuration;
        }
        // GET: ReportsController
        //public ActionResult Index()
        //{
        //    return View();
        //}

        // GET: ReportsController/Details/5


        public IActionResult Spend_Income_MixedStoreOrders_RPT(string no, StoresMixedViews sm)
        {
            //ViewBag.CompName = new SelectList(_market1, "StoreCode", "MarketName");

            var header = _context.OrdersStorsHds.Where(d => d.OrdersReqNo == int.Parse(no)).ToList();
            var details = _context.OrdersStoreDtls.Where(d => d.OrderDtlNo == int.Parse(no)).ToList();
            var Price = _context.CommdivViews.ToList();
            var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 1 && a.Code == details[0].DtlItemstatus).ToList();
            var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).Where(v => v.StoreCode == header[0].OrdersMarketid).Distinct().SingleOrDefault();
            details[0].DtlItItemStatus2 = itm_status[0].Descertion;
            header[0].OrderMarketName = _market1.MarketName;
            var tables = new StoresMixedViews
            {
                OrdersStorsHds = header,
                OrdersStoreDtls = details,
                OrdersMarket = _context.OrdersMarkets.ToList(),
                OrdersLookupTable = _context.OrdersLookupTables.ToList(),
                CommdivViews = Price
            };

            return View(tables);

        }

        public IActionResult Spend_Income_Orders_RPT(string no, Mixed sm)
        {
            var header = _context.MarketBranchHds.Where(d => d.OrderNo == int.Parse(no) && d.Status == 2).ToList();
            if (header.Count > 0)
            {

                var details = _context.MarketBranchDtls.Where(d => d.OrderNo == int.Parse(no)).ToList();
                var Price = _context.CommdivViews.ToList();
                var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 1 && a.Code == details[0].ItemStatus).ToList();
                var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).Where(v => v.StoreCode == header[0].BranchNo).Distinct().SingleOrDefault();
                header[0].StatusName = itm_status[0].Descertion;
                header[0].MarketName = _market1.MarketName;

                var tables = new Mixed
                {
                    MarketBranchDtls = details,

                    MarketBranchHds = header,

                    OrdersMarket = _context.OrdersMarkets.ToList(),

                    OrdersLookupTable = _context.OrdersLookupTables.ToList(),
                    CommdivViews = Price

                };


                return View(tables);
            }
            else
            {
                return View();

            }

        }
        //لا تنسى تعدل تقرير الاسواق زي ركن التزويد

        public IActionResult Spend_Income_EL_Orders_Supply_RPT(string no, string Checked_Markets)
        {
            var tables = new Mixed_Dstp_HD_DTL();
            List<ElDstpOrderDtl> details = new List<ElDstpOrderDtl>();
            var Checked_Markets_AfterSplit = Spilit_Markets(Checked_Markets);

            var header = _context.ElDstpOrderHds.Where(d => d.DstpSrl == int.Parse(no)).ToList();
            for (int i = 0; i < Checked_Markets_AfterSplit.Count; i++)
            {
                details.Add(_context.ElDstpOrderDtls.Where(d => d.DstpDtlSer == int.Parse(no) && d.Flag == 1 && d.DstpDtlMarketId == long.Parse(Checked_Markets_AfterSplit[i])).OrderBy(r => r.DstpDtlMarketId).FirstOrDefault());

            }
            if (details.Count > 0)
            {


                //var details = _context.ElDstpOrderDtls.Where(d => d.DstpDtlSer == int.Parse(no) && d.DstpDtlMarketId == GetUserBranch()).ToList();

                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.CompName }).Where(m => m.ItemCode == header[0].DstpItemsNo.ToString()).FirstOrDefault();


                var Price = _context.CommdivViews.ToList();
                var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 10 && a.Code == header[0].Status).ToList();
                var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).Where(v => v.StoreCode == details[0].DstpDtlMarketId).Distinct().SingleOrDefault();
                header[0].Status_name = itm_status[0].Descertion;

                tables = new Mixed_Dstp_HD_DTL
                {
                    ElD_HD_Collection = header,

                    ElD_DTL_Collection = details.OrderBy(f => f.DstpDtlMarketId),

                    Market_Collection = _context.OrdersMarkets.ToList(),

                    OrdersLookupTable = _context.OrdersLookupTables.ToList(),
                    CommdivViews = Price

                };

                return View(tables);
            }
            else
            {
                return Json(new { message = "يرجى ترحيل التوزيعة للاسواق المحددة اولاً" });

            }
            //return new JsonResult(new { Url = "Reports/Spend_Income_EL_Orders_Markets_RPT" },tables);


        }

        public IActionResult Spend_Income_EL_Orders_Markets_RPT(string no, Mixed sm)
        {
            var tables = new Mixed_Dstp_HD_DTL();


            var header = _context.ElDstpOrderHds.Where(d => d.DstpSrl == int.Parse(no)).ToList();
            var details = _context.ElDstpOrderDtls.Where(d => d.DstpDtlSer == int.Parse(no) && d.Flag == 1 && d.DstpDtlMarketId == GetUserBranch()).OrderBy(r => r.DstpDtlMarketId).ToList();
            if (details.Count > 0)
            {


                //var details = _context.ElDstpOrderDtls.Where(d => d.DstpDtlSer == int.Parse(no) && d.DstpDtlMarketId == GetUserBranch()).ToList();

                var _AggNo = _context.CommdivViews.Select(o => new { o.FullName, o.ItemCode, o.ItemSalesPrice, o.Barcode, o.AgrmntNo, o.CompName }).Where(m => m.ItemCode == header[0].DstpItemsNo.ToString()).FirstOrDefault();


                var Price = _context.CommdivViews.ToList();
                var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 10 && a.Code == header[0].Status).ToList();
                var _market1 = _context.OrdersMarkets.Select(o => new { o.MarketName, o.StoreCode }).Where(v => v.StoreCode == details[0].DstpDtlMarketId).Distinct().SingleOrDefault();
                header[0].Status_name = itm_status[0].Descertion;
                details[0].CompName = _AggNo.CompName;
                header[0].Market_name = _market1.MarketName;

                tables = new Mixed_Dstp_HD_DTL
                {
                    ElD_HD_Collection = header,

                    ElD_DTL_Collection = details,

                    Market_Collection = _context.OrdersMarkets.ToList(),

                    OrdersLookupTable = _context.OrdersLookupTables.ToList(),
                    CommdivViews = Price

                };

                return View(tables);
            }
            else
            {
                return Json(new { message = "يرجى ترحيل التوزيعة للاسواق المحددة اولاً" });

            }
            //return new JsonResult(new { Url = "Reports/Spend_Income_EL_Orders_Markets_RPT" },tables);



        }




        public IActionResult Spend_Income_Inv_Supply_RPT(string no, Mixed sm)
        {
            var header = _context.StoreCheckItemsHds.Where(d => d.Captureno == int.Parse(no) && d.Flag == 1).ToList();
            if (header.Count > 0)
            {
                var Received_qty = _context.StoreCheckItemsReceivedDtls.Select(r => new { r.SeqDtl, r.CaptureNo, r.ReceivedQty }).Where(d => d.CaptureNo == int.Parse(no)).Sum(c => c.ReceivedQty);

                var details = _context.StoreCheckItemsDtls.Where(d => d.Captureno == int.Parse(no)).ToList();

                details[0].Itemqty = Received_qty;



                var CommdivViews = _context.CommdivViews.ToList();
                var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 3 && a.Code == header[0].Status).ToList();
                header[0].StatusName = itm_status[0].Descertion;

                var tables = new Mixed_Check_Hd_Dtl
                {
                    DTLS_Collection = details,

                    HdR_Collection = header,


                    OrdersLookupTables = _context.OrdersLookupTables.ToList(),
                    CommdivViews = CommdivViews

                };


                return View(tables);
            }
            else
            {
                return View();

            }

        }

        public IActionResult Goods_Inspection_Form(decimal captuerNo)
        {
                //var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 3 && a.Code == header[0].Status).ToList();


            var header = _context.VStoreCheckItems.Where(d => d.CapturenoH == captuerNo).ToList();
            if (header.Count > 0)
            {

                var tables = new VStoreCheckItem
                {
                    View_Collection = header
                };
                
                return View(tables);
            }
            else
            {
                return View();

            }

        }

        public IActionResult lab_test(decimal captuerNo)
        {
            //var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 3 && a.Code == header[0].Status).ToList();


            var header = _context.VStoreCheckItems.Where(d => d.CapturenoH == captuerNo).ToList();
            if (header.Count > 0)
            {

                var tables = new VStoreCheckItem
                {
                    View_Collection = header
                };

                return View(tables);
            }
            else
            {
                return View();

            }

        }




        public IActionResult Action_Method(string no, Mixed sm)
        {
            //var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 3 && a.Code == header[0].Status).ToList();

            var header = _context.StoreCheckItemsHds.Where(d => d.Captureno == int.Parse(no) && d.Flag == 1).ToList();
            if (header.Count > 0)
            {

                var details = _context.StoreCheckItemsDtls.Where(d => d.Captureno == int.Parse(no)).ToList();
                var Price = _context.CommdivViews.ToList();
                var itm_status = _context.OrdersLookupTables.Where(a => a.Type == 11 && a.Code == int.Parse(details[0].Result)).ToList();
                var SupplySubject = _context.OrdersLookupTables.Where(a => a.Type == 14 && a.Code == int.Parse(header[0].SupplySubject)).ToList();
                header[0].StatusName = itm_status[0].Descertion;
                header[0].SupplySubject_Name = SupplySubject[0].Descertion;

                var tables = new Mixed_Check_Hd_Dtl
                {
                    DTLS_Collection = details,

                    HdR_Collection = header,


                    OrdersLookupTables = _context.OrdersLookupTables.ToList(),
                    CommdivViews = Price

                };


                return View(tables);
            }
            else
            {
                return View();

            }

        }


        public Int64 GetUserBranch()
        {
            var userid1 = User.Identity.GetUserId();
            var username = _contextUsers.Users.Select(o => new { o.Id, o.BRANCHID, o.Email }).Where(m => m.Id == userid1).SingleOrDefault();
            return (Int64.Parse(username.BRANCHID.ToString()));

        }


        public List<string> Spilit_Markets(string Markets)
        {
            List<string> Spilit_Markets = new List<string>();
            string[] SplitList = { "," };

            string[] MarketsAfterSplit = Markets.Split(SplitList, StringSplitOptions.None);
            foreach (var item in MarketsAfterSplit)
            {
                Spilit_Markets.Add(item);
            }


            return (Spilit_Markets);

        }





        [HttpPost]
        public IActionResult GetData()
        {
            var stList = _context.StoreCheckItemsHds.OrderByDescending(r => r.Captureno).ToList();


            return new JsonResult(new { data = stList });

        }

    }
}

