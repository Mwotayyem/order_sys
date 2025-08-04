using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using MCE_Electronic_Orders.Models;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Types;
using System.Text;
using System.Threading;

namespace MCE_Electronic_Orders.Controllers
{
    public class OfferRepoController : Controller
    {
        private readonly string _connectionString;
        private readonly ILogger<OfferRepoController> _logger;
        private const int MAX_CONCURRENT_BRANCHES = 3; // تقليل العدد لتجنب حمولة الخادم
        private const int TIMEOUT_SECONDS = 600; // 10 دقائق timeout
        private const int MAX_BRANCHES_PER_BATCH = 10; // معالجة الفروع على دفعات
        public OfferRepoController(IConfiguration configuration, ILogger<OfferRepoController> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }
        public class DetailedErrorInfo
        {
            public int RowNumber { get; set; }
            public string ColumnName { get; set; }
            public object RawValue { get; set; }
            public string RawValueType { get; set; }
            public string ErrorMessage { get; set; }
            public string ExpectedType { get; set; }
        }
        public async Task<IActionResult> Index(int? offer = null, int v_year = 0, List<int> branchNos = null,
              string from_date = null, string to_date = null)
        {
            _logger.LogInformation($"Index method called with parameters: offer={offer}, v_year={v_year}, branchNos={string.Join(",", branchNos ?? new List<int>())}, from_date={from_date}, to_date={to_date}");

            // Set default values if not provided
            if (v_year == 0)
            {
                v_year = DateTime.Now.Year;
            }

            if (string.IsNullOrEmpty(from_date) || string.IsNullOrEmpty(to_date))
            {
                // Default to last 30 days
                from_date = DateTime.Now.AddDays(-30).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                to_date = DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            }

            var markets = await GetMarkets();
            var model = new OfferRepoViewModel
            {
                Offer = offer,
                V_Year = v_year,
                BranchNos = branchNos ?? new List<int>(),
                FromDate = from_date,
                ToDate = to_date,
                Markets = markets,
                Data = new List<OfferRepoData>()
            };

            // Add query dates to ViewBag for display
            ViewBag.QueryFromDate = from_date;
            ViewBag.QueryToDate = to_date;
            ViewBag.TodayDate = DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

            if (branchNos != null && branchNos.Any()) // Execute query only when at least one market is selected
            {
                try
                {
                    var allData = new List<OfferRepoData>();
                    foreach (var branch in branchNos)
                    {
                        var branchData = await GetOfferRepoData(offer, v_year, branch, from_date, to_date);
                        allData.AddRange(branchData);
                    }

                    // Parse query dates
                    var queryFromDate = DateTime.ParseExact(from_date, "dd/MM/yyyy", CultureInfo.InvariantCulture);
                    var queryToDate = DateTime.ParseExact(to_date, "dd/MM/yyyy", CultureInfo.InvariantCulture);

                    foreach (var item in allData)
                    {
                        if (item.OFFER_START_DATE.HasValue && item.OFFER_END_DATE.HasValue)
                        {
                            // Set query-based status
                            if (queryToDate < item.OFFER_START_DATE.Value)
                            {
                                item.OfferStatus = OfferStatus.NotStarted;
                            }
                            else if (queryFromDate > item.OFFER_END_DATE.Value)
                            {
                                item.OfferStatus = OfferStatus.Ended;
                            }
                            else if (queryFromDate <= item.OFFER_END_DATE.Value && queryToDate >= item.OFFER_START_DATE.Value)
                            {
                                item.OfferStatus = OfferStatus.Active;
                            }
                        }
                    }

                    model.Data = allData;
                    ViewBag.Year = v_year; // Add year for display in partial view
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error retrieving offer data");
                    TempData["ErrorMessage"] = $"حدث خطأ أثناء استرجاع البيانات: {ex.Message}";
                }
            }

            return View(model);
        }

