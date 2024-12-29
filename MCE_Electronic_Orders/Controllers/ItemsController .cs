using MCE_Electronic_Orders.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Data.Entity;
using OfficeOpenXml;
using System.IO;
using OfficeOpenXml.Style;
using System.Drawing;

[Route("Items")]
public class ItemsController : Controller
{
    private readonly string _connectionString;
    private readonly ILogger<ItemsController> _logger;
    private readonly ModelContext _context;

    public ItemsController(IConfiguration configuration, ILogger<ItemsController> logger, ModelContext context)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection");
        _logger = logger;
        _context = context;
    }

    [HttpGet("GetItemData")]
    public IActionResult GetItemData()
    {
        return View();
    }

    [HttpGet("SearchItems")]
    public async Task<IActionResult> SearchItems(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return View("GetItemData", new ItemViewModel());
        }

        try
        {
            // أولاً نتحقق إذا كان المدخل رقم اتفاقية (10 أرقام)
            if (searchTerm.Length == 10 && long.TryParse(searchTerm, out long agreementNo))
            {
                var agreementHeader = _context.CommdivViews
                    .Where(m => m.AgrmntNo == agreementNo.ToString())
                    .Select(o => new
                    {
                        AgreementNo = o.AgrmntNo,
                        CompanyCode = o.AgrmntCompCode,
                        CompanyName = o.CompName,
                        StartDate = o.AgrmntStartDate,
                        EndDate = o.AgrmntEndDate
                    })
                    .FirstOrDefault();

                if (agreementHeader != null)
                {
                    var items = _context.CommdivViews
                        .Where(i => i.AgrmntNo == agreementHeader.AgreementNo)
                        .Select(i => new AgreementItemViewModel
                        {
                            ItemCode = i.ItemCode,
                            Barcode = i.Barcode,
                            FullName = i.FullName,
                            SalesPrice = i.ItemSalesPrice ?? 0,
                            CostPrice = i.COST_PRICE ?? 0,
                            Country = i.Country,
                            VolumeUnit = i.VolumeUnit,
                            VolumeCapacity = i.VolumeCapicity,
                            BrandName = i.BrandName
                        })
                        .ToList();

                    var agreementData = new AgreementViewModel
                    {
                        AgreementNo = agreementHeader.AgreementNo,
                        CompanyCode = agreementHeader.CompanyCode,
                        CompanyName = agreementHeader.CompanyName,
                        StartDate = agreementHeader.StartDate,
                        EndDate = agreementHeader.EndDate,
                        Items = items
                    };

                    return View("AgreementDetails", agreementData);
                }
            }

            // إذا كان المدخل رقم مادة أو باركود
            var viewModel = new ItemViewModel();
            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                // البحث عن المادة
                var itemCommand = new OracleCommand("SELECT A.ITEM_CODE, SHORT_NAME, ITEM_BARCODE, ITEM_SALE_PRICE FROM ITEMS A JOIN ITEM_PRICE B ON A.ITEM_CODE = B.ITEM_CODE WHERE A.ITEM_CODE = :searchTerm or ITEM_BARCODE = :searchTerm", connection);
                itemCommand.Parameters.Add(new OracleParameter("searchTerm", searchTerm));

                using (var reader = await itemCommand.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        viewModel.ItemNo = reader["ITEM_CODE"].ToString();
                        viewModel.ItemCode = reader["ITEM_BARCODE"].ToString();
                        viewModel.ItemName = reader["SHORT_NAME"].ToString();
                        viewModel.ItemPrice = Convert.ToDecimal(reader["ITEM_SALE_PRICE"]);

                        // استرجاع بيانات العروض والاتفاقيات
                        await FetchOffersData(connection, searchTerm, viewModel);
                        await FetchAgreementsData(connection, searchTerm, viewModel);

                        return View("GetItemData", viewModel);
                    }
                }
            }

            // إذا لم يتم العثور على مادة محددة، نبحث بالاسم
            var searchResults = _context.CommdivViews
                .AsNoTracking()
                .Where(i => i.FullName.Contains(searchTerm))
                .Select(i => new AgreementItemViewModel
                {
                    ItemCode = i.ItemCode,
                    FullName = i.FullName,
                    SalesPrice = i.ItemSalesPrice ?? 0,
                    Barcode = i.Barcode,
                    CostPrice = i.COST_PRICE ?? 0,
                    Country = i.Country,
                    VolumeUnit = i.VolumeUnit,
                    VolumeCapacity = i.VolumeCapicity,
                    BrandName = i.BrandName
                })
                .Distinct()
                .Take(5000)
                .ToList();

            return View("SearchResults", searchResults);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching for items");
            return View("GetItemData", new ItemViewModel { Message = "حدث خطأ أثناء البحث" });
        }
    }

    [HttpGet("ExportToExcel")]
    public IActionResult ExportToExcel(string agreementNo)
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial; // إضافة الترخيص
        try
        {
            // جلب البيانات المرتبطة فقط برقم الاتفاقية
            var items = _context.CommdivViews
                .Where(i => i.AgrmntNo == agreementNo)
                .Select(i => new
                {
                    ItemCode = i.ItemCode,
                    Barcode = i.Barcode,
                    FullName = i.FullName,
                    SalesPrice = i.ItemSalesPrice ?? 0,
                    CostPrice = i.COST_PRICE ?? 0,
                    Country = i.Country,
                    VolumeUnit = i.VolumeUnit,
                    VolumeCapacity = i.VolumeCapicity,
                    BrandName = i.BrandName
                })
                .ToList();

            if (!items.Any())
            {
                return BadRequest("لا توجد بيانات مرتبطة برقم الاتفاقية المحدد.");
            }

            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Items");

                // إضافة أسماء الأعمدة
                worksheet.Cells["A1"].Value = "رمز المادة";
                worksheet.Cells["B1"].Value = "الباركود";
                worksheet.Cells["C1"].Value = "اسم المادة";
                worksheet.Cells["D1"].Value = "سعر البيع";
                worksheet.Cells["E1"].Value = "سعر التكلفة";
                worksheet.Cells["F1"].Value = "البلد";
                worksheet.Cells["G1"].Value = "الماركة";
                worksheet.Cells["H1"].Value = "الحجم";
                worksheet.Cells["I1"].Value = "وحدة القياس";

                // تنسيق الأعمدة
                using (var range = worksheet.Cells["A1:I1"])
                {
                    range.Style.Font.Bold = true;
                    range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(Color.LightGray);
                }

                // إضافة البيانات
                worksheet.Cells["A2"].LoadFromCollection(items, false);

                // حفظ الملف في الذاكرة
                var stream = new MemoryStream();
                package.SaveAs(stream);

                stream.Position = 0;
                var fileName = $"Items_{agreementNo}.xlsx";
                var contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

                return File(stream, contentType, fileName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting data to Excel");
            return BadRequest("حدث خطأ أثناء التصدير");
        }
    }




    private async Task FetchOffersData(OracleConnection connection, string itemCode, ItemViewModel viewModel)
    {
        try
        {
            var offerCommand = new OracleCommand(@"
            SELECT 
                a.OFFER_NO, 
                b.ITEM_BARCODE, 
                a.OFFER_START_DATE, 
                a.OFFER_END_DATE, 
                b.ITEM_CODE, 
                b.ITEM_OFFER_PRICE, 
                b.ITEM_CURR_PRICE
            FROM COMMDIV.OFFERS a 
            INNER JOIN COMMDIV.OFFER_ITEMS b 
            ON a.OFFER_NO = b.OFFER_NO 
            AND a.OFFER_YEAR = b.OFFER_YEAR  
            WHERE a.OFFER_YEAR = TO_CHAR(SYSDATE, 'YYYY')
            AND (b.ITEM_CODE = :itemCode OR b.ITEM_BARCODE = :itemCode)
            AND TO_DATE(SYSDATE, 'dd/MM/yyyy') BETWEEN TO_DATE(a.OFFER_START_DATE, 'dd/MM/yyyy') 
            AND TO_DATE(a.OFFER_END_DATE, 'dd/MM/yyyy')", connection);
            offerCommand.Parameters.Add(new OracleParameter("itemCode", itemCode));

            using (var offerReader = await offerCommand.ExecuteReaderAsync())
            {
                while (await offerReader.ReadAsync())
                {
                    viewModel.ItemOffers.Add(new ItemOffer
                    {
                        OffSerial = Convert.ToInt32(offerReader["OFFER_NO"]),
                        OffItemNo = offerReader["ITEM_CODE"].ToString(),
                        OffItemBarcode = offerReader["ITEM_BARCODE"].ToString(),
                        OffItemOldPrice = Convert.ToDecimal(offerReader["ITEM_CURR_PRICE"]),
                        OffItemNewPrice = Convert.ToDecimal(offerReader["ITEM_OFFER_PRICE"]),
                        OffStDate = Convert.ToDateTime(offerReader["OFFER_START_DATE"]),
                        OffEnDate = Convert.ToDateTime(offerReader["OFFER_END_DATE"]),
                        OffIsActive = (DateTime.Now >= Convert.ToDateTime(offerReader["OFFER_START_DATE"]) &&
                                     DateTime.Now <= Convert.ToDateTime(offerReader["OFFER_END_DATE"])) ? "فعالة" : "غير فعالة"
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching offers");
            viewModel.Message = "حدث خطأ أثناء استرجاع بيانات العروض: " + ex.Message;
        }
    }

    private async Task FetchAgreementsData(OracleConnection connection, string itemCode, ItemViewModel viewModel)
    {
        try
        {
            var agreementCommand = new OracleCommand(@"
            SELECT AGRMNT_NO, AGRMNT_COMP_CODE, AGRMNT_START_DATE, AGRMNT_END_DATE, STATUS,
                   (SELECT COMP_NAME FROM COMPANIES N WHERE N.COMP_CODE = AGRMNT_COMP_CODE) AS COMP_NAME 
            FROM COMMDIV.AGREEMENTS 
            WHERE AGRMNT_NO IN (
                SELECT MAX(AGRMNT_NO) 
                FROM AGREEMENT_ITEMS
                WHERE ITEM_CODE = :itemCode
                OR ITEM_CODE IN (SELECT ITEM_CODE FROM COMMDIV.ITEM_BARCODE Where BARCODE = :itemCode)
            ) AND STATUS = 1", connection);
            agreementCommand.Parameters.Add(new OracleParameter("itemCode", itemCode));

            using (var agreementReader = await agreementCommand.ExecuteReaderAsync())
            {
                while (await agreementReader.ReadAsync())
                {
                    viewModel.ItemAgreements.Add(new ItemAgreement
                    {
                        AggAgrmntNo = (int)Convert.ToInt64(agreementReader["AGRMNT_NO"]),
                        AggStDate = Convert.ToDateTime(agreementReader["AGRMNT_START_DATE"]),
                        AggEnDate = Convert.ToDateTime(agreementReader["AGRMNT_END_DATE"]),
                        AggStatus = Convert.ToInt32(agreementReader["STATUS"]) == 1 ? "فعالة" : "غير فعالة",
                        CompanyName = agreementReader["COMP_NAME"].ToString(),
                        AggComCode = (int)Convert.ToInt64(agreementReader["AGRMNT_COMP_CODE"])
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching agreements");
            viewModel.Message = "حدث خطأ أثناء استرجاع بيانات الاتفاقيات: " + ex.Message;
        }
    }
}