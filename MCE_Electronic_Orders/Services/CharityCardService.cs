using MCE_Electronic_Orders.Interfaces;
using MCE_Electronic_Orders.Models.CharityCard;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MCE_Electronic_Orders.Services
{
    public class CharityCardService : ICharityCardService
    {
        private readonly ICharityCardRepository _repository;

        public CharityCardService(ICharityCardRepository repository)
        {
            _repository = repository;
        }

        public async Task<List<CompanyViewModel>> GetCompaniesAsync() => await _repository.GetCompaniesAsync();
        public async Task<List<MarketViewModel>> GetMarketsAsync() => await _repository.GetMarketsAsync();

        public async Task<List<AllCardsReportViewModel>> GetAllCardsReportAsync()
            => await _repository.GetAllCardsReportAsync();

        public async Task<List<CardsByBatchViewModel>> GetCardsByBatchAsync(int? companyId, bool zeroIn)
            => await _repository.GetCardsByBatchAsync(companyId, zeroIn);

        public async Task<List<CardsByBatchAndAmountViewModel>> GetCardsByBatchAndAmountAsync(int? companyId, string batchPrefix)
            => await _repository.GetCardsByBatchAndAmountAsync(companyId, batchPrefix);

        public async Task<List<NotInCardDetailViewModel>> GetNotInCardDetailAsync(int companyId, string batchNo)
            => await _repository.GetNotInCardDetailAsync(companyId, batchNo);

        public async Task<List<NotInCardSummaryViewModel>> GetNotInCardSummaryAsync(int companyId, string batchNo)
            => await _repository.GetNotInCardSummaryAsync(companyId, batchNo);

        public async Task<List<SumByBatchNoViewModel>> GetSumByBatchNoAsync(string batchPrefix)
            => await _repository.GetSumByBatchNoAsync(batchPrefix);

        public async Task<List<BetweenDatesViewModel>> GetBetweenDatesAsync(DateTime fromDate, DateTime toDate, int? companyId, string batchNo)
            => await _repository.GetBetweenDatesAsync(fromDate, toDate, companyId, batchNo);

        public async Task<List<MarketsBetweenDatesViewModel>> GetMarketsBetweenDatesAsync(DateTime fromDate, DateTime toDate, int? marketId)
            => await _repository.GetMarketsBetweenDatesAsync(fromDate, toDate, marketId);

        public async Task<List<SalesNotArrivedDetailViewModel>> GetSalesNotArrivedDetailAsync(DateTime fromDate, DateTime toDate, int? marketId)
            => await _repository.GetSalesNotArrivedDetailAsync(fromDate, toDate, marketId);

        public async Task<List<SalesNotArrivedSummaryViewModel>> GetSalesNotArrivedSummaryAsync(DateTime fromDate, DateTime toDate, int? marketId)
            => await _repository.GetSalesNotArrivedSummaryAsync(fromDate, toDate, marketId);

        public async Task<List<SearchByMarketViewModel>> GetSearchByMarketAsync(int marketId)
            => await _repository.GetSearchByMarketAsync(marketId);

        public async Task<List<PrintBookViewModel>> GetPrintBookDataAsync(int marketId, string bookNo, DateTime bookDate, DateTime enterDate)
            => await _repository.GetPrintBookDataAsync(marketId, bookNo, bookDate, enterDate);

        public async Task<List<ByDateViewModel>> GetByDateMatchAsync(DateTime toDate)
            => await _repository.GetByDateMatchAsync(toDate);

        public async Task<int> ExecuteAutoInjectAsync(DateTime enterDate, string bookNo, DateTime bookDate, DateTime fromDate, DateTime toDate)
            => await _repository.ExecuteAutoInjectAsync(enterDate, bookNo, bookDate, fromDate, toDate);

        public async Task<List<AutoInjectMarketReportModel>> GetAutoInjectMarketReportAsync(string monthYear, string bookNo)
            => await _repository.GetAutoInjectMarketReportAsync(monthYear, bookNo);

        public async Task<List<AutoInjectCompanyReportModel>> GetAutoInjectCompanyReportAsync(string monthYear, string bookNo)
            => await _repository.GetAutoInjectCompanyReportAsync(monthYear, bookNo);

        public async Task<(int status, string message)> ProcessManualInputCardAsync(string barcode, int marketId, DateTime enterDate, string bookNo, DateTime bookDate)
            => await _repository.ProcessManualInputCardAsync(barcode, marketId, enterDate, bookNo, bookDate);

        public async Task<(int status, string message, int insertedCount)> ProcessMultiWaysCardsAsync(int companyId, int marketId, DateTime enterDate, string bookNo, DateTime bookDate, int methodType, long? batchNo, long? minSerial, long? maxSerial)
            => await _repository.ProcessMultiWaysCardsAsync(companyId, marketId, enterDate, bookNo, bookDate, methodType, batchNo, minSerial, maxSerial);
    }
}
