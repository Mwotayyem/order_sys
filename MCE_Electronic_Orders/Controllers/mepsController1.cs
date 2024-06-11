using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using System.Collections.Generic;
using System;

namespace MCE_Electronic_Orders.Controllers
{
    public class MepsController : Controller
    {
        private readonly ModelContext _context;

        public MepsController(ModelContext context)
        {
            _context = context;
        }

        // GET: Meps
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Index(decimal natNo)
        {
            if (natNo.ToString().Length == 10)
            {
                var results = await (from master in _context.MepsMasters
                                     join detail in _context.MepsDetails
                                     on master.NatNo equals detail.NatNo
                                     where master.NatNo == natNo
                                     select new meps_mixs
                                     {
                                         NatNo = master.NatNo,
                                         FullName = master.FullName,
                                         Phone = detail.Phone,
                                         NewMarket2 = detail.NewMarket2,
                                         FullPerso = detail.FullPerso,
                                         Flag = detail.Flag
                                     }).ToListAsync();

                if (results.Any())
                {
                    return View(results);
                }
                else
                {
                    ViewBag.Message = "No records found";
                    return View(new List<meps_mixs>());
                }
            }
            else
            {
                ViewBag.Message = "NatNo must be 10 digits";
                return View(new List<meps_mixs>());
            }
        }

        public JsonResult GetData(string Barcode)
        {
            try
            {
                // التحقق من صحة البيانات المدخلة
                if (!string.IsNullOrEmpty(Barcode) && Barcode.Length >= 10)
                {
                    // العملية الـ join بين جدولي MepsMaster و MepsDetail عندما يكون NatNo متساوي في الجدولين
                    var itemsData = (from master in _context.MepsMasters
                                     join detail in _context.MepsDetails on master.NatNo equals detail.NatNo
                                     where master.NatNo.ToString() == Barcode
                                     select new
                                     {
                                         master.NatNo,
                                         master.FullName,
                                         detail.Phone,
                                         detail.NewMarket2,
                                         detail.Flag,
                                         detail.FullPerso,
                                         detail.PatchDate,
                                         detail.NewSerial
                                     }).Distinct().ToList(); // استرجاع السجلات المتميزة

                    if (itemsData.Any())
                    {
                        return new JsonResult(new { success = true, data = itemsData });
                    }
                    else
                    {
                        return new JsonResult(new { success = false, message = "يرجى التحقق من الرقم الوطني." });
                    }
                }
                else
                {
                    return new JsonResult(new { success = false, message = "رقم وطني غير صالح." });
                }
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = "حدث خطأ أثناء معالجة الطلب." });
            }
        }
    }
}