        private async Task<List<OfferRepoData>> GetOfferRepoData(int? offer, int v_year, int branch_no, string from_date, string to_date)
        {
            var data = new List<OfferRepoData>();

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    // التحقق من آخر تاريخ إيصال
                    var lastReceiptDate = await GetLastReceiptDate(branch_no);

                    if (lastReceiptDate.HasValue && DateTime.TryParseExact(to_date, "dd/MM/yyyy", null, DateTimeStyles.None, out DateTime toDateParsed))
                    {
                        if (toDateParsed.Date > lastReceiptDate.Value.Date)
                        {
                            var msg = $"⚠️ التاريخ المحدد ({to_date}) أكبر من آخر تاريخ محدث للبيانات في السوق {branch_no} ({lastReceiptDate.Value:dd/MM/yyyy})";
                            _logger.LogWarning(msg);
                            return data; // إرجاع قائمة فارغة
                        }
                    }

                    using (var command = new OracleCommand("COMMDIV.GET_OFFER_REPORT_DATA", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.CommandTimeout = 300; // 5 دقائق

                        // إضافة المعاملات
                        command.Parameters.Add(new OracleParameter("p_offer", OracleDbType.Int32)
                        {
                            Value = offer.HasValue ? (object)offer.Value : DBNull.Value
                        });
                        command.Parameters.Add(new OracleParameter("p_v_year", OracleDbType.Int32) { Value = v_year });
                        command.Parameters.Add(new OracleParameter("p_branch_no", OracleDbType.Int32) { Value = branch_no });
                        command.Parameters.Add(new OracleParameter("p_from_date", OracleDbType.Varchar2) { Value = from_date });
                        command.Parameters.Add(new OracleParameter("p_to_date", OracleDbType.Varchar2) { Value = to_date });

                        var cursorParam = new OracleParameter("p_cursor", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        };
                        command.Parameters.Add(cursorParam);

                        await command.ExecuteNonQueryAsync();

                        using (var reader = ((OracleRefCursor)cursorParam.Value).GetDataReader())
                        {
                            while (await reader.ReadAsync())
                            {
                                try
                                {
                                    var item = new OfferRepoData
                                    {
                                        BRANCHNO = reader.GetInt32("BRANCHNO"),
                                        MARKET_NAME = !reader.IsDBNull("MARKET_NAME") ? reader.GetString("MARKET_NAME") : null,
                                        OFFER_NO = reader.GetInt32("OFFER_NO"),
                                        OFFER_DESC = !reader.IsDBNull("OFFER_DESC") ? reader.GetString("OFFER_DESC") : null,
                                        NetQty = reader.GetDecimal("NetQty"),
                                        Total = reader.GetDecimal("Total"),
                                        ReturnQty = reader.GetDecimal("ReturnQty"),
                                        ReturnAmount = reader.GetDecimal("ReturnAmount"),
                                        OFFER_START_DATE = !reader.IsDBNull("OFFER_START_DATE") ? reader.GetDateTime("OFFER_START_DATE") : null,
                                        OFFER_END_DATE = !reader.IsDBNull("OFFER_END_DATE") ? reader.GetDateTime("OFFER_END_DATE") : null,
                                        FIRST_SALE_DATE = !reader.IsDBNull("FIRST_SALE_DATE") ? reader.GetDateTime("FIRST_SALE_DATE") : null,
                                        LAST_SALE_DATE = !reader.IsDBNull("LAST_SALE_DATE") ? reader.GetDateTime("LAST_SALE_DATE") : null
                                    };

                                    data.Add(item);
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogError(ex, $"Error processing row for branch {branch_no}");
                                    continue;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting offer data for branch {branch_no}: {ex.Message}");
            }

            return data;
        }
        private void ProcessOfferStatus(List<OfferRepoData> allData, string from_date, string to_date)
        {
            try
            {
                // تحويل تواريخ البحث إلى DateTime
                var queryFromDate = DateTime.ParseExact(from_date, "dd/MM/yyyy", CultureInfo.InvariantCulture);
                var queryToDate = DateTime.ParseExact(to_date, "dd/MM/yyyy", CultureInfo.InvariantCulture);

                foreach (var item in allData)
                {
                    if (item.OFFER_START_DATE.HasValue && item.OFFER_END_DATE.HasValue)
                    {
                        // تحديد حالة العرض بناءً على تواريخ البحث
                        if (queryToDate < item.OFFER_START_DATE.Value)
                        {
                            item.OfferStatus = OfferStatus.NotStarted;
                        }
                        else if (queryFromDate > item.OFFER_END_DATE.Value)
                        {
                            item.OfferStatus = OfferStatus.Ended;
                        }
                        else if (queryFromDate <= item.OFFER_END_DATE.Value && queryToDate >= item.OFFER_START_DATE.Value)
                        {
                            item.OfferStatus = OfferStatus.Active;
                        }
                    }
                    else
                    {
                        // إذا لم تكن التواريخ متوفرة، اجعل الحالة غير معروفة
                        item.OfferStatus = OfferStatus.Active; // أو يمكن إضافة حالة Unknown
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing offer status for date range {FromDate} to {ToDate}", from_date, to_date);

                // في حالة حدوث خطأ في تحويل التواريخ، قم بتعيين حالة افتراضية لجميع العروض
                foreach (var item in allData)
                {
                    if (item.OfferStatus == default(OfferStatus))
                    {
                        // تعيين حالة افتراضية بناءً على التاريخ الحالي إذا كانت تواريخ العرض متوفرة
                        if (item.OFFER_START_DATE.HasValue && item.OFFER_END_DATE.HasValue)
                        {
                            var today = DateTime.Today;
                            if (today < item.OFFER_START_DATE.Value.Date)
                            {
                                item.OfferStatus = OfferStatus.NotStarted;
                            }
                            else if (today > item.OFFER_END_DATE.Value.Date)
                            {
                                item.OfferStatus = OfferStatus.Ended;
                            }
                            else
                            {
                                item.OfferStatus = OfferStatus.Active;
                            }
                        }
                        else
                        {
                            // إذا لم تكن تواريخ العرض متوفرة، اجعل الحالة نشطة افتراضياً
                            item.OfferStatus = OfferStatus.Active;
                        }
                    }
                }

                // تسجيل عدد العناصر التي تم معالجتها
                _logger.LogInformation("Applied fallback offer status processing for {ItemCount} items", allData.Count);
            }
        }

        [HttpPost]
        public async Task<IActionResult> GetOfferData([FromBody] OfferSearchModel searchModel)
        {
            _logger.LogInformation($"GetOfferData method called with {searchModel?.branch_nos?.Count ?? 0} branches");

            if (searchModel == null)
            {
                return BadRequest("بيانات البحث غير صالحة");
            }

            if (searchModel.branch_nos == null || !searchModel.branch_nos.Any())
            {
                return BadRequest("يجب تحديد سوق واحد على الأقل للبحث");
            }

            try
            {
                var allData = new List<OfferRepoData>();
                var totalBranches = searchModel.branch_nos.Count;

                _logger.LogInformation($"Processing {totalBranches} branches in batches of {MAX_BRANCHES_PER_BATCH}");

                // معالجة الفروع على دفعات لتجنب استنزاف الموارد
                for (int i = 0; i < totalBranches; i += MAX_BRANCHES_PER_BATCH)
                {
                    var batchBranches = searchModel.branch_nos.Skip(i).Take(MAX_BRANCHES_PER_BATCH).ToList();
                    _logger.LogInformation($"Processing batch {(i / MAX_BRANCHES_PER_BATCH) + 1}, branches: {string.Join(",", batchBranches)}");

                    var semaphore = new SemaphoreSlim(MAX_CONCURRENT_BRANCHES, MAX_CONCURRENT_BRANCHES);
                    var batchTasks = batchBranches.Select(async branch =>
                    {
                        await semaphore.WaitAsync();
                        try
                        {
                            return await GetOfferRepoDataAsync(
                                searchModel.offer,
                                searchModel.v_year,
                                branch,
                                searchModel.from_date,
                                searchModel.to_date
                            );
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"Error processing branch {branch}");
                            return new List<OfferRepoData>();
                        }
                        finally
                        {
                            semaphore.Release();
                        }
                    }).ToArray();

                    // انتظار الدفعة الحالية
                    using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(TIMEOUT_SECONDS)))
                    {
                        try
                        {
                            var batchResults = await Task.WhenAll(batchTasks);

                            foreach (var branchData in batchResults)
                            {
                                if (branchData != null && branchData.Any())
                                {
                                    allData.AddRange(branchData);
                                }
                            }

                            _logger.LogInformation($"Completed batch {(i / MAX_BRANCHES_PER_BATCH) + 1}, total records so far: {allData.Count}");

                            // إضافة تأخير قصير بين الدفعات لتخفيف الحمولة على قاعدة البيانات
                            if (i + MAX_BRANCHES_PER_BATCH < totalBranches)
                            {
                                await Task.Delay(1000); // ثانية واحدة
                            }
                        }
                        catch (OperationCanceledException)
                        {
                            _logger.LogWarning("Batch operation timed out after {TimeoutSeconds} seconds", TIMEOUT_SECONDS);
                            return StatusCode(408, $"انتهت مهلة الانتظار. تم معالجة {allData.Count} سجل من {i + batchBranches.Count} فرع. يرجى تقليل عدد الأسواق أو الفترة الزمنية");
                        }
                    }
                }

                // معالجة حالة العروض
                ProcessOfferStatus(allData, searchModel.from_date, searchModel.to_date);

                // إضافة معلومات للعرض
                ViewBag.Year = searchModel.v_year;
                ViewBag.QueryFromDate = searchModel.from_date;
                ViewBag.QueryToDate = searchModel.to_date;
                ViewBag.TodayDate = DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                ViewBag.ProcessedBranches = totalBranches;
                ViewBag.TotalRecords = allData.Count;

                _logger.LogInformation($"Successfully processed all {totalBranches} branches, total records: {allData.Count}");

                return PartialView("_OfferDataPartial", allData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving offer data via AJAX");
                return StatusCode(500, $"خطأ في استرجاع البيانات: {ex.Message}");
            }
        }


        private async Task<List<Markets>> GetMarkets()
        {
            var markets = new List<Markets>();

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    using (var command = new OracleCommand("GET_ALL_MARKETS", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        // إعداد الباراميتر الخارج (REF CURSOR)
                        command.Parameters.Add("p_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                markets.Add(new Markets
                                {
                                    STORE_CODE = reader.GetInt32(0),
                                    MARKET_NAME = reader.GetString(1)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving markets from stored procedure");
            }

            return markets;
        }

        // إضافة دالة جديدة لجلب آخر تاريخ إيصال
        private async Task<DateTime?> GetLastReceiptDate(int branchNo)
        {
            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    using (var cmd = new OracleCommand("COMMDIV.GET_LAST_DATA_UPDATE", connection))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("p_market_id", OracleDbType.Int32).Value = branchNo;
                        cmd.Parameters.Add("p_date", OracleDbType.Date).Direction = ParameterDirection.Output;

                        await cmd.ExecuteNonQueryAsync();

                        var result = cmd.Parameters["p_date"].Value;

                        if (result != DBNull.Value)
                        {
                            var oracleDate = (Oracle.ManagedDataAccess.Types.OracleDate)result;
                            if (!oracleDate.IsNull)
                            {
                                return oracleDate.Value;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving last receipt date via procedure for branch {branchNo}");
            }

            return null;
        }


        private async Task<List<OfferRepoData>> GetOfferRepoDataAsync(int? offer, int v_year, int branch_no, string from_date, string to_date)
        {
            var data = new List<OfferRepoData>();

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    // تحسين إعدادات الاتصال
                    await connection.OpenAsync();

                    var lastReceiptDate = await GetLastReceiptDate(branch_no);

                    if (lastReceiptDate.HasValue && DateTime.TryParseExact(to_date, "dd/MM/yyyy", null, DateTimeStyles.None, out DateTime toDateParsed))
                    {
                        if (toDateParsed.Date > lastReceiptDate.Value.Date)
                        {
                            var msg = $"⚠️ التاريخ المحدد ({to_date}) أكبر من آخر تاريخ محدث للبيانات في السوق {branch_no} ({lastReceiptDate.Value:dd/MM/yyyy})";
                            _logger.LogWarning(msg);
                            return data; // إرجاع قائمة فارغة بدلاً من رمي استثناء
                        }
                    }

                    using (var command = new OracleCommand("COMMDIV.GET_OFFER_REPORT_DATA", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.CommandTimeout = 300; // 5 دقائق timeout للكوماند المفرد

                        // إضافة المعاملات
                        command.Parameters.Add(new OracleParameter("p_offer", OracleDbType.Int32)
                        {
                            Value = offer.HasValue ? (object)offer.Value : DBNull.Value
                        });
                        command.Parameters.Add(new OracleParameter("p_v_year", OracleDbType.Int32) { Value = v_year });
                        command.Parameters.Add(new OracleParameter("p_branch_no", OracleDbType.Int32) { Value = branch_no });
                        command.Parameters.Add(new OracleParameter("p_from_date", OracleDbType.Varchar2) { Value = from_date });
                        command.Parameters.Add(new OracleParameter("p_to_date", OracleDbType.Varchar2) { Value = to_date });

                        var cursorParam = new OracleParameter("p_cursor", OracleDbType.RefCursor)
                        {
                            Direction = ParameterDirection.Output
                        };
                        command.Parameters.Add(cursorParam);

                        await command.ExecuteNonQueryAsync();

                        using (var reader = ((OracleRefCursor)cursorParam.Value).GetDataReader())
                        {
                            int recordCount = 0;
                            while (await reader.ReadAsync())
                            {
                                try
                                {
                                    var item = new OfferRepoData
                                    {
                                        BRANCHNO = reader.GetInt32("BRANCHNO"),
                                        MARKET_NAME = !reader.IsDBNull("MARKET_NAME") ? reader.GetString("MARKET_NAME") : null,
                                        OFFER_NO = reader.GetInt32("OFFER_NO"),
                                        OFFER_DESC = !reader.IsDBNull("OFFER_DESC") ? reader.GetString("OFFER_DESC") : null,
                                        NetQty = reader.GetDecimal("NetQty"),
                                        Total = reader.GetDecimal("Total"),
                                        ReturnQty = reader.GetDecimal("ReturnQty"),
                                        ReturnAmount = reader.GetDecimal("ReturnAmount"),
                                        OFFER_START_DATE = !reader.IsDBNull("OFFER_START_DATE") ? reader.GetDateTime("OFFER_START_DATE") : null,
                                        OFFER_END_DATE = !reader.IsDBNull("OFFER_END_DATE") ? reader.GetDateTime("OFFER_END_DATE") : null,
                                        FIRST_SALE_DATE = !reader.IsDBNull("FIRST_SALE_DATE") ? reader.GetDateTime("FIRST_SALE_DATE") : null,
                                        LAST_SALE_DATE = !reader.IsDBNull("LAST_SALE_DATE") ? reader.GetDateTime("LAST_SALE_DATE") : null
                                    };

                                    data.Add(item);
                                    recordCount++;
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogError(ex, $"Error processing row {recordCount + 1} for branch {branch_no}");
                                    continue;
                                }
                            }

                            _logger.LogDebug($"Branch {branch_no}: Retrieved {recordCount} records");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting offer data for branch {branch_no}: {ex.Message}");
                // إرجاع قائمة فارغة بدلاً من رمي استثناء
            }

            return data;
        }

        [HttpPost]
        public async Task<IActionResult> GetCompanyData([FromBody] OfferSearchModel searchModel)
        {
            _logger.LogInformation($"GetCompanyData method called with {searchModel?.branch_nos?.Count ?? 0} branches");

            if (searchModel == null)
            {
                return BadRequest("بيانات البحث غير صالحة");
            }

            if (searchModel.branch_nos == null || !searchModel.branch_nos.Any())
            {
                return BadRequest("يجب تحديد سوق واحد على الأقل للبحث");
            }

            try
            {
                var companyDict = new Dictionary<int, CompanyViewModel>();
                var totalBranches = searchModel.branch_nos.Count;

                _logger.LogInformation($"Processing {totalBranches} branches for company data in batches");

                // معالجة الفروع على دفعات
                for (int i = 0; i < totalBranches; i += MAX_BRANCHES_PER_BATCH)
                {
                    var batchBranches = searchModel.branch_nos.Skip(i).Take(MAX_BRANCHES_PER_BATCH).ToList();
                    _logger.LogInformation($"Processing company data batch {(i / MAX_BRANCHES_PER_BATCH) + 1}");

                    var semaphore = new SemaphoreSlim(MAX_CONCURRENT_BRANCHES, MAX_CONCURRENT_BRANCHES);
                    var batchTasks = batchBranches.Select(async branch =>
                    {
                        await semaphore.WaitAsync();
                        try
                        {
                            return await GetCompanyReportData(
                                searchModel.v_year,
                                branch,
                                searchModel.from_date,
                                searchModel.to_date,
                                searchModel.offer
                            );
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"Error processing company data for branch {branch}");
                            return new List<CompanyViewModel>();
                        }
                        finally
                        {
                            semaphore.Release();
                        }
                    }).ToArray();

                    using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(TIMEOUT_SECONDS)))
                    {
                        try
                        {
                            var batchResults = await Task.WhenAll(batchTasks);

                            // دمج نتائج الدفعة الحالية
                            foreach (var branchCompanies in batchResults)
                            {
                                foreach (var company in branchCompanies)
                                {
                                    if (!companyDict.ContainsKey(company.CompanyCode))
                                    {
                                        companyDict[company.CompanyCode] = new CompanyViewModel
                                        {
                                            CompanyCode = company.CompanyCode,
                                            CompanyName = company.CompanyName,
                                            OfferData = new List<CompanyOfferData>()
                                        };
                                    }

                                    var existingCompany = companyDict[company.CompanyCode];
                                    existingCompany.TotalDifference += company.TotalDifference;
                                    existingCompany.TotalCompanyShare += company.TotalCompanyShare;
                                    existingCompany.TotalMCEShare += company.TotalMCEShare;
                                    existingCompany.TotalReturnedItems += company.TotalReturnedItems;
                                    existingCompany.OffersCount += company.OffersCount;

                                    // دمج بيانات العروض
                                    foreach (var offerData in company.OfferData)
                                    {
                                        var existingOffer = existingCompany.OfferData.FirstOrDefault(o => o.OfferNo == offerData.OfferNo);
                                        if (existingOffer == null)
                                        {
                                            existingCompany.OfferData.Add(offerData);
                                        }
                                        else
                                        {
                                            existingOffer.Difference += offerData.Difference;
                                            existingOffer.CompanyShare += offerData.CompanyShare;
                                            existingOffer.MCEShare += offerData.MCEShare;
                                            existingOffer.SoldItems += offerData.SoldItems;
                                            existingOffer.ReturnedItems += offerData.ReturnedItems;
                                        }
                                    }
                                }
                            }

                            _logger.LogInformation($"Completed company data batch {(i / MAX_BRANCHES_PER_BATCH) + 1}, total companies so far: {companyDict.Count}");

                            // تأخير قصير بين الدفعات
                            if (i + MAX_BRANCHES_PER_BATCH < totalBranches)
                            {
                                await Task.Delay(1000);
                            }
                        }
                        catch (OperationCanceledException)
                        {
                            _logger.LogWarning("Company data batch operation timed out");
                            return StatusCode(408, $"انتهت مهلة الانتظار. تم معالجة {companyDict.Count} شركة من {i + batchBranches.Count} فرع");
                        }
                    }
                }

                var companies = companyDict.Values.OrderByDescending(c => c.TotalDifference).ToList();

                ViewBag.Year = searchModel.v_year;
                ViewBag.QueryFromDate = searchModel.from_date;
                ViewBag.QueryToDate = searchModel.to_date;
                ViewBag.TodayDate = DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                ViewBag.ProcessedBranches = totalBranches;
                ViewBag.TotalCompanies = companies.Count;

                _logger.LogInformation($"Successfully processed all {totalBranches} branches, total companies: {companies.Count}");

                return PartialView("_CompanyDataPartial", companies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving company data via AJAX");
                return StatusCode(500, $"خطأ في استرجاع بيانات الشركات: {ex.Message}");
            }
        }


        private async Task<List<CompanyViewModel>> GetCompanyReportData(int v_year, int branch_no, string from_date, string to_date, int? offer = null)
        {
            var companies = new List<CompanyViewModel>();
            var companyDict = new Dictionary<int, CompanyViewModel>();

            _logger.LogInformation($"Executing company report stored procedure with: Year: {v_year}, Branch: {branch_no}, From: {from_date}, To: {to_date}, Offer: {offer}");
            // التحقق من أن التاريخ لا يتجاوز آخر تحديث فعلي
            var lastReceiptDate = await GetLastReceiptDate(branch_no);

            if (lastReceiptDate.HasValue &&
                DateTime.TryParseExact(to_date, "dd/MM/yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime toDateParsed))
            {
                if (toDateParsed.Date > lastReceiptDate.Value.Date)
                {
                    var warningMessage = $"⚠️ التاريخ المحدد ({to_date}) أكبر من آخر تاريخ محدث للبيانات ({lastReceiptDate.Value:dd/MM/yyyy}) للفرع رقم {branch_no}. يرجى اختيار تاريخ صحيح.";
                    _logger.LogWarning(warningMessage);
                    throw new Exception(warningMessage);
                }
            }

            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = new OracleCommand("COMMDIV.GET_COMPANY_REPORT_DATA", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;

                    // إضافة المعاملات
                    command.Parameters.Add(new OracleParameter("P_V_YEAR", OracleDbType.Int32)
                    {
                        Value = v_year,
                        Direction = ParameterDirection.Input
                    });

                    command.Parameters.Add(new OracleParameter("P_BRANCH_NO", OracleDbType.Int32)
                    {
                        Value = branch_no,
                        Direction = ParameterDirection.Input
                    });

                    command.Parameters.Add(new OracleParameter("P_FROM_DATE", OracleDbType.Varchar2)
                    {
                        Value = from_date,
                        Direction = ParameterDirection.Input
                    });

                    command.Parameters.Add(new OracleParameter("P_TO_DATE", OracleDbType.Varchar2)
                    {
                        Value = to_date,
                        Direction = ParameterDirection.Input
                    });

                    if (offer.HasValue)
                    {
                        command.Parameters.Add(new OracleParameter("P_OFFER", OracleDbType.Int32)
                        {
                            Value = offer.Value,
                            Direction = ParameterDirection.Input
                        });
                    }
                    else
                    {
                        command.Parameters.Add(new OracleParameter("P_OFFER", OracleDbType.Int32)
                        {
                            Value = DBNull.Value,
                            Direction = ParameterDirection.Input
                        });
                    }

                    var cursorParameter = new OracleParameter("P_CURSOR", OracleDbType.RefCursor)
                    {
                        Direction = ParameterDirection.Output
                    };
                    command.Parameters.Add(cursorParameter);

                    try
                    {
                        await command.ExecuteNonQueryAsync();

                        using (var reader = ((OracleRefCursor)cursorParameter.Value).GetDataReader())
                        {
                            _logger.LogInformation($"Result set has {reader.FieldCount} columns:");
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                _logger.LogInformation($"Column {i}: Name='{reader.GetName(i)}', Type='{reader.GetFieldType(i).Name}'");
                            }

                            int rowNumber = 0;
                            var errorDetails = new List<DetailedErrorInfo>();

                            while (await reader.ReadAsync())
                            {
                                rowNumber++;

                                try
                                {
                                    if (reader.IsDBNull(0))
                                    {
                                        _logger.LogWarning($"Row {rowNumber}: Company code is null, skipping row");
                                        continue;
                                    }

                                    // متغيرات لحفظ البيانات
                                    int companyCode = 0;
                                    string companyName = "شركة غير معروفة";
                                    int offerNo = 0;
                                    string offerDesc = null;
                                    decimal netQty = 0;
                                    decimal totalDifference = 0;
                                    decimal returnQty = 0;
                                    decimal companyShare = 0;
                                    decimal mceShare = 0;
                                    DateTime? offerStartDate = null;
                                    DateTime? offerEndDate = null;

                                    // معالجة محسنة لكل عمود مع تفاصيل الأخطاء
                                    try
                                    {
                                        companyCode = SafeConvertToInt32(reader, 0, "COMPANY_CODE", rowNumber, errorDetails);
                                    }
                                    catch (Exception ex)
                                    {
                                        LogDetailedError(reader, 0, "COMPANY_CODE", rowNumber, "Int32", ex.Message, errorDetails);
                                        throw new InvalidCastException($"خطأ في تحويل رمز الشركة في الصف {rowNumber}. القيمة: '{reader.GetValue(0)}', النوع: '{reader.GetValue(0)?.GetType().Name}', الخطأ: {ex.Message}");
                                    }

                                    try
                                    {
                                        companyName = SafeConvertToString(reader, 1, "COMPANY_NAME", rowNumber, errorDetails) ?? "شركة غير معروفة";
                                    }
                                    catch (Exception ex)
                                    {
                                        LogDetailedError(reader, 1, "COMPANY_NAME", rowNumber, "String", ex.Message, errorDetails);
                                        throw new InvalidCastException($"خطأ في تحويل اسم الشركة في الصف {rowNumber}. القيمة: '{reader.GetValue(1)}', النوع: '{reader.GetValue(1)?.GetType().Name}', الخطأ: {ex.Message}");
                                    }

                                    try
                                    {
                                        offerNo = SafeConvertToInt32(reader, 2, "OFFER_NO", rowNumber, errorDetails);
                                    }
                                    catch (Exception ex)
                                    {
                                        LogDetailedError(reader, 2, "OFFER_NO", rowNumber, "Int32", ex.Message, errorDetails);
                                        throw new InvalidCastException($"خطأ في تحويل رقم العرض في الصف {rowNumber}. القيمة: '{reader.GetValue(2)}', النوع: '{reader.GetValue(2)?.GetType().Name}', الخطأ: {ex.Message}");
                                    }

                                    try
                                    {
                                        offerDesc = SafeConvertToString(reader, 3, "OFFER_DESC", rowNumber, errorDetails);
                                    }
                                    catch (Exception ex)
                                    {
                                        LogDetailedError(reader, 3, "OFFER_DESC", rowNumber, "String", ex.Message, errorDetails);
                                        throw new InvalidCastException($"خطأ في تحويل وصف العرض في الصف {rowNumber}. القيمة: '{reader.GetValue(3)}', النوع: '{reader.GetValue(3)?.GetType().Name}', الخطأ: {ex.Message}");
                                    }

                                    try
                                    {
                                        netQty = SafeConvertToDecimal(reader, 4, "NET_QTY", rowNumber, errorDetails);
                                    }
                                    catch (Exception ex)
                                    {
                                        LogDetailedError(reader, 4, "NET_QTY", rowNumber, "Decimal", ex.Message, errorDetails);
                                        throw new InvalidCastException($"خطأ في تحويل صافي الكمية في الصف {rowNumber}. القيمة: '{reader.GetValue(4)}', النوع: '{reader.GetValue(4)?.GetType().Name}', الخطأ: {ex.Message}");
                                    }

                                    try
                                    {
                                        totalDifference = SafeConvertToDecimal(reader, 5, "TOTAL_DIFFERENCE", rowNumber, errorDetails);
                                    }
                                    catch (Exception ex)
                                    {
                                        LogDetailedError(reader, 5, "TOTAL_DIFFERENCE", rowNumber, "Decimal", ex.Message, errorDetails);
                                        throw new InvalidCastException($"خطأ في تحويل إجمالي الفرق في الصف {rowNumber}. القيمة: '{reader.GetValue(5)}', النوع: '{reader.GetValue(5)?.GetType().Name}', الخطأ: {ex.Message}");
                                    }

                                    try
                                    {
                                        returnQty = SafeConvertToDecimal(reader, 6, "RETURN_QTY", rowNumber, errorDetails);
                                    }
                                    catch (Exception ex)
                                    {
                                        LogDetailedError(reader, 6, "RETURN_QTY", rowNumber, "Decimal", ex.Message, errorDetails);
                                        throw new InvalidCastException($"خطأ في تحويل كمية الإرجاع في الصف {rowNumber}. القيمة: '{reader.GetValue(6)}', النوع: '{reader.GetValue(6)?.GetType().Name}', الخطأ: {ex.Message}");
                                    }

                                    try
                                    {
                                        companyShare = SafeConvertToDecimal(reader, 7, "COMPANY_SHARE", rowNumber, errorDetails);
                                    }
                                    catch (Exception ex)
                                    {
                                        LogDetailedError(reader, 7, "COMPANY_SHARE", rowNumber, "Decimal", ex.Message, errorDetails);
                                        throw new InvalidCastException($"خطأ في تحويل حصة الشركة في الصف {rowNumber}. القيمة: '{reader.GetValue(7)}', النوع: '{reader.GetValue(7)?.GetType().Name}', الخطأ: {ex.Message}");
                                    }

                                    try
                                    {
                                        mceShare = SafeConvertToDecimal(reader, 8, "MCE_SHARE", rowNumber, errorDetails);
                                    }
                                    catch (Exception ex)
                                    {
                                        LogDetailedError(reader, 8, "MCE_SHARE", rowNumber, "Decimal", ex.Message, errorDetails);
                                        throw new InvalidCastException($"خطأ في تحويل حصة MCE في الصف {rowNumber}. القيمة: '{reader.GetValue(8)}', النوع: '{reader.GetValue(8)?.GetType().Name}', الخطأ: {ex.Message}");
                                    }

                                    try
                                    {
                                        offerStartDate = SafeConvertToDateTime(reader, 9, "OFFER_START_DATE", rowNumber, errorDetails);
                                    }
                                    catch (Exception ex)
                                    {
                                        LogDetailedError(reader, 9, "OFFER_START_DATE", rowNumber, "DateTime", ex.Message, errorDetails);
                                        throw new InvalidCastException($"خطأ في تحويل تاريخ بداية العرض في الصف {rowNumber}. القيمة: '{reader.GetValue(9)}', النوع: '{reader.GetValue(9)?.GetType().Name}', الخطأ: {ex.Message}");
                                    }

                                    try
                                    {
                                        offerEndDate = SafeConvertToDateTime(reader, 10, "OFFER_END_DATE", rowNumber, errorDetails);
                                    }
                                    catch (Exception ex)
                                    {
                                        LogDetailedError(reader, 10, "OFFER_END_DATE", rowNumber, "DateTime", ex.Message, errorDetails);
                                        throw new InvalidCastException($"خطأ في تحويل تاريخ نهاية العرض في الصف {rowNumber}. القيمة: '{reader.GetValue(10)}', النوع: '{reader.GetValue(10)?.GetType().Name}', الخطأ: {ex.Message}");
                                    }

                                    // بقية منطق المعالجة...
                                    OfferStatus offerStatus = OfferStatus.Active;
                                    if (offerStartDate.HasValue && offerEndDate.HasValue)
                                    {
                                        var today = DateTime.Today;
                                        if (today < offerStartDate.Value)
                                            offerStatus = OfferStatus.NotStarted;
                                        else if (today > offerEndDate.Value)
                                            offerStatus = OfferStatus.Ended;
                                    }

                                    if (!companyDict.ContainsKey(companyCode))
                                    {
                                        companyDict[companyCode] = new CompanyViewModel
                                        {
                                            CompanyCode = companyCode,
                                            CompanyName = companyName,
                                            TotalDifference = 0,
                                            TotalCompanyShare = 0,
                                            TotalMCEShare = 0,
                                            TotalReturnedItems = 0,
                                            OffersCount = 0
                                        };
                                    }

                                    companyDict[companyCode].OfferData.Add(new CompanyOfferData
                                    {
                                        OfferNo = offerNo,
                                        OfferDesc = offerDesc,
                                        Difference = totalDifference,
                                        CompanyShare = companyShare,
                                        MCEShare = mceShare,
                                        SoldItems = (int)netQty,
                                        ReturnedItems = (int)returnQty,
                                        OfferStartDate = offerStartDate,
                                        OfferEndDate = offerEndDate,
                                        OfferStatus = offerStatus
                                    });

                                    companyDict[companyCode].TotalDifference += totalDifference;
                                    companyDict[companyCode].TotalCompanyShare += companyShare;
                                    companyDict[companyCode].TotalMCEShare += mceShare;
                                    companyDict[companyCode].TotalReturnedItems += (int)returnQty;
                                    companyDict[companyCode].OffersCount++;

                                    _logger.LogDebug($"Successfully processed row {rowNumber} for company {companyCode} ({companyName})");
                                }
                                catch (Exception ex)
                                {
                                    // إنشاء رسالة خطأ مفصلة مع كافة المعلومات
                                    var detailedErrorMessage = CreateDetailedErrorMessage(reader, rowNumber, v_year, branch_no, from_date, to_date, offer, ex);
                                    _logger.LogError(ex, detailedErrorMessage);
                                    throw new Exception(detailedErrorMessage, ex);
                                }
                            }

                            _logger.LogInformation($"Successfully processed {rowNumber} rows from stored procedure");
                        }
                    }
                    catch (OracleException ex)
                    {
                        var detailedMessage = $"خطأ في قاعدة البيانات Oracle:\n" +
                                            $"رمز الخطأ: {ex.ErrorCode}\n" +
                                            $"الرسالة: {ex.Message}\n" +
                                            $"المعاملات المستخدمة:\n" +
                                            $"  السنة: {v_year}\n" +
                                            $"  الفرع: {branch_no}\n" +
                                            $"  من تاريخ: {from_date}\n" +
                                            $"  إلى تاريخ: {to_date}\n" +
                                            $"  العرض: {offer?.ToString() ?? "غير محدد"}";

                        _logger.LogError(ex, detailedMessage);
                        throw new Exception(detailedMessage, ex);
                    }
                }
            }

            return companyDict.Values.ToList();
        }






        // دوال مساعدة لتحويل البيانات بأمان
        private int SafeConvertToInt32(IDataReader reader, int columnIndex, string columnName, int rowNumber, List<DetailedErrorInfo> errorDetails)
        {
            if (reader.IsDBNull(columnIndex))
                return 0;

            var rawValue = reader.GetValue(columnIndex);
            _logger.LogDebug($"Row {rowNumber}, Column {columnIndex} ({columnName}): Type={rawValue.GetType().Name}, Value={rawValue}");

            try
            {
                return rawValue switch
                {
                    decimal decimalValue => Convert.ToInt32(decimalValue),
                    int intValue => intValue,
                    long longValue => Convert.ToInt32(longValue),
                    string stringValue when int.TryParse(stringValue, out int result) => result,
                    _ => Convert.ToInt32(rawValue)
                };
            }
            catch (Exception ex)
            {
                LogDetailedError(reader, columnIndex, columnName, rowNumber, "Int32", ex.Message, errorDetails);
                throw;
            }
        }

        private string SafeConvertToString(IDataReader reader, int columnIndex, string columnName, int rowNumber, List<DetailedErrorInfo> errorDetails)
        {
            if (reader.IsDBNull(columnIndex))
                return null;

            try
            {
                var rawValue = reader.GetValue(columnIndex); // نحصل على القيمة كـ object
                return Convert.ToString(rawValue); // نحولها لنص بشكل آمن
            }
            catch (Exception ex)
            {
                LogDetailedError(reader, columnIndex, columnName, rowNumber, "String", ex.Message, errorDetails);
                throw;
            }
        }

        private decimal SafeConvertToDecimal(IDataReader reader, int columnIndex, string columnName, int rowNumber, List<DetailedErrorInfo> errorDetails)
        {
            if (reader.IsDBNull(columnIndex))
                return 0;

            var rawValue = reader.GetValue(columnIndex);
            _logger.LogDebug($"Row {rowNumber}, Column {columnIndex} ({columnName}): Type={rawValue.GetType().Name}, Value={rawValue}");

            try
            {
                return rawValue switch
                {
                    decimal decimalValue => decimalValue,
                    int intValue => Convert.ToDecimal(intValue),
                    long longValue => Convert.ToDecimal(longValue),
                    double doubleValue => Convert.ToDecimal(doubleValue),
                    float floatValue => Convert.ToDecimal(floatValue),
                    string stringValue when decimal.TryParse(stringValue, out decimal result) => result,
                    _ => Convert.ToDecimal(rawValue)
                };
            }
            catch (Exception ex)
            {
                LogDetailedError(reader, columnIndex, columnName, rowNumber, "Decimal", ex.Message, errorDetails);
                throw;
            }
        }

        private DateTime? SafeConvertToDateTime(IDataReader reader, int columnIndex, string columnName, int rowNumber, List<DetailedErrorInfo> errorDetails)
        {
            if (reader.IsDBNull(columnIndex))
                return null;

            var rawValue = reader.GetValue(columnIndex);
            _logger.LogDebug($"Row {rowNumber}, Column {columnIndex} ({columnName}): Type={rawValue.GetType().Name}, Value={rawValue}");

            try
            {
                return rawValue switch
                {
                    DateTime dateValue => dateValue,
                    string stringValue when DateTime.TryParse(stringValue, out DateTime result) => result,
                    _ => Convert.ToDateTime(rawValue)
                };
            }
            catch (Exception ex)
            {
                LogDetailedError(reader, columnIndex, columnName, rowNumber, "DateTime", ex.Message, errorDetails);
                throw;
            }
        }

        private void LogDetailedError(IDataReader reader, int columnIndex, string columnName, int rowNumber, string expectedType, string errorMessage, List<DetailedErrorInfo> errorDetails)
        {
            var rawValue = reader.GetValue(columnIndex);
            var errorInfo = new DetailedErrorInfo
            {
                RowNumber = rowNumber,
                ColumnName = columnName,
                RawValue = rawValue,
                RawValueType = rawValue?.GetType().Name ?? "NULL",
                ErrorMessage = errorMessage,
                ExpectedType = expectedType
            };

            errorDetails.Add(errorInfo);

            _logger.LogError($"تفاصيل الخطأ - الصف: {rowNumber}, العمود: {columnName}, القيمة: '{rawValue}', نوع القيمة: '{errorInfo.RawValueType}', النوع المطلوب: {expectedType}, الخطأ: {errorMessage}");
        }

        private string CreateDetailedErrorForAjax(OfferSearchModel searchModel, Exception ex)
        {
            var message = new StringBuilder();
            message.AppendLine("خطأ في استرجاع بيانات الشركات:");
            message.AppendLine();
            message.AppendLine("المعاملات المرسلة:");
            message.AppendLine($"  السنة: {searchModel?.v_year}");
            message.AppendLine($"  الأسواق: {string.Join(",", searchModel?.branch_nos ?? new List<int>())}");
            message.AppendLine($"  من تاريخ: {searchModel?.from_date}");
            message.AppendLine($"  إلى تاريخ: {searchModel?.to_date}");
            message.AppendLine($"  العرض: {searchModel?.offer?.ToString() ?? "غير محدد"}");
            message.AppendLine();

            // إضافة تفاصيل الخطأ
            if (ex is InvalidCastException)
            {
                message.AppendLine("نوع الخطأ: خطأ في تحويل البيانات");
                message.AppendLine($"تفاصيل الخطأ: {ex.Message}");
            }
            else if (ex is OracleException oracleEx)
            {
                message.AppendLine("نوع الخطأ: خطأ في قاعدة البيانات Oracle");
                message.AppendLine($"رمز الخطأ: {oracleEx.ErrorCode}");
                message.AppendLine($"رسالة الخطأ: {oracleEx.Message}");
            }
            else
            {
                message.AppendLine($"نوع الخطأ: {ex.GetType().Name}");
                message.AppendLine($"رسالة الخطأ: {ex.Message}");

                if (ex.InnerException != null)
                {
                    message.AppendLine($"الخطأ الداخلي: {ex.InnerException.Message}");
                }
            }

            message.AppendLine();
            message.AppendLine("يرجى التحقق من البيانات المدخلة والمحاولة مرة أخرى، أو الاتصال بالدعم الفني مع تفاصيل الخطأ أعلاه.");

            return message.ToString();
        }

        private string CreateDetailedErrorMessage(IDataReader reader, int rowNumber, int v_year, int branch_no, string from_date, string to_date, int? offer, Exception originalException)
        {
            var message = new StringBuilder();
            message.AppendLine($"خطأ في معالجة البيانات - الصف رقم: {rowNumber}");
            message.AppendLine($"المعاملات المستخدمة:");
            message.AppendLine($"  السنة: {v_year}");
            message.AppendLine($"  الفرع: {branch_no}");
            message.AppendLine($"  من تاريخ: {from_date}");
            message.AppendLine($"  إلى تاريخ: {to_date}");
            message.AppendLine($"  العرض: {offer?.ToString() ?? "غير محدد"}");
            message.AppendLine();
            message.AppendLine("بيانات الصف الحالي:");

            try
            {
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    var columnName = reader.GetName(i);
                    var rawValue = reader.IsDBNull(i) ? "NULL" : reader.GetValue(i)?.ToString() ?? "NULL";
                    var valueType = reader.IsDBNull(i) ? "NULL" : reader.GetValue(i)?.GetType().Name ?? "NULL";
                    message.AppendLine($"  العمود {i} ({columnName}): القيمة = '{rawValue}', النوع = '{valueType}'");
                }
            }
            catch (Exception ex)
            {
                message.AppendLine($"خطأ في قراءة بيانات الصف: {ex.Message}");
            }

            message.AppendLine();
            message.AppendLine($"الخطأ الأصلي: {originalException.Message}");

            return message.ToString();
        }
    }

    public class OfferSearchModel
    {
        public int? offer { get; set; }
        public int v_year { get; set; }
        public List<int> branch_nos { get; set; }
        public string from_date { get; set; }
        public string to_date { get; set; }
    }
}