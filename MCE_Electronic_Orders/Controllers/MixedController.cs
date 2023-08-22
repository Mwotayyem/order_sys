using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Data;
using System.Linq;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace MCE_Electronic_Orders.Controllers
{
    public class MixedController : Controller
    {
        private readonly ModelContext _context;

        public MixedController(ModelContext context)
        {
            _context = context;
        }

        public ActionResult Index()
        {
            var tables = new Mixed
            {
                MarketBranchDtls = _context.MarketBranchDtls.ToList(),

                MarketBranchHds = _context.MarketBranchHds.ToList()
            };
            return View(tables);
        }

        public IActionResult Indexpage(int pageNumber = 1)
        {
            int rowsPerPage = 10; // عدد الصفوف في كل صفحة

            var dataForPage = _context.MarketBranchHds
                .OrderBy(x => x.OrderNo)
                .Skip((pageNumber - 1) * rowsPerPage)
                .Take(rowsPerPage)
                .ToList();

            ViewBag.totalPages=(int)Math.Ceiling((double)_context.MarketBranchHds.Count()/rowsPerPage);
            return View(dataForPage);
        }




        [HttpPost]
        public IActionResult Index(MarketBranchHd id)
        {
            MarketBranchHd u = (from c in this._context.MarketBranchHds
                                where c.OrderNo == _context.MarketBranchHds.SingleOrDefault().OrderNo
                                select c).FirstOrDefault();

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


        public IActionResult FinishOrder(decimal OrderNo)
        {
            var order = _context.MarketBranchHds.SingleOrDefault(o => o.OrderNo.Equals(OrderNo));
            if (order != null)
            {
                order.Status = 2;
                _context.SaveChanges();
                return Json(new { success = true, message = "تم إنهاء الطلب بنجاح." });
            }
            else
            {
                return Json(new { success = false, message = "لم يتم العثور على الطلب." });
            }
        }


    }


}



