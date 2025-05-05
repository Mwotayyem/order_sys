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

namespace MCE_Electronic_Orders.Controllers
{
    public class OfferRepoController : Controller
    {
        private readonly string _connectionString;
        private readonly ILogger<OfferRepoController> _logger;

        public OfferRepoController(IConfiguration configuration, ILogger<OfferRepoController> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection3");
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

                            // CurrentStatus is automatically calculated by the property in the model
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

                        // CurrentStatus is automatically calculated by the property in the model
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
                    using (var command = new OracleCommand("SELECT STORE_CODE, MARKET_NAME FROM ALL_MCE.TBL_MARKETS ORDER BY MARKET_NAME", connection))
                    {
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
                _logger.LogError(ex, "Error retrieving markets");
            }

            return markets;
        }

        private async Task<List<OfferRepoData>> GetOfferRepoData(int? offer, int v_year, int branch_no, string from_date, string to_date)
        {
            var data = new List<OfferRepoData>();

            _logger.LogInformation($"Executing offer report query with: Offer: {offer}, Year: {v_year}, Branch: {branch_no}, From: {from_date}, To: {to_date}");

            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                // استعلام واحد مع شرط شرطي لرقم العرض
                string sql = @"
            SELECT 
                Decode(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO) AS BRANCHNO,
                (SELECT MARKET_NAME FROM ALL_MCE.TBL_MARKETS WHERE STORE_CODE = B.BRANCHNO AND ROWNUM = 1) AS MARKET_NAME,
                C.OFF_SERIAL AS OFFER_NO,
                (SELECT OFFER_DESC FROM ALL_MCE.TBL_OFFER 
                 WHERE OFFER_NO = C.OFF_SERIAL AND OFFER_YEAR = C.OFF_YEAR AND ROWNUM = 1) AS OFFER_DESC,
                SUM(DECODE(B.RECEIPTTYPE, 1, 1, 2, -1) * NVL(A.ITEMQTY, 0)) AS NetQty,
                SUM(DECODE(B.RECEIPTTYPE, 1, 1, 2, -1) * NVL(A.ITEMQTY, 0) * 
                    (NVL(C.OFF_ITEMOLDPRICE, 0) - NVL(C.OFF_ITEMNEWPRICE, 0))) AS Total,
                SUM(CASE WHEN B.RECEIPTTYPE = 2 THEN NVL(A.ITEMQTY, 0) ELSE 0 END) AS ReturnQty,
                SUM(CASE WHEN B.RECEIPTTYPE = 2 THEN 
                    NVL(A.ITEMQTY, 0) * (NVL(C.OFF_ITEMOLDPRICE, 0) - NVL(C.OFF_ITEMNEWPRICE, 0)) 
                    ELSE 0 END) AS ReturnAmount,
                (SELECT OFFER_START_DATE FROM ALL_MCE.TBL_OFFER 
                 WHERE OFFER_NO = C.OFF_SERIAL AND OFFER_YEAR = C.OFF_YEAR AND ROWNUM = 1) AS OFFER_START_DATE,
                (SELECT OFFER_END_DATE FROM ALL_MCE.TBL_OFFER 
                 WHERE OFFER_NO = C.OFF_SERIAL AND OFFER_YEAR = C.OFF_YEAR AND ROWNUM = 1) AS OFFER_END_DATE,
                TRUNC(MIN(A.CREATED_DATE)) AS FIRST_SALE_DATE,
                TRUNC(MAX(A.CREATED_DATE)) AS LAST_SALE_DATE
            FROM 
                ALL_MCE.TBL_IN_POSRECEIPTDTL A 
                INNER JOIN ALL_MCE.TBL_IN_POSRECEIPT B 
                    ON B.CURYEAR = A.CURYEAR 
                    AND B.BRANCHNO = A.BRANCHNO 
                    AND B.POSNO = A.POSNO
                    AND B.RECEIPTNO = A.RECEIPTNO 
                INNER JOIN all_mce.V_OFFERS C 
                    ON C.OFF_ITEMNO = A.ITEMNO 
                    AND C.OFF_SERIAL = A.OFFRESID 
            WHERE 
                B.POS_STATUS IN (1, 2) 
                AND Length(A.ITEMNO) >= 6
                AND A.ITEMPRICE = C.OFF_ITEMNEWPRICE
                AND C.OFF_YEAR = :p_v_year
                AND A.BRANCHNO = :p_branch_no
                AND TRUNC(A.CREATED_DATE) BETWEEN TO_DATE(:p_from_date, 'DD/MM/YYYY') 
                                            AND TO_DATE(:p_to_date, 'DD/MM/YYYY')
                AND (:p_offer IS NULL OR A.OFFRESID = :p_offer)
            GROUP BY 
                Decode(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO),
                B.BRANCHNO,
                C.OFF_SERIAL,
                C.OFF_YEAR
            ORDER BY 
                BRANCHNO, OFFER_NO";

                using (var command = new OracleCommand(sql, connection))
                {
                    command.Parameters.Add(new OracleParameter("p_v_year", OracleDbType.Int32) { Value = v_year });
                    command.Parameters.Add(new OracleParameter("p_branch_no", OracleDbType.Int32) { Value = branch_no });
                    command.Parameters.Add(new OracleParameter("p_from_date", OracleDbType.Varchar2) { Value = from_date });
                    command.Parameters.Add(new OracleParameter("p_to_date", OracleDbType.Varchar2) { Value = to_date });

                    // إضافة معامل رقم العرض كمعامل اختياري
                    if (offer.HasValue)
                    {
                        command.Parameters.Add(new OracleParameter("p_offer", OracleDbType.Int32) { Value = offer.Value });
                    }
                    else
                    {
                        command.Parameters.Add(new OracleParameter("p_offer", OracleDbType.Int32) { Value = DBNull.Value });
                    }

                    // تسجيل الاستعلام للتشخيص
                    _logger.LogInformation($"SQL Query: {command.CommandText}");
                    _logger.LogInformation($"Parameters: v_year={v_year}, branch_no={branch_no}, from_date={from_date}, to_date={to_date}");
                    if (offer.HasValue) _logger.LogInformation($"offer={offer.Value}");

                    try
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var item = new OfferRepoData
                                {
                                    BRANCHNO = reader.GetInt32(0),
                                    MARKET_NAME = !reader.IsDBNull(1) ? reader.GetString(1) : null,
                                    OFFER_NO = reader.GetInt32(2),
                                    OFFER_DESC = !reader.IsDBNull(3) ? reader.GetString(3) : null,
                                    NetQty = reader.GetDecimal(4),
                                    Total = reader.GetDecimal(5),
                                    ReturnQty = reader.GetDecimal(6),
                                    ReturnAmount = reader.GetDecimal(7),
                                    OFFER_START_DATE = !reader.IsDBNull(8) ? reader.GetDateTime(8) : (DateTime?)null,
                                    OFFER_END_DATE = !reader.IsDBNull(9) ? reader.GetDateTime(9) : (DateTime?)null,
                                    FIRST_SALE_DATE = !reader.IsDBNull(10) ? reader.GetDateTime(10) : (DateTime?)null,
                                    LAST_SALE_DATE = !reader.IsDBNull(11) ? reader.GetDateTime(11) : (DateTime?)null
                                };

                                data.Add(item);
                            }
                        }
                    }
                    catch (OracleException ex)
                    {
                        _logger.LogError(ex, $"Oracle exception during query execution: {ex.Message}, Error Code: {ex.ErrorCode}");
                        throw; // إعادة رمي الاستثناء للمعالجة في المستوى الأعلى
                    }
                }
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

            _logger.LogInformation($"Executing company report query with: Year: {v_year}, Branch: {branch_no}, From: {from_date}, To: {to_date}, Offer: {offer}");

            using (var connection = new OracleConnection(_connectionString))
            {
                await connection.OpenAsync();

                string sql = @"
        SELECT
            (SELECT OFFER_COMPANY FROM ALL_MCE.TBL_OFFER 
             WHERE OFFER_NO = C.OFF_SERIAL AND OFFER_YEAR = C.OFF_YEAR AND ROWNUM = 1) AS COMPANY_CODE,
            (SELECT COMP_NAME FROM ALL_MCE.TBL_AGRMNT 
             WHERE COMP_CODE = (SELECT OFFER_COMPANY FROM ALL_MCE.TBL_OFFER 
                                 WHERE OFFER_NO = C.OFF_SERIAL AND OFFER_YEAR = C.OFF_YEAR AND ROWNUM = 1)
             AND ROWNUM = 1) AS COMPANY_NAME,
            C.OFF_SERIAL AS OFFER_NO,
            (SELECT OFFER_DESC FROM ALL_MCE.TBL_OFFER 
             WHERE OFFER_NO = C.OFF_SERIAL AND OFFER_YEAR = C.OFF_YEAR AND ROWNUM = 1) AS OFFER_DESC,
            SUM(DECODE(B.RECEIPTTYPE, 1, 1, 2, -1) * NVL(A.ITEMQTY, 0)) AS NET_QTY,
            SUM(DECODE(B.RECEIPTTYPE, 1, 1, 2, -1) * NVL(A.ITEMQTY, 0) * 
                (NVL(C.OFF_ITEMOLDPRICE, 0) - NVL(C.OFF_ITEMNEWPRICE, 0))) AS TOTAL_DIFFERENCE,
            SUM(CASE WHEN B.RECEIPTTYPE = 2 THEN NVL(A.ITEMQTY, 0) ELSE 0 END) AS RETURN_QTY,
            SUM(DECODE(B.RECEIPTTYPE, 1, 1, 2, -1) * NVL(A.ITEMQTY, 0) * 
                (SELECT NVL(ITEM_COMPANY_COST, 0) FROM ALL_MCE.TBL_OFFER 
                 WHERE OFFER_NO = C.OFF_SERIAL AND ITEM_CODE = A.ITEMNO 
                 AND OFFER_YEAR = C.OFF_YEAR AND ROWNUM = 1)) AS COMPANY_SHARE,
            SUM(DECODE(B.RECEIPTTYPE, 1, 1, 2, -1) * NVL(A.ITEMQTY, 0) * 
                (SELECT NVL(ITEM_MCE_COST, 0) FROM ALL_MCE.TBL_OFFER 
                 WHERE OFFER_NO = C.OFF_SERIAL AND ITEM_CODE = A.ITEMNO 
                 AND OFFER_YEAR = C.OFF_YEAR AND ROWNUM = 1)) AS MCE_SHARE,
            (SELECT OFFER_START_DATE FROM ALL_MCE.TBL_OFFER 
             WHERE OFFER_NO = C.OFF_SERIAL AND OFFER_YEAR = C.OFF_YEAR AND ROWNUM = 1) AS OFFER_START_DATE,
            (SELECT OFFER_END_DATE FROM ALL_MCE.TBL_OFFER 
             WHERE OFFER_NO = C.OFF_SERIAL AND OFFER_YEAR = C.OFF_YEAR AND ROWNUM = 1) AS OFFER_END_DATE
        FROM 
            ALL_MCE.TBL_IN_POSRECEIPTDTL A 
            INNER JOIN ALL_MCE.TBL_IN_POSRECEIPT B 
                ON B.CURYEAR = A.CURYEAR 
                AND B.BRANCHNO = A.BRANCHNO 
                AND B.POSNO = A.POSNO
                AND B.RECEIPTNO = A.RECEIPTNO 
            INNER JOIN all_mce.V_OFFERS C 
                ON C.OFF_ITEMNO = A.ITEMNO 
                AND C.OFF_SERIAL = A.OFFRESID 
        WHERE 
            B.POS_STATUS IN (1, 2) 
            AND Length(A.ITEMNO) >= 6
            AND A.ITEMPRICE = C.OFF_ITEMNEWPRICE
            AND C.OFF_YEAR = :p_v_year
            AND A.BRANCHNO = :p_branch_no
            AND TRUNC(A.CREATED_DATE) BETWEEN TO_DATE(:p_from_date, 'DD/MM/YYYY') 
                                        AND TO_DATE(:p_to_date, 'DD/MM/YYYY')
            AND (:p_offer IS NULL OR A.OFFRESID = :p_offer)
        GROUP BY 
            C.OFF_SERIAL,
            C.OFF_YEAR
        ORDER BY 
            COMPANY_NAME, OFFER_NO";

                using (var command = new OracleCommand(sql, connection))
                {
                    command.Parameters.Add(new OracleParameter("p_v_year", OracleDbType.Int32) { Value = v_year });
                    command.Parameters.Add(new OracleParameter("p_branch_no", OracleDbType.Int32) { Value = branch_no });
                    command.Parameters.Add(new OracleParameter("p_from_date", OracleDbType.Varchar2) { Value = from_date });
                    command.Parameters.Add(new OracleParameter("p_to_date", OracleDbType.Varchar2) { Value = to_date });

                    // إضافة معامل رقم العرض كمعامل اختياري
                    if (offer.HasValue)
                    {
                        command.Parameters.Add(new OracleParameter("p_offer", OracleDbType.Int32) { Value = offer.Value });
                    }
                    else
                    {
                        command.Parameters.Add(new OracleParameter("p_offer", OracleDbType.Int32) { Value = DBNull.Value });
                    }

                    try
                    {
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                if (reader.IsDBNull(0))
                                    continue;

                                int companyCode = reader.GetInt32(0);
                                string companyName = !reader.IsDBNull(1) ? reader.GetString(1) : "شركة غير معروفة";
                                int offerNo = reader.GetInt32(2);
                                string offerDesc = !reader.IsDBNull(3) ? reader.GetString(3) : null;
                                decimal netQty = reader.GetDecimal(4);
                                decimal totalDifference = reader.GetDecimal(5);
                                decimal returnQty = reader.GetDecimal(6);
                                decimal companyShare = reader.GetDecimal(7);
                                decimal mceShare = reader.GetDecimal(8);
                                DateTime? offerStartDate = !reader.IsDBNull(9) ? reader.GetDateTime(9) : (DateTime?)null;
                                DateTime? offerEndDate = !reader.IsDBNull(10) ? reader.GetDateTime(10) : (DateTime?)null;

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
                            }
                        }
                    }
                    catch (OracleException ex)
                    {
                        _logger.LogError(ex, $"Oracle exception during company query execution: {ex.Message}, Error Code: {ex.ErrorCode}");
                        throw;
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