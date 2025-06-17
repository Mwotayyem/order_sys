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

namespace MCE_Electronic_Orders.Controllers
{
    public class OfferRepoController : Controller
    {
        private readonly string _connectionString;
        private readonly ILogger<OfferRepoController> _logger;

        public OfferRepoController(IConfiguration configuration, ILogger<OfferRepoController> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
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
        [HttpPost]
        public async Task<IActionResult> GetOfferData([FromBody] OfferSearchModel searchModel)
        {
            _logger.LogInformation($"GetOfferData method called with parameters: offer={searchModel?.offer}, v_year={searchModel?.v_year}, branch_nos={string.Join(",", searchModel?.branch_nos ?? new List<int>())}, from_date={searchModel?.from_date}, to_date={searchModel?.to_date}");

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
                foreach (var branch in searchModel.branch_nos)
                {
                    var branchData = await GetOfferRepoData(
                        searchModel.offer,
                        searchModel.v_year,
                        branch,
                        searchModel.from_date,
                        searchModel.to_date
                    );
                    allData.AddRange(branchData);
                }

                // Parse query dates
                var queryFromDate = DateTime.ParseExact(searchModel.from_date, "dd/MM/yyyy", CultureInfo.InvariantCulture);
                var queryToDate = DateTime.ParseExact(searchModel.to_date, "dd/MM/yyyy", CultureInfo.InvariantCulture);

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

                // Add dates to ViewBag for display
                ViewBag.Year = searchModel.v_year;
                ViewBag.QueryFromDate = searchModel.from_date;
                ViewBag.QueryToDate = searchModel.to_date;
                ViewBag.TodayDate = DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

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
            DateTime? lastReceiptDate = null;

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    string sql = @"
                        SELECT MAX(CREATED_DATE) 
                        FROM ALL_MCE.TBL_IN_POSRECEIPTDTL@warehouse 
                        WHERE BRANCHNO = :branchNo";

                    using (var command = new OracleCommand(sql, connection))
                    {
                        command.Parameters.Add(new OracleParameter("branchNo", OracleDbType.Int32) { Value = branchNo });

                        var result = await command.ExecuteScalarAsync();
                        if (result != null && result != DBNull.Value)
                        {
                            lastReceiptDate = (DateTime)result;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving last receipt date for branch {branchNo}");
            }

            return lastReceiptDate;
        }


        private async Task<List<OfferRepoData>> GetOfferRepoData(int? offer, int v_year, int branch_no, string from_date, string to_date)
        {
            var data = new List<OfferRepoData>();

            _logger.LogInformation($"Executing offer report stored procedure with: Offer: {offer}, Year: {v_year}, Branch: {branch_no}, From: {from_date}, To: {to_date}");

            try
            {
                using (var connection = new OracleConnection(_connectionString))
                {
                    try
                    {
                        await connection.OpenAsync();
                        _logger.LogInformation("Database connection opened successfully");

                        using (var command = new OracleCommand("COMMDIV.GET_OFFER_REPORT_DATA", connection))
                        {
                            command.CommandType = CommandType.StoredProcedure;

                            // إضافة المعاملات
                            command.Parameters.Add(new OracleParameter("p_offer", OracleDbType.Int32)
                            {
                                Value = offer.HasValue ? (object)offer.Value : DBNull.Value
                            });
                            command.Parameters.Add(new OracleParameter("p_v_year", OracleDbType.Int32) { Value = v_year });
                            command.Parameters.Add(new OracleParameter("p_branch_no", OracleDbType.Int32) { Value = branch_no });
                            command.Parameters.Add(new OracleParameter("p_from_date", OracleDbType.Varchar2) { Value = from_date });
                            command.Parameters.Add(new OracleParameter("p_to_date", OracleDbType.Varchar2) { Value = to_date });

                            // إضافة معامل الخرج (Cursor)
                            var cursorParam = new OracleParameter("p_cursor", OracleDbType.RefCursor);
                            cursorParam.Direction = ParameterDirection.Output;
                            command.Parameters.Add(cursorParam);

                            // تسجيل جميع المعاملات للتشخيص
                            foreach (OracleParameter param in command.Parameters)
                            {
                                if (param.Direction != ParameterDirection.Output)
                                {
                                    _logger.LogInformation($"Parameter: {param.ParameterName} = {param.Value}");
                                }
                            }

                            try
                            {
                                await command.ExecuteNonQueryAsync();

                                // الحصول على البيانات من Cursor
                                using (var reader = ((OracleRefCursor)cursorParam.Value).GetDataReader())
                                {
                                    _logger.LogInformation("Stored procedure executed successfully, processing results");

                                    int rowCount = 0;
                                    while (await reader.ReadAsync())
                                    {
                                        try
                                        {
                                            rowCount++;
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
                                                OFFER_START_DATE = !reader.IsDBNull("OFFER_START_DATE") ? reader.GetDateTime("OFFER_START_DATE") : (DateTime?)null,
                                                OFFER_END_DATE = !reader.IsDBNull("OFFER_END_DATE") ? reader.GetDateTime("OFFER_END_DATE") : (DateTime?)null,
                                                FIRST_SALE_DATE = !reader.IsDBNull("FIRST_SALE_DATE") ? reader.GetDateTime("FIRST_SALE_DATE") : (DateTime?)null,
                                                LAST_SALE_DATE = !reader.IsDBNull("LAST_SALE_DATE") ? reader.GetDateTime("LAST_SALE_DATE") : (DateTime?)null
                                            };

                                            data.Add(item);
                                        }
                                        catch (Exception ex)
                                        {
                                            _logger.LogError(ex, $"Error processing row {rowCount}: {ex.Message}");
                                            continue;
                                        }
                                    }

                                    _logger.LogInformation($"Retrieved {data.Count} records successfully");

                                    // جلب آخر تاريخ إيصال لكل عنصر في البيانات
                                    var lastReceiptDate = await GetLastReceiptDate(branch_no);
                                    foreach (var item in data)
                                    {
                                        item.LAST_RECEIPT_DATE = lastReceiptDate;
                                    }
                                }
                            }
                            catch (OracleException ex)
                            {
                                _logger.LogError(ex, $"Oracle exception during stored procedure execution: {ex.Message}, Error Code: {ex.ErrorCode}");

                                if (ex.ErrorCode == 6550 || ex.Message.Contains("ORA-"))
                                {
                                    _logger.LogError($"Oracle SQL error: {ex.Message}");
                                }
                                else if (ex.ErrorCode == 3113 || ex.ErrorCode == 3114 || ex.ErrorCode == 12541)
                                {
                                    _logger.LogError("Database connection error - please check if the database is accessible");
                                }

                                throw new Exception($"خطأ في تنفيذ البروسيجر: {ex.Message}, رمز الخطأ: {ex.ErrorCode}", ex);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, $"General exception during stored procedure execution: {ex.Message}");
                                throw new Exception($"خطأ غير متوقع أثناء تنفيذ البروسيجر: {ex.Message}", ex);
                            }
                        }
                    }
                    catch (OracleException ex)
                    {
                        _logger.LogError(ex, $"Oracle connection error: {ex.Message}, Error Code: {ex.ErrorCode}");
                        throw new Exception($"خطأ في الاتصال بقاعدة البيانات: {ex.Message}, رمز الخطأ: {ex.ErrorCode}", ex);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"General connection error: {ex.Message}");
                        throw new Exception($"خطأ غير متوقع أثناء الاتصال بقاعدة البيانات: {ex.Message}", ex);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Final error in GetOfferRepoData: {ex.Message}");
                throw;
            }

            return data;
        }
        [HttpPost]
        public async Task<IActionResult> GetCompanyData([FromBody] OfferSearchModel searchModel)
        {
            _logger.LogInformation($"GetCompanyData method called with parameters: v_year={searchModel?.v_year}, branch_nos={string.Join(",", searchModel?.branch_nos ?? new List<int>())}, from_date={searchModel?.from_date}, to_date={searchModel?.to_date}, offer={searchModel?.offer}");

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
                var companies = new List<CompanyViewModel>();

                foreach (var branch in searchModel.branch_nos)
                {
                    var branchCompanies = await GetCompanyReportData(
                        searchModel.v_year,
                        branch,
                        searchModel.from_date,
                        searchModel.to_date,
                        searchModel.offer
                    );

                    // دمج نتائج الشركات من فروع مختلفة
                    foreach (var company in branchCompanies)
                    {
                        var existingCompany = companies.FirstOrDefault(c => c.CompanyCode == company.CompanyCode);
                        if (existingCompany == null)
                        {
                            companies.Add(company);
                        }
                        else
                        {
                            // دمج البيانات للشركة الموجودة
                            existingCompany.TotalDifference += company.TotalDifference;
                            existingCompany.TotalCompanyShare += company.TotalCompanyShare;
                            existingCompany.TotalMCEShare += company.TotalMCEShare;
                            existingCompany.TotalReturnedItems += company.TotalReturnedItems;
                            existingCompany.OffersCount += company.OffersCount;

                            // دمج عروض الشركة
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
                }

                // ترتيب الشركات حسب إجمالي الفروقات تنازلياً
                companies = companies.OrderByDescending(c => c.TotalDifference).ToList();

                // Add dates to ViewBag for display
                ViewBag.Year = searchModel.v_year;
                ViewBag.QueryFromDate = searchModel.from_date;
                ViewBag.QueryToDate = searchModel.to_date;
                ViewBag.TodayDate = DateTime.Today.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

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

            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = new OracleCommand("COMMDIV.GET_COMPANY_REPORT_DATA", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;

                    // إضافة المعاملات بأسماء Oracle الصحيحة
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

                    // إضافة معامل رقم العرض كمعامل اختياري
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

                    // معامل الإخراج (RefCursor)
                    var cursorParameter = new OracleParameter("P_CURSOR", OracleDbType.RefCursor)
                    {
                        Direction = ParameterDirection.Output
                    };
                    command.Parameters.Add(cursorParameter);

                    try
                    {
                        await command.ExecuteNonQueryAsync();

                        // قراءة البيانات من RefCursor
                        using (var reader = ((OracleRefCursor)cursorParameter.Value).GetDataReader())
                        {
                            // طباعة معلومات عن أعمدة النتائج للتشخيص
                            _logger.LogInformation($"Result set has {reader.FieldCount} columns:");
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                _logger.LogInformation($"Column {i}: Name='{reader.GetName(i)}', Type='{reader.GetFieldType(i).Name}'");
                            }
                            int rowNumber = 0;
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

                                    // قراءة البيانات مع معالجة مفصلة لأنواع Oracle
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

                                    try
                                    {
                                        // Column 0: COMPANY_CODE
                                        if (!reader.IsDBNull(0))
                                        {
                                            var rawValue = reader.GetValue(0);
                                            _logger.LogDebug($"Row {rowNumber}, Column 0 (COMPANY_CODE): Type={rawValue.GetType().Name}, Value={rawValue}");

                                            if (rawValue is decimal decimalValue)
                                                companyCode = Convert.ToInt32(decimalValue);
                                            else if (rawValue is int intValue)
                                                companyCode = intValue;
                                            else if (rawValue is long longValue)
                                                companyCode = Convert.ToInt32(longValue);
                                            else
                                                companyCode = Convert.ToInt32(rawValue);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError($"Error converting COMPANY_CODE at row {rowNumber}: {ex.Message}. Raw value: {reader.GetValue(0)}, Type: {reader.GetValue(0)?.GetType().Name}");
                                        throw new InvalidCastException($"خطأ في تحويل رمز الشركة في الصف {rowNumber}: {ex.Message}");
                                    }

                                    try
                                    {
                                        // Column 1: COMPANY_NAME
                                        if (!reader.IsDBNull(1))
                                        {
                                            companyName = reader.GetString(1);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError($"Error converting COMPANY_NAME at row {rowNumber}: {ex.Message}");
                                        throw new InvalidCastException($"خطأ في تحويل اسم الشركة في الصف {rowNumber}: {ex.Message}");
                                    }

                                    try
                                    {
                                        // Column 2: OFFER_NO
                                        if (!reader.IsDBNull(2))
                                        {
                                            var rawValue = reader.GetValue(2);
                                            _logger.LogDebug($"Row {rowNumber}, Column 2 (OFFER_NO): Type={rawValue.GetType().Name}, Value={rawValue}");

                                            if (rawValue is decimal decimalValue)
                                                offerNo = Convert.ToInt32(decimalValue);
                                            else if (rawValue is int intValue)
                                                offerNo = intValue;
                                            else
                                                offerNo = Convert.ToInt32(rawValue);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError($"Error converting OFFER_NO at row {rowNumber}: {ex.Message}. Raw value: {reader.GetValue(2)}, Type: {reader.GetValue(2)?.GetType().Name}");
                                        throw new InvalidCastException($"خطأ في تحويل رقم العرض في الصف {rowNumber}: {ex.Message}");
                                    }

                                    try
                                    {
                                        // Column 3: OFFER_DESC
                                        if (!reader.IsDBNull(3))
                                        {
                                            offerDesc = reader.GetString(3);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError($"Error converting OFFER_DESC at row {rowNumber}: {ex.Message}");
                                        throw new InvalidCastException($"خطأ في تحويل وصف العرض في الصف {rowNumber}: {ex.Message}");
                                    }

                                    try
                                    {
                                        // Column 4: NET_QTY
                                        if (!reader.IsDBNull(4))
                                        {
                                            var rawValue = reader.GetValue(4);
                                            _logger.LogDebug($"Row {rowNumber}, Column 4 (NET_QTY): Type={rawValue.GetType().Name}, Value={rawValue}");
                                            netQty = Convert.ToDecimal(rawValue);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError($"Error converting NET_QTY at row {rowNumber}: {ex.Message}. Raw value: {reader.GetValue(4)}, Type: {reader.GetValue(4)?.GetType().Name}");
                                        throw new InvalidCastException($"خطأ في تحويل صافي الكمية في الصف {rowNumber}: {ex.Message}");
                                    }

                                    try
                                    {
                                        // Column 5: TOTAL_DIFFERENCE
                                        if (!reader.IsDBNull(5))
                                        {
                                            var rawValue = reader.GetValue(5);
                                            _logger.LogDebug($"Row {rowNumber}, Column 5 (TOTAL_DIFFERENCE): Type={rawValue.GetType().Name}, Value={rawValue}");
                                            totalDifference = Convert.ToDecimal(rawValue);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError($"Error converting TOTAL_DIFFERENCE at row {rowNumber}: {ex.Message}. Raw value: {reader.GetValue(5)}, Type: {reader.GetValue(5)?.GetType().Name}");
                                        throw new InvalidCastException($"خطأ في تحويل إجمالي الفرق في الصف {rowNumber}: {ex.Message}");
                                    }

                                    try
                                    {
                                        // Column 6: RETURN_QTY
                                        if (!reader.IsDBNull(6))
                                        {
                                            var rawValue = reader.GetValue(6);
                                            _logger.LogDebug($"Row {rowNumber}, Column 6 (RETURN_QTY): Type={rawValue.GetType().Name}, Value={rawValue}");
                                            returnQty = Convert.ToDecimal(rawValue);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError($"Error converting RETURN_QTY at row {rowNumber}: {ex.Message}. Raw value: {reader.GetValue(6)}, Type: {reader.GetValue(6)?.GetType().Name}");
                                        throw new InvalidCastException($"خطأ في تحويل كمية الإرجاع في الصف {rowNumber}: {ex.Message}");
                                    }

                                    try
                                    {
                                        // Column 7: COMPANY_SHARE
                                        if (!reader.IsDBNull(7))
                                        {
                                            var rawValue = reader.GetValue(7);
                                            _logger.LogDebug($"Row {rowNumber}, Column 7 (COMPANY_SHARE): Type={rawValue.GetType().Name}, Value={rawValue}");
                                            companyShare = Convert.ToDecimal(rawValue);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError($"Error converting COMPANY_SHARE at row {rowNumber}: {ex.Message}. Raw value: {reader.GetValue(7)}, Type: {reader.GetValue(7)?.GetType().Name}");
                                        throw new InvalidCastException($"خطأ في تحويل حصة الشركة في الصف {rowNumber}: {ex.Message}");
                                    }

                                    try
                                    {
                                        // Column 8: MCE_SHARE
                                        if (!reader.IsDBNull(8))
                                        {
                                            var rawValue = reader.GetValue(8);
                                            _logger.LogDebug($"Row {rowNumber}, Column 8 (MCE_SHARE): Type={rawValue.GetType().Name}, Value={rawValue}");
                                            mceShare = Convert.ToDecimal(rawValue);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError($"Error converting MCE_SHARE at row {rowNumber}: {ex.Message}. Raw value: {reader.GetValue(8)}, Type: {reader.GetValue(8)?.GetType().Name}");
                                        throw new InvalidCastException($"خطأ في تحويل حصة MCE في الصف {rowNumber}: {ex.Message}");
                                    }

                                    try
                                    {
                                        // Column 9: OFFER_START_DATE
                                        if (!reader.IsDBNull(9))
                                        {
                                            var rawValue = reader.GetValue(9);
                                            _logger.LogDebug($"Row {rowNumber}, Column 9 (OFFER_START_DATE): Type={rawValue.GetType().Name}, Value={rawValue}");

                                            if (rawValue is DateTime dateValue)
                                                offerStartDate = dateValue;
                                            else if (rawValue is string stringValue && DateTime.TryParse(stringValue, out DateTime parsedDate))
                                                offerStartDate = parsedDate;
                                            else
                                                offerStartDate = Convert.ToDateTime(rawValue);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError($"Error converting OFFER_START_DATE at row {rowNumber}: {ex.Message}. Raw value: {reader.GetValue(9)}, Type: {reader.GetValue(9)?.GetType().Name}");
                                        throw new InvalidCastException($"خطأ في تحويل تاريخ بداية العرض في الصف {rowNumber}: {ex.Message}");
                                    }

                                    try
                                    {
                                        // Column 10: OFFER_END_DATE
                                        if (!reader.IsDBNull(10))
                                        {
                                            var rawValue = reader.GetValue(10);
                                            _logger.LogDebug($"Row {rowNumber}, Column 10 (OFFER_END_DATE): Type={rawValue.GetType().Name}, Value={rawValue}");

                                            if (rawValue is DateTime dateValue)
                                                offerEndDate = dateValue;
                                            else if (rawValue is string stringValue && DateTime.TryParse(stringValue, out DateTime parsedDate))
                                                offerEndDate = parsedDate;
                                            else
                                                offerEndDate = Convert.ToDateTime(rawValue);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogError($"Error converting OFFER_END_DATE at row {rowNumber}: {ex.Message}. Raw value: {reader.GetValue(10)}, Type: {reader.GetValue(10)?.GetType().Name}");
                                        throw new InvalidCastException($"خطأ في تحويل تاريخ نهاية العرض في الصف {rowNumber}: {ex.Message}");
                                    }

                                    // تحديد حالة العرض
                                    OfferStatus offerStatus = OfferStatus.Active;
                                    if (offerStartDate.HasValue && offerEndDate.HasValue)
                                    {
                                        var today = DateTime.Today;
                                        if (today < offerStartDate.Value)
                                            offerStatus = OfferStatus.NotStarted;
                                        else if (today > offerEndDate.Value)
                                            offerStatus = OfferStatus.Ended;
                                    }

                                    // إضافة أو تحديث الشركة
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

                                    // إضافة بيانات العرض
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

                                    // تحديث الإجماليات للشركة
                                    companyDict[companyCode].TotalDifference += totalDifference;
                                    companyDict[companyCode].TotalCompanyShare += companyShare;
                                    companyDict[companyCode].TotalMCEShare += mceShare;
                                    companyDict[companyCode].TotalReturnedItems += (int)returnQty;
                                    companyDict[companyCode].OffersCount++;

                                    _logger.LogDebug($"Successfully processed row {rowNumber} for company {companyCode} ({companyName})");
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogError(ex, $"Error processing row {rowNumber}: {ex.Message}");
                                    throw new Exception($"خطأ في معالجة الصف رقم {rowNumber}: {ex.Message}", ex);
                                }
                            }

                            _logger.LogInformation($"Successfully processed {rowNumber} rows from stored procedure");
                        }
                    }
                    catch (OracleException ex)
                    {
                        _logger.LogError(ex, $"Oracle exception during stored procedure execution: {ex.Message}, Error Code: {ex.ErrorCode}");
                        throw new Exception($"خطأ في قاعدة البيانات Oracle: {ex.Message} (رمز الخطأ: {ex.ErrorCode})", ex);
                    }
                    catch (InvalidCastException ex)
                    {
                        _logger.LogError(ex, $"Cast exception during data processing: {ex.Message}");
                        throw; // Re-throw the detailed cast exception
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"General exception during stored procedure execution: {ex.Message}");
                        throw new Exception($"خطأ عام في استرجاع بيانات الشركات: {ex.Message}", ex);
                    }
                }
            }

            return companyDict.Values.ToList();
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