using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Globalization;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize]
    public class OfferReportsController : Controller
    {
        private readonly IConfiguration _configuration;

        public OfferReportsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            var viewModel = new OfferReportViewModel
            {
                FromDate = DateTime.Now.AddDays(-30),
                ToDate = DateTime.Now,
                Year = DateTime.Now.Year
            };
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(OfferReportViewModel model)
        {
            if (ModelState.IsValid)
            {
                var offers = await GetOfferReportData(model.FromDate, model.ToDate, model.Year);
                ViewBag.Offers = offers;
                return View(model);
            }
            return View(model);
        }

        private async Task<List<OfferDetailsModel>> GetOfferReportData(DateTime fromDate, DateTime toDate, int year)
        {
            var offers = new List<OfferDetailsModel>();
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            using (var connection = new OracleConnection(connectionString))
            {
                // Format dates
                string fromDateStr = fromDate.ToString("dd/MM/yyyy 00:00:00", CultureInfo.InvariantCulture);
                string toDateStr = toDate.ToString("dd/MM/yyyy 23:59:59", CultureInfo.InvariantCulture);

                // Setup the command to call the stored procedure
                var command = new OracleCommand
                {
                    Connection = connection,
                    CommandText = "COMMDIV.GET_OFFER_REPORT_DATA",
                    CommandType = CommandType.StoredProcedure
                };

                // Add parameters
                command.Parameters.Add(new OracleParameter("p_year", OracleDbType.Int32) { Value = year });
                command.Parameters.Add(new OracleParameter("p_from_date", OracleDbType.Varchar2) { Value = fromDateStr });
                command.Parameters.Add(new OracleParameter("p_to_date", OracleDbType.Varchar2) { Value = toDateStr });

                // Add output cursor parameter
                var outCursor = new OracleParameter("p_cursor", OracleDbType.RefCursor) { Direction = ParameterDirection.Output };
                command.Parameters.Add(outCursor);

                await connection.OpenAsync();

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        offers.Add(new OfferDetailsModel
                        {
                            OfferId = Convert.ToInt32(reader["OFFRESID"]),
                            ItemNo = reader["ITEMNO"].ToString(),
                            ItemShortName = reader["ITEMSHORTNAME"].ToString(),
                            ItemCurrentPrice = Convert.ToDecimal(reader["ITEM_CURR_PRICE"]),
                            ItemOfferPrice = Convert.ToDecimal(reader["ITEM_OFFER_PRICE"]),
                            ItemMceCost = Convert.ToDecimal(reader["ITEM_MCE_COST"]),
                            ItemCompanyCost = Convert.ToDecimal(reader["ITEM_COMPANY_COST"]),
                            ItemQuantity = Convert.ToInt32(reader["ITEMQTY"]),
                            TotalCompanyCost = Convert.ToDecimal(reader["COMPANY_COST"]),
                            TotalMceCost = Convert.ToDecimal(reader["MCE_COST"])
                        });
                    }
                }
            }

            return offers;
        }

        public IActionResult ExportToExcel(DateTime fromDate, DateTime toDate, int year)
        {
            // يمكن تنفيذ تصدير البيانات إلى Excel هنا
            // سيتم إضافة هذه الوظيفة لاحقاً إذا كنت بحاجة إليها
            return RedirectToAction(nameof(Index));
        }
    }
}