using MCE_Electronic_Orders.Models.CharityCard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using System.IO;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using MCE_Electronic_Orders.Interfaces;
using MCE_Electronic_Orders.Repositories;

namespace MCE_Electronic_Orders.Controllers
{
    [Authorize(Roles = "charity_card_query,admin")]
    public class CharityCardQueryController : Controller
    {
        private readonly ICharityCardService _charityCardService;
        private readonly ILogger<CharityCardQueryController> _logger;

        public CharityCardQueryController(ICharityCardService charityCardService, ILogger<CharityCardQueryController> logger)
        {
            _charityCardService = charityCardService;
            _logger = logger;
        }

        /// <summary>
        /// الصفحة الرئيسية - نموذج البحث والفلاتر
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var model = new CharityCardFilterModel
            {
                FromDate = DateTime.Today.AddMonths(-1),
                ToDate = DateTime.Today
            };

            var markets = await _charityCardService.GetMarketsAsync();
            model.Markets = markets.Select(m => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = m.Id.ToString(),
                Text = m.Name
            }).ToList();

            var companies = await _charityCardService.GetCompaniesAsync();
            model.Companies = companies.Select(c => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name
            }).ToList();

            return View(model);
        }

        #region تقارير البطاقات

        /// <summary>
        /// تقرير جميع البطاقات (مدخلة وغير مدخلة) حسب الشركة
        /// BtnAllCard_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> AllCards()
        {
            try
            {
                var result = await _charityCardService.GetAllCardsReportAsync();
                return PartialView("_AllCardsReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير البطاقات حسب الدفعة
        /// BtnCardByBatch_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CardsByBatch(int? companyId, bool zeroIn = false)
        {
            try
            {
                var result = await _charityCardService.GetCardsByBatchAsync(companyId, zeroIn); 
                return PartialView("_CardsByBatchReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }



        /// <summary>
        /// تقرير البطاقات حسب الدفعة والمبلغ
        /// BtnCardByBatchAndAmnt_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CardsByBatchAndAmount(int? companyId, string batchPrefix)
        {
            try
            {
                var result = await _charityCardService.GetCardsByBatchAndAmountAsync(companyId, batchPrefix);
                return PartialView("_CardsByBatchAndAmountReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير البطاقات غير المدخلة - تفصيلي
        /// BtnNotInCardDtl_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> NotInCardDetail(int companyId, string batchNo)
        {
            try
            {
                var result = await _charityCardService.GetNotInCardDetailAsync(companyId, batchNo);
                return PartialView("_NotInCardDetailReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير البطاقات غير المدخلة - ملخص
        /// BtnNotInCardSum_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> NotInCardSummary(int companyId, string batchNo)
        {
            try
            {
                var result = await _charityCardService.GetNotInCardSummaryAsync(companyId, batchNo);
                return PartialView("_NotInCardSummaryReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير الملخص حسب رقم الدفعة
        /// SumByBatchNo_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SumByBatchNo(string batchPrefix)
        {
            try
            {
                var result = await _charityCardService.GetSumByBatchNoAsync(batchPrefix);
                ViewBag.BatchNo = "20" + batchPrefix;
                return PartialView("_SumByBatchNoReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        /// <summary>
        /// تقرير البطاقات بين تاريخين حسب الشركة أو الدفعة
        /// BetweenDate_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> BetweenDates(DateTime fromDate, DateTime toDate, int? companyId, string batchNo)
        {
            try
            {
                var result = await _charityCardService.GetBetweenDatesAsync(fromDate, toDate, companyId, batchNo);

                ViewBag.FromDate = fromDate.ToString("dd/MM/yyyy");
                ViewBag.ToDate = toDate.ToString("dd/MM/yyyy");
                return PartialView("_BetweenDatesReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير الأسواق بين تاريخين
        /// BetweenDateMarkets_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> MarketsBetweenDates(DateTime fromDate, DateTime toDate, int? marketId)
        {
            try
            {
                var result = await _charityCardService.GetMarketsBetweenDatesAsync(fromDate, toDate, marketId);

                ViewBag.FromDate = fromDate.ToString("dd/MM/yyyy");
                ViewBag.ToDate = toDate.ToString("dd/MM/yyyy");
                return PartialView("_MarketsBetweenDatesReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }




        /// <summary>
        /// تقرير البطاقات المباعة وغير المسلمة مفصل (SalesNotArrivedDetail)
        /// BtnSalesNotArrived_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SalesNotArrivedDetail(DateTime fromDate, DateTime toDate, int? marketId)
        {
            try
            {
                var result = await _charityCardService.GetSalesNotArrivedDetailAsync(fromDate, toDate, marketId);
                return PartialView("_SalesNotArrivedDetailReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير المبيعات غير الواردة - ملخص (SalesNotArrivedSummary)
        /// BtnSalesNotArrivedHdr_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SalesNotArrivedSummary(DateTime fromDate, DateTime toDate, int? marketId)
        {
            try
            {
                var result = await _charityCardService.GetSalesNotArrivedSummaryAsync(fromDate, toDate, marketId);
                return PartialView("_SalesNotArrivedSummaryReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير كتب السوق (SearchByMarket)
        /// BtnSerch_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SearchByMarket(int marketId)
        {
            try
            {
                var result = await _charityCardService.GetSearchByMarketAsync(marketId);
                return PartialView("_SearchByMarketReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        /// <summary>
        /// تقرير طباعة الدفتر (PrintBook)
        /// PrntBook_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> PrintBook(int marketId, string bookNo, string bookDate, string enterDate)
        {
            try
            {
                var bDate = DateTime.Parse(bookDate);
                var eDate = DateTime.Parse(enterDate);
                var result = await _charityCardService.GetPrintBookDataAsync(marketId, bookNo, bDate, eDate);

                // تمرير بيانات إضافية للعرض (للرأس)
                if (result.Any())
                {
                    var firstItem = result.First();
                    ViewBag.MarketName = firstItem.MarketDesc;
                    ViewBag.BookNo = firstItem.BookNo;
                    ViewBag.BookDate = firstItem.BookDate.ToString("dd/MM/yyyy");
                }

                return PartialView("_PrintBookReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// تقرير مطابقة الكوبونات حتى تاريخ معين (ByDate)
        /// BtnByDate_Click
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ByDateMatch(DateTime toDate)
        {
            try
            {
                var result = await _charityCardService.GetByDateMatchAsync(toDate);

                ViewBag.ReportDate = toDate.ToString("dd/MM/yyyy");
                return PartialView("_ByDateReport", result);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion

        #region التصدير

        /// <summary>
        /// تصدير التقرير إلى Excel (.xlsx)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ExportToExcel(string reportType, string parameters)
        {
            try
            {
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("التقرير");
                    var paramsDict = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, string>>(parameters);
                    int row = 2;

                    switch (reportType)
                    {
                        case "AllCards":
                            var allCardsData = await _charityCardService.GetAllCardsReportAsync();
                            worksheet.Cell(1, 1).Value = "رقم الشركة";
                            worksheet.Cell(1, 2).Value = "اسم الشركة";
                            worksheet.Cell(1, 3).Value = "العدد الصادر";
                            worksheet.Cell(1, 4).Value = "القيمة الصادرة";
                            worksheet.Cell(1, 5).Value = "العدد الوارد";
                            worksheet.Cell(1, 6).Value = "القيمة الواردة";
                            worksheet.Cell(1, 7).Value = "الفرق";
                            foreach (var item in allCardsData)
                            {
                                worksheet.Cell(row, 1).Value = item.CompanyId;
                                worksheet.Cell(row, 2).Value = item.CompanyName;
                                worksheet.Cell(row, 3).Value = item.CountOut;
                                worksheet.Cell(row, 4).Value = item.SumOut;
                                worksheet.Cell(row, 5).Value = item.CountIn;
                                worksheet.Cell(row, 6).Value = item.SumIn;
                                worksheet.Cell(row, 7).Value = item.SumOut - item.SumIn;
                                row++;
                            }
                            break;

                        case "CardsByBatch":
                            int? compIdBatch = !string.IsNullOrEmpty(paramsDict["companyId"]) ? int.Parse(paramsDict["companyId"]) : (int?)null;
                            bool zeroIn = paramsDict.ContainsKey("zeroIn") && bool.Parse(paramsDict["zeroIn"]);
                            var batchData = await _charityCardService.GetCardsByBatchAsync(compIdBatch, zeroIn);
                            worksheet.Cell(1, 1).Value = "رقم الشركة";
                            worksheet.Cell(1, 2).Value = "اسم الشركة";
                            worksheet.Cell(1, 3).Value = "رقم الدفعة";
                            worksheet.Cell(1, 4).Value = "العدد الصادر";
                            worksheet.Cell(1, 5).Value = "القيمة الصادرة";
                            worksheet.Cell(1, 6).Value = "العدد الوارد";
                            worksheet.Cell(1, 7).Value = "القيمة الواردة";
                            foreach (var item in batchData)
                            {
                                worksheet.Cell(row, 1).Value = item.CompanyId;
                                worksheet.Cell(row, 2).Value = item.CompanyName;
                                worksheet.Cell(row, 3).Value = item.BatchNo;
                                worksheet.Cell(row, 4).Value = item.CountOut;
                                worksheet.Cell(row, 5).Value = item.SumOut;
                                worksheet.Cell(row, 6).Value = item.CountIn;
                                worksheet.Cell(row, 7).Value = item.SumIn;
                                row++;
                            }
                            break;

                        case "CardsByBatchAndAmount":
                            int? compIdBatchAmt = !string.IsNullOrEmpty(paramsDict["companyId"]) ? int.Parse(paramsDict["companyId"]) : (int?)null;
                            string batchNoAmt = paramsDict.ContainsKey("batchNo") ? paramsDict["batchNo"] : "";
                            var batchAmtData = await _charityCardService.GetCardsByBatchAndAmountAsync(compIdBatchAmt, batchNoAmt);
                            worksheet.Cell(1, 1).Value = "رقم الشركة";
                            worksheet.Cell(1, 2).Value = "اسم الشركة";
                            worksheet.Cell(1, 3).Value = "رقم الدفعة";
                            worksheet.Cell(1, 4).Value = "العدد الصادر";
                            worksheet.Cell(1, 5).Value = "القيمة الصادرة";
                            worksheet.Cell(1, 6).Value = "العدد الوارد";
                            worksheet.Cell(1, 7).Value = "القيمة الواردة";
                            foreach (var item in batchAmtData)
                            {
                                worksheet.Cell(row, 1).Value = item.CompanyId;
                                worksheet.Cell(row, 2).Value = item.CompanyName;
                                worksheet.Cell(row, 3).Value = item.BatchNo;
                                worksheet.Cell(row, 4).Value = item.CountOut;
                                worksheet.Cell(row, 5).Value = item.SumOut;
                                worksheet.Cell(row, 6).Value = item.CountIn;
                                worksheet.Cell(row, 7).Value = item.SumIn;
                                row++;
                            }
                            break;

                        case "NotInCardDetail":
                            int compIdDtl = int.Parse(paramsDict["companyId"]);
                            string batchNoDtl = paramsDict.ContainsKey("batchNo") ? paramsDict["batchNo"] : "";
                            var notInDtlData = await _charityCardService.GetNotInCardDetailAsync(compIdDtl, batchNoDtl);
                            worksheet.Cell(1, 1).Value = "اسم الشركة";
                            worksheet.Cell(1, 2).Value = "رقم الدفعة";
                            worksheet.Cell(1, 3).Value = "السيريال";
                            worksheet.Cell(1, 4).Value = "القيمة";
                            worksheet.Cell(1, 5).Value = "المبلغ المتبقي";
                            foreach (var item in notInDtlData)
                            {
                                worksheet.Cell(row, 1).Value = item.CompanyName;
                                worksheet.Cell(row, 2).Value = item.BatchNo;
                                worksheet.Cell(row, 3).Value = item.Serial;
                                worksheet.Cell(row, 4).Value = item.Amount;
                                worksheet.Cell(row, 5).Value = item.RemainingAmount;
                                row++;
                            }
                            break;

                        case "NotInCardSummary":
                            int compIdSum = int.Parse(paramsDict["companyId"]);
                            string batchNoSum = paramsDict.ContainsKey("batchNo") ? paramsDict["batchNo"] : "";
                            var notInSumData = await _charityCardService.GetNotInCardSummaryAsync(compIdSum, batchNoSum);
                            worksheet.Cell(1, 1).Value = "اسم الشركة";
                            worksheet.Cell(1, 2).Value = "رقم الدفعة";
                            worksheet.Cell(1, 3).Value = "العدد";
                            worksheet.Cell(1, 4).Value = "القيمة";
                            worksheet.Cell(1, 5).Value = "إجمالي القيمة";
                            worksheet.Cell(1, 6).Value = "نوع الكوبون";
                            foreach (var item in notInSumData)
                            {
                                worksheet.Cell(row, 1).Value = item.CompanyName;
                                worksheet.Cell(row, 2).Value = item.BatchNo;
                                worksheet.Cell(row, 3).Value = item.Count;
                                worksheet.Cell(row, 4).Value = item.Amount;
                                worksheet.Cell(row, 5).Value = item.SumAmount;
                                worksheet.Cell(row, 6).Value = item.CouponType == 1 ? "كوبونات غير مسلمة" : "فروقات";
                                row++;
                            }
                            break;

                        case "SumByBatchNo":
                            string batchNoSum2 = paramsDict["batchNo"];
                            var sumBatchData = await _charityCardService.GetSumByBatchNoAsync(batchNoSum2);
                            worksheet.Cell(1, 1).Value = "رقم الشركة";
                            worksheet.Cell(1, 2).Value = "اسم الشركة";
                            worksheet.Cell(1, 3).Value = "عدد الصادر";
                            worksheet.Cell(1, 4).Value = "قيمة الصادر";
                            worksheet.Cell(1, 5).Value = "عدد الوارد";
                            worksheet.Cell(1, 6).Value = "قيمة الوارد";
                            foreach (var item in sumBatchData)
                            {
                                worksheet.Cell(row, 1).Value = item.CompanyId;
                                worksheet.Cell(row, 2).Value = item.CompanyName;
                                worksheet.Cell(row, 3).Value = item.CountOut;
                                worksheet.Cell(row, 4).Value = item.SumOut;
                                worksheet.Cell(row, 5).Value = item.CountIn;
                                worksheet.Cell(row, 6).Value = item.SumIn;
                                row++;
                            }
                            break;

                        case "BetweenDates":
                            DateTime fromDate = DateTime.Parse(paramsDict["fromDate"]);
                            DateTime toDate2 = DateTime.Parse(paramsDict["toDate"]);
                            int? compIdBet = !string.IsNullOrEmpty(paramsDict["companyId"]) ? int.Parse(paramsDict["companyId"]) : (int?)null;
                            string batchNoBet = paramsDict.ContainsKey("batchNo") ? paramsDict["batchNo"] : "";
                            var betData = await _charityCardService.GetBetweenDatesAsync(fromDate, toDate2, compIdBet, batchNoBet);

                            worksheet.Cell(1, 1).Value = "الشركة";
                            worksheet.Cell(1, 2).Value = "رقم الدفعة";
                            worksheet.Cell(1, 3).Value = "الباركود";
                            worksheet.Cell(1, 4).Value = "الإجمالي";
                            worksheet.Cell(1, 5).Value = "السوق";
                            worksheet.Cell(1, 6).Value = "رقم الدفتر";
                            worksheet.Cell(1, 7).Value = "تاريخ الدفتر";
                            worksheet.Cell(1, 8).Value = "تاريخ الادخال";
                            worksheet.Cell(1, 9).Value = "قيمة الكوبون";

                            row = 2;
                            foreach (var item in betData)
                            {
                                worksheet.Cell(row, 1).Value = item.CompanyName;
                                worksheet.Cell(row, 2).Value = item.BatchNo;
                                worksheet.Cell(row, 3).Value = "'" + item.BarcodeSubstring;
                                worksheet.Cell(row, 4).Value = item.TotalAmount;
                                worksheet.Cell(row, 5).Value = item.MarketName;
                                worksheet.Cell(row, 6).Value = item.BookNo;
                                worksheet.Cell(row, 7).Value = "'" + item.BookDate.ToString("dd/MM/yyyy");
                                worksheet.Cell(row, 8).Value = "'" + item.EnterDate.ToString("dd/MM/yyyy");
                                worksheet.Cell(row, 9).Value = item.CouponAmount;
                                row++;
                            }
                            break;

                        case "MarketsBetweenDates":
                            DateTime fromDateM = DateTime.Parse(paramsDict["fromDate"]);
                            DateTime toDateM = DateTime.Parse(paramsDict["toDate"]);
                            int? marketIdM = !string.IsNullOrEmpty(paramsDict["marketId"]) ? int.Parse(paramsDict["marketId"]) : (int?)null;
                            var mBetData = await _charityCardService.GetMarketsBetweenDatesAsync(fromDateM, toDateM, marketIdM);
                            worksheet.Cell(1, 1).Value = "رقم السوق";
                            worksheet.Cell(1, 2).Value = "رقم الحساب";
                            worksheet.Cell(1, 3).Value = "اسم السوق";
                            worksheet.Cell(1, 4).Value = "الإجمالي";
                            foreach (var item in mBetData)
                            {
                                worksheet.Cell(row, 1).Value = item.MarketId;
                                worksheet.Cell(row, 2).Value = item.AccountNo;
                                worksheet.Cell(row, 3).Value = item.MarketName;
                                worksheet.Cell(row, 4).Value = item.Total;
                                row++;
                            }
                            break;

                        case "SalesNotArrivedDetail":
                            DateTime fromDateS = DateTime.Parse(paramsDict["fromDate"]);
                            DateTime toDateS = DateTime.Parse(paramsDict["toDate"]);
                            int? marketIdS = !string.IsNullOrEmpty(paramsDict["marketId"]) ? int.Parse(paramsDict["marketId"]) : (int?)null;
                            var salesData = await _charityCardService.GetSalesNotArrivedDetailAsync(fromDateS, toDateS, marketIdS);
                            worksheet.Cell(1, 1).Value = "السوق";
                            worksheet.Cell(1, 2).Value = "الكاشير";
                            worksheet.Cell(1, 3).Value = "رقم الصندوق";
                            worksheet.Cell(1, 4).Value = "رقم الفاتورة";
                            worksheet.Cell(1, 5).Value = "التاريخ";
                            worksheet.Cell(1, 6).Value = "اسم الشركة";
                            worksheet.Cell(1, 7).Value = "الباركود";
                            worksheet.Cell(1, 8).Value = "المبلغ";
                            foreach (var item in salesData)
                            {
                                worksheet.Cell(row, 1).Value = item.MarketName;
                                worksheet.Cell(row, 2).Value = item.CashierName;
                                worksheet.Cell(row, 3).Value = item.PosNo;
                                worksheet.Cell(row, 4).Value = item.ReceiptNo;
                                worksheet.Cell(row, 5).Value = "'" + string.Format("{0:dd/MM/yyyy}", item.SlipDate);
                                worksheet.Cell(row, 6).Value = item.CompanyName;
                                worksheet.Cell(row, 7).Value = "'" + item.Barcode;
                                worksheet.Cell(row, 8).Value = item.Amount;
                                row++;
                            }
                            break;

                        case "SalesNotArrivedSummary":
                            DateTime fromDateSS = DateTime.Parse(paramsDict["fromDate"]);
                            DateTime toDateSS = DateTime.Parse(paramsDict["toDate"]);
                            int? marketIdSS = !string.IsNullOrEmpty(paramsDict["marketId"]) ? int.Parse(paramsDict["marketId"]) : (int?)null;
                            var salesSumData = await _charityCardService.GetSalesNotArrivedSummaryAsync(fromDateSS, toDateSS, marketIdSS);
                            worksheet.Cell(1, 1).Value = "رقم الفرع";
                            worksheet.Cell(1, 2).Value = "اسم السوق";
                            worksheet.Cell(1, 3).Value = "العدد";
                            worksheet.Cell(1, 4).Value = "الإجمالي";
                            foreach (var item in salesSumData)
                            {
                                worksheet.Cell(row, 1).Value = item.BranchNo;
                                worksheet.Cell(row, 2).Value = item.MarketName;
                                worksheet.Cell(row, 3).Value = item.Count;
                                worksheet.Cell(row, 4).Value = item.Total;
                                row++;
                            }
                            break;

                        case "SearchByMarket":
                            int marketIdSch = int.Parse(paramsDict["marketId"]);
                            var searchData = await _charityCardService.GetSearchByMarketAsync(marketIdSch);
                            worksheet.Cell(1, 1).Value = "رقم السوق";
                            worksheet.Cell(1, 2).Value = "اسم السوق";
                            worksheet.Cell(1, 3).Value = "رقم الدفتر";
                            worksheet.Cell(1, 4).Value = "تاريخ الدفتر";
                            worksheet.Cell(1, 5).Value = "تاريخ الإدخال";
                            worksheet.Cell(1, 6).Value = "العدد";
                            worksheet.Cell(1, 7).Value = "القيمة";
                            foreach (var item in searchData)
                            {
                                worksheet.Cell(row, 1).Value = item.MarketId;
                                worksheet.Cell(row, 2).Value = item.MarketName;
                                worksheet.Cell(row, 3).Value = item.BookNo;
                                worksheet.Cell(row, 4).Value = "'" + item.BookDate.ToString("dd/MM/yyyy");
                                worksheet.Cell(row, 5).Value = "'" + item.EnterDate.ToString("dd/MM/yyyy");
                                worksheet.Cell(row, 6).Value = item.Count;
                                worksheet.Cell(row, 7).Value = item.Amount;
                                row++;
                            }
                            break;

                        case "PrintBook":
                            int marketIdPb = int.Parse(paramsDict["marketId"]);
                            string bookNoPb = paramsDict["bookNo"];
                            DateTime bookDatePb = DateTime.Parse(paramsDict["bookDate"]);
                            DateTime enterDatePb = DateTime.Parse(paramsDict["enterDate"]);
                            var bookData = await _charityCardService.GetPrintBookDataAsync(marketIdPb, bookNoPb, bookDatePb, enterDatePb);
                            worksheet.Cell(1, 1).Value = "اسم السوق";
                            worksheet.Cell(1, 2).Value = "رقم الدفتر";
                            worksheet.Cell(1, 3).Value = "تاريخ الكتاب";
                            worksheet.Cell(1, 4).Value = "اسم الشركة";
                            worksheet.Cell(1, 5).Value = "رقم الكتاب";
                            worksheet.Cell(1, 6).Value = "قيمة الفئة";
                            worksheet.Cell(1, 7).Value = "العدد";
                            worksheet.Cell(1, 8).Value = "الإجمالي";
                            foreach (var item in bookData)
                            {
                                worksheet.Cell(row, 1).Value = item.MarketDesc;
                                worksheet.Cell(row, 2).Value = item.BookNo;
                                worksheet.Cell(row, 3).Value = "'" + item.BookDate.ToString("dd/MM/yyyy");
                                worksheet.Cell(row, 4).Value = item.CompanyName;
                                worksheet.Cell(row, 5).Value = item.BatchNo;
                                worksheet.Cell(row, 6).Value = item.Amount;
                                worksheet.Cell(row, 7).Value = item.AmountCount;
                                worksheet.Cell(row, 8).Value = item.Total;
                                row++;
                            }
                            break;

                        case "ByDate":
                            DateTime toDateBd = DateTime.Parse(paramsDict["toDate"]);
                            var byDateData = await _charityCardService.GetByDateMatchAsync(toDateBd);
                            worksheet.Cell(1, 1).Value = "رقم الشركة";
                            worksheet.Cell(1, 2).Value = "اسم الشركة";
                            worksheet.Cell(1, 3).Value = "رقم الدفعة";
                            worksheet.Cell(1, 4).Value = "العدد الصادر";
                            worksheet.Cell(1, 5).Value = "القيمة الصادرة";
                            worksheet.Cell(1, 6).Value = "العدد الوارد";
                            worksheet.Cell(1, 7).Value = "القيمة الواردة";
                            foreach (var item in byDateData)
                            {
                                worksheet.Cell(row, 1).Value = item.CompanyId;
                                worksheet.Cell(row, 2).Value = item.CompanyName;
                                worksheet.Cell(row, 3).Value = item.BatchNo;
                                worksheet.Cell(row, 4).Value = item.CountOut;
                                worksheet.Cell(row, 5).Value = item.SumOut;
                                worksheet.Cell(row, 6).Value = item.CountIn;
                                worksheet.Cell(row, 7).Value = item.SumIn;
                                row++;
                            }
                            break;

                    }

                    // تنسيق الجدول
                    // worksheet.Columns().AdjustToContents(); // Removed to avoid System.Drawing.Common error

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var content = stream.ToArray();
                        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                            $"CharityCardReport_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        #endregion


        #region Auto Inject Feature (InputCardAuto)

        /// <summary>
        /// صفحة الإدخال الآلي للبطاقات
        /// </summary>
        public IActionResult AutoInject()
        {
            return View(new CharityCardInjectModel());
        }

        /// <summary>
        /// صفحة الإدخال اليدوي للبطاقات
        /// </summary>
        public async Task<IActionResult> ManualInput()
        {
            var markets = await _charityCardService.GetMarketsAsync();
            ViewBag.Markets = markets;
            return View(new CharityCardInjectModel());
        }
        // coupons misery
        [HttpPost]
        public async Task<IActionResult> AutoInjectProcess(CharityCardInjectModel model)
        {
            try
            {
                var rowCount = await _charityCardService.ExecuteAutoInjectAsync(
                    model.EnterDate, model.BookNo, model.BookDate, model.SearchFromDate, model.SearchToDate);

                model.Message = $"تمت العملية بنجاح. عدد الكوبونات المدخلة: {rowCount}";

                model.IsSuccess = true;
            }
            catch (Exception ex)
            {
                model.Message = $"حدث خطأ: {ex.Message}";
                model.IsSuccess = false;
                _logger.LogError(ex, "AutoInjectProcess Error");
            }

            return View("AutoInject", model);
        }

        public async Task<IActionResult> AutoInjectReports(string bookNo, DateTime bookDate)
        {
            string monthYear = bookDate.ToString("MM/yyyy");
            var marketReport = await _charityCardService.GetAutoInjectMarketReportAsync(monthYear, bookNo);
            var companyReport = await _charityCardService.GetAutoInjectCompanyReportAsync(monthYear, bookNo);

            ViewBag.BookNo = bookNo;
            ViewBag.BookDate = bookDate;
            ViewBag.CompanyReport = companyReport;

            return View(marketReport);
        }
        [HttpPost]
        public async Task<IActionResult> ProcessBarcode(string barcode, int marketId, DateTime enterDate, string bookNo, DateTime bookDate)
        {
            try
            {
                var result = await _charityCardService.ProcessManualInputCardAsync(barcode, marketId, enterDate, bookNo, bookDate);

                // If successful (status 0), return success + parsed data for the UI grid
                if (result.status == 0)
                {
                    // Parsing is done in SP, but we return a success signal
                    return Json(new { success = true, message = result.message });
                }
                else
                {
                    return Json(new { success = false, message = result.message });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "خطأ في الاتصال: " + ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetMarketDescription(int marketId)
        {
            try
            {
                var markets = await _charityCardService.GetMarketsAsync();
                var market = markets.FirstOrDefault(m => m.Id == marketId);
                return Json(new { success = market != null, description = market?.Name ?? "السوق غير موجود" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        /// <summary>
        /// صفحة استلام الكوبونات بعدة طرق
        /// </summary>
        public async Task<IActionResult> MultiWaysReceipt()
        {
            var companies = await _charityCardService.GetCompaniesAsync();
            ViewBag.Companies = companies.Select(c => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name
            }).ToList();

            return View(new CharityCardInjectModel());
        }

        [HttpPost]
        public async Task<IActionResult> ProcessMultiWaysReceipt(int companyId, int marketId, DateTime enterDate, string bookNo, DateTime bookDate, int methodType, long? batchNo, long? minSerial, long? maxSerial)
        {
            try
            {
                var result = await _charityCardService.ProcessMultiWaysCardsAsync(companyId, marketId, enterDate, bookNo, bookDate, methodType, batchNo, minSerial, maxSerial);

                if (result.status == 0)
                {
                    return Json(new { success = true, insertedCount = result.insertedCount, message = $"تم إدخال ({result.insertedCount}) كوبون بنجاح." });
                }
                else
                {
                    return Json(new { success = false, message = result.message });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "خطأ في الاتصال: " + ex.Message });
            }
        }
        #endregion
    }
}
