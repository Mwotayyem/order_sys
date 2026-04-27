using MCE_Electronic_Orders.Interfaces;
using MCE_Electronic_Orders.Models.CharityCard;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Repositories
{
    public class CharityCardRepository : ICharityCardRepository
    {
        private readonly string _connectionString;
        private readonly ILogger<CharityCardRepository> _logger;

        public CharityCardRepository(IConfiguration configuration, ILogger<CharityCardRepository> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _logger = logger;
        }

        #region Helpers

        public async Task<List<CompanyViewModel>> GetCompaniesAsync()
        {
            var result = new List<CompanyViewModel>();
            using (var conn = new OracleConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (var cmd = new OracleCommand("MCECARD.SP_GET_ALL_COMPANIES", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor, ParameterDirection.Output);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            result.Add(new CompanyViewModel
                            {
                                Id = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                Name = reader.IsDBNull(1) ? "" : reader.GetString(1)
                            });
                        }
                    }
                }
            }
            return result;
        }

        public async Task<List<MarketViewModel>> GetMarketsAsync()
        {
            var result = new List<MarketViewModel>();
            using (var conn = new OracleConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (var cmd = new OracleCommand("COMMDIV.GET_ALL_MARKETS", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor, ParameterDirection.Output);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            result.Add(new MarketViewModel
                            {
                                Id = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                                Name = reader.IsDBNull(1) ? "" : reader.GetString(1)
                            });
                        }
                    }
                }
            }
            return result;
        }

        #endregion

        #region Reports

        public async Task<List<AllCardsReportViewModel>> GetAllCardsReportAsync()
        {
            return await ExecuteReaderAsync<AllCardsReportViewModel>("MCECARD.SP_GET_ALL_CARDS_REPORT",
                reader => new AllCardsReportViewModel
                {
                    CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                    CompanyName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    CountOut = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                    SumOut = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3)),
                    CountIn = reader.IsDBNull(4) ? 0 : Convert.ToInt32(reader.GetValue(4)),
                    SumIn = reader.IsDBNull(5) ? 0 : Convert.ToDecimal(reader.GetValue(5))
                });
        }

        public async Task<List<CardsByBatchViewModel>> GetCardsByBatchAsync(int? companyId, bool zeroIn)
        {
            var pms = new List<OracleParameter> {
                new OracleParameter("p_company_id", OracleDbType.Int32) { Value = (object)companyId ?? DBNull.Value },
                new OracleParameter("p_zero_in", OracleDbType.Int32) { Value = zeroIn ? 1 : 0 }
            };
            return await ExecuteReaderAsync<CardsByBatchViewModel>("MCECARD.SP_GET_CARDS_BY_BATCH",
                reader => new CardsByBatchViewModel
                {
                    CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                    CompanyName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    BatchNo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    CountOut = reader.IsDBNull(3) ? 0 : Convert.ToInt32(reader.GetValue(3)),
                    SumOut = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4)),
                    CountIn = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetValue(5)),
                    SumIn = reader.IsDBNull(6) ? 0 : Convert.ToDecimal(reader.GetValue(6))
                }, pms);
        }

        public async Task<List<CardsByBatchAndAmountViewModel>> GetCardsByBatchAndAmountAsync(int? companyId, string batchPrefix)
        {
            var pms = new List<OracleParameter> {
                new OracleParameter("p_company_id", OracleDbType.Int32) { Value = (object)companyId ?? DBNull.Value },
                new OracleParameter("p_batch_prefix", OracleDbType.Varchar2) { Value = (object)batchPrefix ?? DBNull.Value }
            };
            return await ExecuteReaderAsync<CardsByBatchAndAmountViewModel>("MCECARD.SP_GET_CARDS_BY_BATCH_AMT",
                reader => new CardsByBatchAndAmountViewModel
                {
                    CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                    CompanyName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    CountOut = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                    SumOut = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3)),
                    CountIn = reader.IsDBNull(4) ? 0 : Convert.ToInt32(reader.GetValue(4)),
                    SumIn = reader.IsDBNull(5) ? 0 : Convert.ToDecimal(reader.GetValue(5)),
                    BatchNo = reader.IsDBNull(6) ? "" : reader.GetString(6)
                }, pms);
        }

        public async Task<List<NotInCardDetailViewModel>> GetNotInCardDetailAsync(int companyId, string batchNo)
        {
            var pms = new List<OracleParameter> {
                new OracleParameter("p_company_id", OracleDbType.Int32) { Value = companyId },
                new OracleParameter("p_batch_no", OracleDbType.Varchar2) { Value = (object)batchNo ?? DBNull.Value }
            };
            return await ExecuteReaderAsync<NotInCardDetailViewModel>("MCECARD.SP_GET_NOT_IN_CARD_DETAIL",
                reader => new NotInCardDetailViewModel
                {
                    CompanyName = reader.IsDBNull(0) ? "" : reader.GetString(0),
                    BatchNo = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    Serial = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    Amount = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3)),
                    RemainingAmount = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4))
                }, pms);
        }

        public async Task<List<NotInCardSummaryViewModel>> GetNotInCardSummaryAsync(int companyId, string batchNo)
        {
            var pms = new List<OracleParameter> {
                new OracleParameter("p_company_id", OracleDbType.Int32) { Value = companyId },
                new OracleParameter("p_batch_no", OracleDbType.Varchar2) { Value = (object)batchNo ?? DBNull.Value }
            };
            return await ExecuteReaderAsync<NotInCardSummaryViewModel>("MCECARD.SP_GET_NOT_IN_CARD_SUMMARY",
                reader => new NotInCardSummaryViewModel
                {
                    CompanyName = reader.IsDBNull(0) ? "" : reader.GetString(0),
                    BatchNo = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    Count = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                    Amount = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3)),
                    SumAmount = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4)),
                    CouponType = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetValue(5))
                }, pms);
        }

        public async Task<List<SumByBatchNoViewModel>> GetSumByBatchNoAsync(string batchPrefix)
        {
            var pms = new List<OracleParameter> {
                new OracleParameter("p_batch_prefix", OracleDbType.Varchar2) { Value = batchPrefix }
            };
            return await ExecuteReaderAsync<SumByBatchNoViewModel>("MCECARD.SP_GET_SUM_BY_BATCH_NO",
                reader => new SumByBatchNoViewModel
                {
                    CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                    CompanyName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    CountOut = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                    SumOut = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3)),
                    CountIn = reader.IsDBNull(4) ? 0 : Convert.ToInt32(reader.GetValue(4)),
                    SumIn = reader.IsDBNull(5) ? 0 : Convert.ToDecimal(reader.GetValue(5))
                }, pms);
        }

        public async Task<List<BetweenDatesViewModel>> GetBetweenDatesAsync(DateTime fromDate, DateTime toDate, int? companyId, string batchNo)
        {
            var pms = new List<OracleParameter> {
                new OracleParameter("p_from_date", OracleDbType.Date) { Value = fromDate },
                new OracleParameter("p_to_date", OracleDbType.Date) { Value = toDate },
                new OracleParameter("p_company_id", OracleDbType.Int32) { Value = (object)companyId ?? DBNull.Value },
                new OracleParameter("p_batch_no", OracleDbType.Varchar2) { Value = (object)batchNo ?? DBNull.Value }
            };
            return await ExecuteReaderAsync<BetweenDatesViewModel>("MCECARD.SP_GET_BETWEEN_DATES",
                reader => new BetweenDatesViewModel
                {
                    CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                    CompanyName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    BatchNo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    BarcodeSubstring = reader.IsDBNull(3) ? "" : reader.GetString(3),
                    TotalAmount = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4)),
                    MarketId = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetValue(5)),
                    MarketName = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    BookNo = reader.IsDBNull(7) ? "" : reader.GetString(7),
                    BookDate = reader.IsDBNull(8) ? DateTime.MinValue : reader.GetDateTime(8),
                    EnterDate = reader.IsDBNull(9) ? DateTime.MinValue : reader.GetDateTime(9),
                    CouponAmount = reader.IsDBNull(10) ? 0 : Convert.ToDecimal(reader.GetValue(10))
                }, pms);
        }

        public async Task<List<MarketsBetweenDatesViewModel>> GetMarketsBetweenDatesAsync(DateTime fromDate, DateTime toDate, int? marketId)
        {
            var pms = new List<OracleParameter> {
                new OracleParameter("p_from_date", OracleDbType.Date) { Value = fromDate },
                new OracleParameter("p_to_date", OracleDbType.Date) { Value = toDate },
                new OracleParameter("p_market_id", OracleDbType.Int32) { Value = (object)marketId ?? DBNull.Value }
            };
            return await ExecuteReaderAsync<MarketsBetweenDatesViewModel>("MCECARD.SP_GET_MARKETS_BETWEEN_DATES",
                reader => new MarketsBetweenDatesViewModel
                {
                    MarketId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                    AccountNo = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    MarketName = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    Total = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3))
                }, pms);
        }

        public async Task<List<SalesNotArrivedDetailViewModel>> GetSalesNotArrivedDetailAsync(DateTime fromDate, DateTime toDate, int? marketId)
        {
            var pms = new List<OracleParameter> {
        new OracleParameter("p_from_date", OracleDbType.Date) { Value = fromDate },
        new OracleParameter("p_to_date", OracleDbType.Date) { Value = toDate },
        new OracleParameter("p_market_id", OracleDbType.Int32) { Value = (object)marketId ?? DBNull.Value }
    };

            return await ExecuteReaderAsync<SalesNotArrivedDetailViewModel>("MCECARD.SP_GET_SALES_NOT_ARR_DTL",
                reader => new SalesNotArrivedDetailViewModel
                {
                    MarketID = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                    MarketName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    CashierNo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    CashierName = reader.IsDBNull(3) ? "" : reader.GetString(3),
                    PosNo = reader.IsDBNull(4) ? 0 : Convert.ToInt32(reader.GetValue(4)),
                    ReceiptNo = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    SlipDate = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    CompanyNo = reader.IsDBNull(7) ? "" : reader.GetString(7),
                    CompanyName = reader.IsDBNull(8) ? "" : reader.GetString(8),
                    Barcode = reader.IsDBNull(9) ? "" : reader.GetString(9),
                    AccountNo = reader.IsDBNull(10) ? "" : reader.GetString(10),
                    Amount = reader.IsDBNull(11) ? 0 : Convert.ToDecimal(reader.GetValue(11))
                }, pms);
        }

        public async Task<List<SalesNotArrivedSummaryViewModel>> GetSalesNotArrivedSummaryAsync(DateTime fromDate, DateTime toDate, int? marketId)
        {
            var pms = new List<OracleParameter> {
                new OracleParameter("p_from_date", OracleDbType.Date) { Value = fromDate },
                new OracleParameter("p_to_date", OracleDbType.Date) { Value = toDate },
                new OracleParameter("p_market_id", OracleDbType.Int32) { Value = (object)marketId ?? DBNull.Value }
            };
            return await ExecuteReaderAsync<SalesNotArrivedSummaryViewModel>("MCECARD.SP_GET_SALES_NOT_ARR_SUM",
                reader => new SalesNotArrivedSummaryViewModel
                {
                    BranchNo = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                    MarketName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    Count = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                    Total = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3))
                }, pms);
        }

        public async Task<List<SearchByMarketViewModel>> GetSearchByMarketAsync(int marketId)
        {
            var pms = new List<OracleParameter> {
                new OracleParameter("p_market_id", OracleDbType.Int32) { Value = marketId }
            };
            return await ExecuteReaderAsync<SearchByMarketViewModel>("MCECARD.SP_SEARCH_BOOKS_BY_MARKET",
                reader => new SearchByMarketViewModel
                {
                    MarketId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                    MarketName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    BookNo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    BookDate = reader.IsDBNull(3) ? DateTime.MinValue : reader.GetDateTime(3),
                    EnterDate = reader.IsDBNull(4) ? DateTime.MinValue : reader.GetDateTime(4),
                    Count = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetValue(5)),
                    Amount = reader.IsDBNull(6) ? 0 : Convert.ToDecimal(reader.GetValue(6))
                }, pms);
        }

        public async Task<List<PrintBookViewModel>> GetPrintBookDataAsync(int marketId, string bookNo, DateTime bookDate, DateTime enterDate)
        {
            var pms = new List<OracleParameter> {
                new OracleParameter("p_market_id", OracleDbType.Int32) { Value = marketId },
                new OracleParameter("p_book_no", OracleDbType.Varchar2) { Value = bookNo },
                new OracleParameter("p_book_date", OracleDbType.Date) { Value = bookDate },
                new OracleParameter("p_enter_date", OracleDbType.Date) { Value = enterDate }
            };
            return await ExecuteReaderAsync<PrintBookViewModel>("MCECARD.SP_GET_PRINT_BOOK_DATA",
                reader => new PrintBookViewModel
                {
                    MarketId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                    MarketDesc = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    Amount = reader.IsDBNull(2) ? 0 : Convert.ToDecimal(reader.GetValue(2)),
                    AmountCount = reader.IsDBNull(3) ? 0 : Convert.ToInt32(reader.GetValue(3)),
                    Total = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4)),
                    BookNo = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    BookDate = reader.IsDBNull(6) ? DateTime.MinValue : reader.GetDateTime(6),
                    CompanyId = reader.IsDBNull(7) ? 0 : Convert.ToInt32(reader.GetValue(7)),
                    CompanyName = reader.IsDBNull(8) ? "" : reader.GetString(8),
                    BatchNo = reader.IsDBNull(9) ? "" : reader.GetString(9)
                }, pms);
        }

        public async Task<List<ByDateViewModel>> GetByDateMatchAsync(DateTime toDate)
        {
            var pms = new List<OracleParameter> {
                new OracleParameter("p_to_date", OracleDbType.Date) { Value = toDate }
            };
            return await ExecuteReaderAsync<ByDateViewModel>("MCECARD.SP_GET_BY_DATE_MATCH",
                reader => new ByDateViewModel
                {
                    CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                    CompanyName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    BatchNo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    CountOut = reader.IsDBNull(3) ? 0 : Convert.ToInt32(reader.GetValue(3)),
                    SumOut = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4)),
                    CountIn = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetValue(5)),
                    SumIn = reader.IsDBNull(6) ? 0 : Convert.ToDecimal(reader.GetValue(6))
                }, pms);
        }

        #endregion

        #region Auto Inject

        public async Task<int> ExecuteAutoInjectAsync(DateTime enterDate, string bookNo, DateTime bookDate, DateTime fromDate, DateTime toDate)
        {
            using (var conn = new OracleConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (var cmd = new OracleCommand("MCECARD.PRO_COUPON_TRAN", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("P_CA_ENTER_DATE", OracleDbType.Date).Value = enterDate;
                    cmd.Parameters.Add("P_CA_BOOK_NO", OracleDbType.Varchar2).Value = bookNo;
                    cmd.Parameters.Add("P_CA_BOOK_DATE", OracleDbType.Date).Value = bookDate;
                    cmd.Parameters.Add("P_FOMRDATE", OracleDbType.Date).Value = fromDate;
                    cmd.Parameters.Add("P_TODATE", OracleDbType.Date).Value = toDate;

                    cmd.Parameters.Add("p_R", OracleDbType.Int32, ParameterDirection.Output);

                    await cmd.ExecuteNonQueryAsync();

                    int result = Convert.ToInt32(cmd.Parameters["p_R"].Value.ToString());
                    return result;
                }
            }
        }

        public async Task<List<AutoInjectMarketReportModel>> GetAutoInjectMarketReportAsync(string monthYear, string bookNo)
        {
            var pms = new List<OracleParameter> {
                new OracleParameter("p_month_year", OracleDbType.Varchar2) { Value = monthYear },
                new OracleParameter("p_book_no", OracleDbType.Varchar2) { Value = bookNo }
            };
            return await ExecuteReaderAsync<AutoInjectMarketReportModel>("MCECARD.SP_AUTO_INJECT_MKT_REPORT",
                reader => new AutoInjectMarketReportModel
                {
                    MarketId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                    MarketName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    Count = reader.IsDBNull(2) ? 0 : Convert.ToInt32(reader.GetValue(2)),
                    Total = reader.IsDBNull(3) ? 0 : Convert.ToDecimal(reader.GetValue(3))
                }, pms);
        }

        public async Task<List<AutoInjectCompanyReportModel>> GetAutoInjectCompanyReportAsync(string monthYear, string bookNo)
        {
            var pms = new List<OracleParameter> {
                new OracleParameter("p_month_year", OracleDbType.Varchar2) { Value = monthYear },
                new OracleParameter("p_book_no", OracleDbType.Varchar2) { Value = bookNo }
            };
            return await ExecuteReaderAsync<AutoInjectCompanyReportModel>("MCECARD.SP_AUTO_INJECT_CO_REPORT",
                reader => new AutoInjectCompanyReportModel
                {
                    CompanyId = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                    CompanyName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    BatchNo = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    Count = reader.IsDBNull(3) ? 0 : Convert.ToInt32(reader.GetValue(3)),
                    Total = reader.IsDBNull(4) ? 0 : Convert.ToDecimal(reader.GetValue(4))
                }, pms);
        }

        #endregion

        #region Core Generic Executor

        private async Task<List<T>> ExecuteReaderAsync<T>(string spName, Func<OracleDataReader, T> map, List<OracleParameter> parameters = null)
        {
            var result = new List<T>();
            try
            {
                using (var conn = new OracleConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    using (var cmd = new OracleCommand(spName, conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        if (parameters != null)
                        {
                            foreach (var param in parameters)
                                cmd.Parameters.Add(param);
                        }
                        cmd.Parameters.Add("p_cursor", OracleDbType.RefCursor, ParameterDirection.Output);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                result.Add(map((OracleDataReader)reader));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error executing stored procedure: {spName}");
                throw;
            }
            return result;
        }

        #endregion

        #region Manual InputCard

        public async Task<(int status, string message)> ProcessManualInputCardAsync(string barcode, int marketId, DateTime enterDate, string bookNo, DateTime bookDate)
        {
            using (var conn = new OracleConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (var cmd = new OracleCommand("MCECARD.PRO_INSERT_MANUAL_CHECK", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("p_barcode", OracleDbType.Varchar2).Value = barcode;
                    cmd.Parameters.Add("p_market_id", OracleDbType.Int32).Value = marketId;
                    cmd.Parameters.Add("p_enter_date", OracleDbType.Date).Value = enterDate;
                    cmd.Parameters.Add("p_book_no", OracleDbType.Varchar2).Value = bookNo;
                    cmd.Parameters.Add("p_book_date", OracleDbType.Date).Value = bookDate;

                    var outStatus = new OracleParameter("p_status", OracleDbType.Int32);
                    outStatus.Direction = ParameterDirection.Output;
                    cmd.Parameters.Add(outStatus);

                    var outMessage = new OracleParameter("p_message", OracleDbType.Varchar2, 500);
                    outMessage.Direction = ParameterDirection.Output;
                    cmd.Parameters.Add(outMessage);

                    await cmd.ExecuteNonQueryAsync();

                    int status = outStatus.Value == DBNull.Value ? -1 : Convert.ToInt32(outStatus.Value.ToString());
                    string message = outMessage.Value == DBNull.Value ? "Unknown error" : outMessage.Value.ToString();

                    return (status, message);
                }
            }
        }


        public async Task<(int status, string message, int insertedCount)> ProcessMultiWaysCardsAsync(int companyId, int marketId, DateTime enterDate, string bookNo, DateTime bookDate, int methodType, long? batchNo, long? minSerial, long? maxSerial)
        {
            using (var conn = new OracleConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (var cmd = new OracleCommand("MCECARD.PROC_RECEIVE_MULTI_COUPONS", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.Add("p_companyId", OracleDbType.Int32).Value = companyId;
                    cmd.Parameters.Add("p_marketId", OracleDbType.Int32).Value = marketId;
                    cmd.Parameters.Add("p_enterDate", OracleDbType.Date).Value = enterDate;
                    cmd.Parameters.Add("p_bookNo", OracleDbType.Varchar2).Value = bookNo;
                    cmd.Parameters.Add("p_bookDate", OracleDbType.Date).Value = bookDate;
                    cmd.Parameters.Add("p_methodType", OracleDbType.Int32).Value = methodType;
                    cmd.Parameters.Add("p_batchNo", OracleDbType.Int64).Value = (object)batchNo ?? DBNull.Value;
                    cmd.Parameters.Add("p_minSerial", OracleDbType.Int64).Value = (object)minSerial ?? DBNull.Value;
                    cmd.Parameters.Add("p_maxSerial", OracleDbType.Int64).Value = (object)maxSerial ?? DBNull.Value;

                    var outStatus = new OracleParameter("p_status", OracleDbType.Int32);
                    outStatus.Direction = ParameterDirection.Output;
                    cmd.Parameters.Add(outStatus);

                    var outMessage = new OracleParameter("p_message", OracleDbType.Varchar2, 500);
                    outMessage.Direction = ParameterDirection.Output;
                    cmd.Parameters.Add(outMessage);

                    var outInserted = new OracleParameter("p_insertedCount", OracleDbType.Int32);
                    outInserted.Direction = ParameterDirection.Output;
                    cmd.Parameters.Add(outInserted);

                    await cmd.ExecuteNonQueryAsync();

                    int status = outStatus.Value == DBNull.Value ? -1 : Convert.ToInt32(outStatus.Value.ToString());
                    string message = outMessage.Value == DBNull.Value ? "Unknown error" : outMessage.Value.ToString();
                    int insertedCount = outInserted.Value == DBNull.Value ? 0 : Convert.ToInt32(outInserted.Value.ToString());

                    return (status, message, insertedCount);
                }
            }
        }

        #endregion




    }
}
