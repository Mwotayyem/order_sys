using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MCE_Electronic_Orders.Models;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using DocumentFormat.OpenXml.Office.Word;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MCE_Electronic_Orders.Auth;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "admin")]

    public class ItemPricesController : MCEController
    {
        private readonly ModelContext _context;
        private readonly IConfiguration _configuration;
        private readonly string _connectionString;
        private readonly ILogger<MarketHelper> _logger;

        public ItemPricesController(ModelContext context, IConfiguration configuration, ILogger<MarketHelper> logger)
        {
            _context = context;
            _configuration = configuration;
            _connectionString = _configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        // GET: ItemPrices
        public IActionResult Index()
        {

            var tables = new ItemPrice
            {
                Item_Price = _context.ItemPrices.ToList(),


                CommdivViews = _context.CommdivViews.ToList()

            };
            return View(tables);
        }



        // GET: ItemPrices/Details/5
        public async Task<IActionResult> Details(string id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var itemPrice = await _context.ItemPrices
            .FirstOrDefaultAsync(m => m.ItemCode == id);
        if (itemPrice == null)
        {
            return NotFound();
        }

        return View(itemPrice);
    }

    // GET: ItemPrices/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: ItemPrices/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ItemCode,ItemBarcode,ItemPriceType,ItemPurcahseTax,ItemSaleTax,ItemProfitPrcnt,ItemSalePrice,Status,MceProfitMethod,ItmImagePath")] ItemPrice itemPrice, List<IFormFile> Image)
    {
        if (ModelState.IsValid)
        {
                //foreach (var item in Image)
                //{
                //    if (item.Length > 0)
                //    {
                //        using (var stream = new MemoryStream())
                //        {
                //            await item.CopyToAsync(stream);
                //            itemPrice.ItmImageFile = stream.ToArray();
                //        }
                //    }
                //}



                _context.Add(itemPrice);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(itemPrice);
    }

    // GET: ItemPrices/Edit/5
    public async Task<IActionResult> Edit(string id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var itemPrice = await _context.ItemPrices.FindAsync(id);
        if (itemPrice == null)
        {
            return NotFound();
        }
        return View(itemPrice);
    }

    // POST: ItemPrices/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, [Bind("ItemCode,ItemBarcode,ItemPriceType,ItemPurcahseTax,ItemSaleTax,ItemProfitPrcnt,ItemSalePrice,Status,MceProfitMethod,ItmImagePath")] ItemPrice itemPrice, List<IFormFile> Image)
    {
        if (id != itemPrice.ItemCode)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(itemPrice);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ItemPriceExists(itemPrice.ItemCode))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(itemPrice);
    }

    // GET: ItemPrices/Delete/5
    public async Task<IActionResult> Delete(string id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var itemPrice = await _context.ItemPrices
            .FirstOrDefaultAsync(m => m.ItemCode == id);
        if (itemPrice == null)
        {
            return NotFound();
        }

        return View(itemPrice);
    }

    // POST: ItemPrices/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var itemPrice = await _context.ItemPrices.FindAsync(id);
        _context.ItemPrices.Remove(itemPrice);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool ItemPriceExists(string id)
    {
        return _context.ItemPrices.Any(e => e.ItemCode == id);
    }
        [HttpGet]
        public async Task<IActionResult> Performance()
        {
            await LoadMarketsAsync();
            return View();
        }


        [HttpPost]
        public IActionResult Performance([FromForm] string[] selectedMarket, [FromForm] DateTime startDate, [FromForm] DateTime endDate)
        {
            string connectionString = _configuration.GetConnectionString("DefaultConnection");
            List<SalesResult> salesResults = new List<SalesResult>();

            try
            {
                if ((endDate - startDate).TotalDays > 7)
                {
                    ViewBag.ErrorMessage = "لا يمكن اختيار فترة أكثر من 7 أيام.";
                    LoadMarketsAsync();
                    return View();
                }

                if (selectedMarket == null || selectedMarket.Length != 1)
                {
                    ViewBag.ErrorMessage = "يرجى اختيار سوق واحد فقط.";
                    LoadMarketsAsync();
                    return View();
                }

                using (var connection = new OracleConnection(connectionString))
                {
                    connection.Open();
                    using (var command = connection.CreateCommand())
                    {
                        command.CommandText = @"
                    SELECT 
                        BRANCHNO,
                        TRUNC(CURDATETIME) AS RECEIPT_DATE,
                        SUM(TOTAL) AS TOTAL_PER_DAY
                    FROM 
                        ALL_MCE.TBL_IN_POSRECEIPT@warehouse
                    WHERE 
                        TRUNC(CURDATETIME) BETWEEN TO_DATE(:startDate, 'DD/MM/RRRR')
                        AND TO_DATE(:endDate, 'DD/MM/RRRR')
                        AND BRANCHNO = :branchno
                    GROUP BY 
                        TRUNC(CURDATETIME), BRANCHNO
                    ORDER BY 
                        TRUNC(CURDATETIME)
                ";

                        command.Parameters.Add(":startDate", OracleDbType.Varchar2).Value = startDate.ToString("dd/MM/yyyy");
                        command.Parameters.Add(":endDate", OracleDbType.Varchar2).Value = endDate.ToString("dd/MM/yyyy");
                        command.Parameters.Add(":branchno", OracleDbType.Int32).Value = Convert.ToInt32(selectedMarket[0]);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                salesResults.Add(new SalesResult
                                {
                                    SaleDate = reader.GetDateTime(reader.GetOrdinal("RECEIPT_DATE")),
                                    TotalSales = reader.GetDecimal(reader.GetOrdinal("TOTAL_PER_DAY"))
                                });
                            }
                        }
                    }
                }

                if (!salesResults.Any())
                {
                    ViewBag.NoDataMessage = "لا توجد بيانات مبيعات للفترة المحددة.";
                }

                string storeName = _context.OrdersMarkets
                    .Where(m => m.StoreCode.ToString() == selectedMarket[0])
                    .Select(m => m.MarketName)
                    .FirstOrDefault() ?? "غير معروف";

                var viewModel = new PerformanceViewModel
                {
                    SalesResults = salesResults,
                    StartDate = startDate,
                    EndDate = endDate,
                    SelectedMarkets = selectedMarket,
                    MarketName = storeName,
                    TotalSales = salesResults.Sum(s => s.TotalSales)
                };

                LoadMarketsAsync();
                return View(viewModel);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "حدث خطأ: " + ex.Message;
                LoadMarketsAsync();
                return View();
            }
        }
        private async Task LoadMarketsAsync()
        {
            var helper = new MarketHelper(_connectionString, _logger);
            var markets = await helper.GetMarketsAsync();

            ViewBag.CompName = new MultiSelectList(markets, "Value", "Text");
        }

        //private void LoadMarkets()
        //{
        //    var markets = (from OrdersMarkets in _context.OrdersMarkets
        //                   select new SelectListItem
        //                   {
        //                       Text = OrdersMarkets.MarketName,
        //                       Value = OrdersMarkets.StoreCode.ToString()
        //                   }).ToList();

        //    markets = markets.OrderBy(v => v.Text).Distinct().ToList();
        //    ViewBag.CompName = new MultiSelectList(markets, "Value", "Text");
        //}

        public class SalesResult
        {
            public DateTime SaleDate { get; set; }
            public decimal TotalSales { get; set; }
        }

        public class PerformanceViewModel
        {
            public List<SalesResult> SalesResults { get; set; } = new List<SalesResult>();
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
            public string[] SelectedMarkets { get; set; } = Array.Empty<string>();
            public string MarketName { get; set; } = string.Empty;
            public decimal TotalSales { get; set; }
        }
    }
}
