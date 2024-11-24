using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System.Collections.Generic;
using System;
using MCE_Electronic_Orders.Models;
using DocumentFormat.OpenXml.InkML;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Linq;

public class StocktakingController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<StocktakingController> _logger;
    private readonly ModelContext _context;
    public StocktakingController(IConfiguration configuration, ILogger<StocktakingController> logger, ModelContext context)
    {
        _configuration = configuration;
        _logger = logger;
        _context = context;
    }

    [HttpGet]
    public IActionResult Search()
    {
        var _market1 = (from OrdersMarkets in _context.OrdersMarkets
                        select new SelectListItem
                        {
                            Text = OrdersMarkets.MarketName,
                            Value = OrdersMarkets.StoreCode.ToString()
                        }).ToList();

        if (_market1 == null || !_market1.Any())
        {
            _market1 = new List<SelectListItem>
        {
            new SelectListItem { Text = "لا توجد أسواق متاحة", Value = "" }
        };
        }

        _market1 = _market1.OrderBy(v => v.Text).Distinct().ToList();
        ViewBag.CompName = new MultiSelectList(_market1, "Value", "Text");
        return View();
    }


    [HttpPost]
    public IActionResult Search(StocktakingViewModel model, List<string> selectedMarkets)
    {
        try
        {
            // التحقق من اختيار الأسواق
            if (selectedMarkets == null || !selectedMarkets.Any())
            {
                ModelState.AddModelError("", "يرجى اختيار سوق واحد على الأقل.");
                return View(model);
            }

            // الحصول على سلسلة الاتصال بقاعدة البيانات
            string connectionString = _configuration.GetConnectionString("DefaultConnection");

            // إنشاء اتصال بقاعدة البيانات
            using (OracleConnection connection = new OracleConnection(connectionString))
            {
                connection.Open();

                // بناء الاستعلام الديناميكي لكل سوق محدد
                model.Details = new List<StocktakingViewModel.StocktakingDetailItem>();

                foreach (var marketId in selectedMarkets)
                {
                    string marketQuery = @"
        SELECT DISTINCT 
    d.*, 
    h.TRANS_NAME, 
    u.NAME AS USER_NAME
FROM portal_user.STOCKTAKING_D d
INNER JOIN (
    SELECT MARKET_ID, MAX(TRANS_ID) AS MAX_TRANS_ID
    FROM portal_user.STOCKTAKING_H
    WHERE MARKET_ID = :MARKET_ID
    GROUP BY MARKET_ID
) sub_h ON d.TRANS_ID = sub_h.MAX_TRANS_ID
INNER JOIN portal_user.STOCKTAKING_H h ON d.TRANS_ID = h.TRANS_ID
LEFT JOIN portal_user.USERS_M u ON d.USER_ID = u.ID
";

                    using (OracleCommand command = new OracleCommand(marketQuery, connection))
                    {
                        // إضافة المعامل بشكل صحيح
                        command.Parameters.Add(new OracleParameter("MARKET_ID", OracleDbType.Varchar2) { Value = marketId });

                        using (OracleDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                model.Details.Add(new StocktakingViewModel.StocktakingDetailItem
                                {
                                    LAST_TRANS_ID = reader.IsDBNull(reader.GetOrdinal("TRANS_ID"))
                                        ? (int?)null
                                        : reader.GetInt32(reader.GetOrdinal("TRANS_ID")),

                                    TRANS_DID = reader.IsDBNull(reader.GetOrdinal("TRANS_DID"))
                                        ? (int?)null
                                        : reader.GetInt32(reader.GetOrdinal("TRANS_DID")),

                                    USER_NAME = reader.IsDBNull(reader.GetOrdinal("USER_NAME"))
    ? null
    : reader.GetString(reader.GetOrdinal("USER_NAME")),

                                    ITEM_CODE = reader.IsDBNull(reader.GetOrdinal("ITEM_CODE"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("ITEM_CODE")),

                                    ITEM_BARCODE = reader.IsDBNull(reader.GetOrdinal("ITEM_BARCODE"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("ITEM_BARCODE")),

                                    ITEM_DESC = reader.IsDBNull(reader.GetOrdinal("ITEM_DESC"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("ITEM_DESC")),

                                    ITEM_PRICE = reader.IsDBNull(reader.GetOrdinal("ITEM_PRICE"))
                                        ? (decimal?)null
                                        : reader.GetDecimal(reader.GetOrdinal("ITEM_PRICE")),

                                    ITEM_QTY = reader.IsDBNull(reader.GetOrdinal("ITEM_QTY"))
                                        ? (int?)null
                                        : reader.GetInt32(reader.GetOrdinal("ITEM_QTY")),

                                    SECTION_ID = reader.IsDBNull(reader.GetOrdinal("SECTION_ID"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("SECTION_ID")),

                                    SECTION_NAME = reader.IsDBNull(reader.GetOrdinal("SECTION_NAME"))
                                        ? null
                                        : reader.GetString(reader.GetOrdinal("SECTION_NAME")),

                                    TRANS_DATE = reader.IsDBNull(reader.GetOrdinal("TRANS_DATE"))
                                        ? (DateTime?)null
                                        : reader.GetDateTime(reader.GetOrdinal("TRANS_DATE")),

                                    TS = reader.IsDBNull(reader.GetOrdinal("TS"))
                                        ? (DateTime?)null
                                        : reader.GetDateTime(reader.GetOrdinal("TS")),

                                    APP_TRANS_DID = reader.IsDBNull(reader.GetOrdinal("APP_TRANS_DID"))
                                        ? (int?)null
                                        : reader.GetInt32(reader.GetOrdinal("APP_TRANS_DID")),

                                    APP_SESSION_ID = reader.IsDBNull(reader.GetOrdinal("APP_SESSION_ID"))
                                        ? (int?)null
                                        : reader.GetInt32(reader.GetOrdinal("APP_SESSION_ID")),
                                        TRANS_NAME = reader.IsDBNull(reader.GetOrdinal("TRANS_NAME"))
    ? null
    : reader.GetString(reader.GetOrdinal("TRANS_NAME"))

                                });
                            }
                        }
                    }
                }
            }

            // تحديث القائمة المنسدلة للأسواق
            Search();
            return View(model);
        }
        catch (OracleException ex)
        {
            _logger.LogError(ex, "خطأ في استعلام قاعدة البيانات");
            ModelState.AddModelError("", "حدث خطأ أثناء استرداد البيانات: " + ex.Message);
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطأ غير متوقع");
            ModelState.AddModelError("", "حدث خطأ غير متوقع: " + ex.Message);
            return View(model);
        }
    }
}