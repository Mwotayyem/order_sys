using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using System.Collections.Generic;
using System;
using Oracle.ManagedDataAccess.Client;
using DocumentFormat.OpenXml.Drawing.Charts;
using DocumentFormat.OpenXml.EMMA;
using DocumentFormat.OpenXml.Office.Word;
using Microsoft.Extensions.Hosting;
using Microsoft.Owin.BuilderProperties;
using System.Data;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MCE_Electronic_Orders.Controllers
{
    public class MepsController : Controller
    {
        private readonly string _connectionString = "Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=192.168.30.15)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=mce)));Persist Security Info=True;User Id=MARKETSPOS;Password=MARKETSPOSPASS;";

        private readonly ModelContext _context;

        public MepsController(ModelContext context)
        {
            _context = context;
        }

        // GET: Meps
        public IActionResult Index()
        {
            var activeMarkets = _context.OrdersMarkets
        .Where(m => m.ActiveFlag == 1)
        .Select(m => new { m.StoreCode, m.MarketName })
        .ToList();

            // تمرير قائمة الأسواق النشطة إلى ViewBag
            ViewBag.MarketsList = new SelectList(activeMarkets, "StoreCode", "MarketName");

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
        [HttpPost]
        public JsonResult GetNationalIdByDetails(decimal rno, decimal bno, decimal posno)
        {
            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    connection.Open();

                    // تكوين الاستعلام باستخدام إشارات +
                    string query = "SELECT DISTINCT NATIONAL_ID " +
                                   "FROM marketspos.ARMYCARD_POSRECEIPT " +
                                   "WHERE CURYEAR = 2024 AND POSNO = " + posno + " " +
                                   "AND RECEIPTNO = " + rno + " " +

                                   "AND BRANCHNO = " + bno ;


                    using (var command = new OracleCommand(query, connection))
                    {
                        var nationalId = command.ExecuteScalar();

                        if (nationalId != null)
                        {
                            return new JsonResult(new { success = true, nationalId = nationalId.ToString() });
                        }
                        else
                        {
                            return new JsonResult(new { success = false, message = "لم يتم العثور على الرقم الوطني بناءً على المدخلات." });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = "حدث خطأ أثناء معالجة الطلب." });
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
