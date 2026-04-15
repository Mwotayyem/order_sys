using MCE_Electronic_Orders.Models.CharityCard;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Interfaces
{
    public interface ICharityCardRepository
    {
        // Dropdown helpers
        Task<List<CompanyViewModel>> GetCompaniesAsync();
        Task<List<MarketViewModel>> GetMarketsAsync();

        // Reports
        Task<List<AllCardsReportViewModel>> GetAllCardsReportAsync();
        Task<List<CardsByBatchViewModel>> GetCardsByBatchAsync(int? companyId, bool zeroIn);
        Task<List<CardsByBatchAndAmountViewModel>> GetCardsByBatchAndAmountAsync(int? companyId, string batchPrefix);
        Task<List<NotInCardDetailViewModel>> GetNotInCardDetailAsync(int companyId, string batchNo);
        Task<List<NotInCardSummaryViewModel>> GetNotInCardSummaryAsync(int companyId, string batchNo);
        Task<List<SumByBatchNoViewModel>> GetSumByBatchNoAsync(string batchPrefix);
        Task<List<BetweenDatesViewModel>> GetBetweenDatesAsync(DateTime fromDate, DateTime toDate, int? companyId, string batchNo);
        Task<List<MarketsBetweenDatesViewModel>> GetMarketsBetweenDatesAsync(DateTime fromDate, DateTime toDate, int? marketId);
        Task<List<SalesNotArrivedDetailViewModel>> GetSalesNotArrivedDetailAsync(DateTime fromDate, DateTime toDate, int? marketId);
        Task<List<SalesNotArrivedSummaryViewModel>> GetSalesNotArrivedSummaryAsync(DateTime fromDate, DateTime toDate, int? marketId);
        Task<List<SearchByMarketViewModel>> GetSearchByMarketAsync(int marketId);
        Task<List<PrintBookViewModel>> GetPrintBookDataAsync(int marketId, string bookNo, DateTime bookDate, DateTime enterDate);
        Task<List<ByDateViewModel>> GetByDateMatchAsync(DateTime toDate);

        // Auto Inject
        Task<int> ExecuteAutoInjectAsync(DateTime enterDate, string bookNo, DateTime bookDate, DateTime fromDate, DateTime toDate);
        Task<List<AutoInjectMarketReportModel>> GetAutoInjectMarketReportAsync(string monthYear, string bookNo);
        Task<List<AutoInjectCompanyReportModel>> GetAutoInjectCompanyReportAsync(string monthYear, string bookNo);
        Task<(int status, string message)> ProcessManualInputCardAsync(string barcode, int marketId, DateTime enterDate, string bookNo, DateTime bookDate);
        Task<(int status, string message, int insertedCount)> ProcessMultiWaysCardsAsync(int companyId, int marketId, DateTime enterDate, string bookNo, DateTime bookDate, int methodType, long? batchNo, long? minSerial, long? maxSerial);
    }

    // Small helper models for dropdowns if not in CharityCardViewModel
    public class CompanyViewModel { public int Id { get; set; } public string Name { get; set; } }
    public class MarketViewModel { public int Id { get; set; } public string Name { get; set; } }
}
