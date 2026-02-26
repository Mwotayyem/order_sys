# Charity Card Stored Procedures Documentation
**Source Logic**: Original C# `CharityCardQueryController.cs`

This document describes the standalone Oracle 11g stored procedures created for the Charity Card Management system. All procedures reside in the `MCECARD` schema.

## 📋 Procedure List

| Procedure Name | Associated UI Action / Button | Parameters | Description |
| :--- | :--- | :--- | :--- |
| `SP_GET_ALL_COMPANIES` | Dropdown (Companies) | `p_cursor` (OUT) | Retrieves `CH_COM_ID` and `CH_COM_DESC` from `CHARITY_COMPANY`. |
| `SP_GET_ALL_MARKETS` | Dropdown (Markets) | `p_cursor` (OUT) | Retrieves `MARKETID` and `MARKETDESC` from `MCEPOS.MARKETS`. |
| `SP_GET_ALL_CARDS_REPORT`| **BtnAllCard** | `p_cursor` (OUT) | Complex report join with `ARMYCOUPON_INFO` for accurate Type 1/2 counts. |
| `SP_GET_CARDS_BY_BATCH` | **BtnCardByBatch** | `p_company_id`, `p_zero_in`, `p_cursor` | Batch-wise report with optional filter for zero-in coupons. |
| `SP_GET_CARDS_BY_BATCH_AMT`| **BtnCardByBatchAndAmnt**| `p_company_id`, `p_batch_prefix`, `p_cursor`| Filters by company and first two digits of batch number. |
| `SP_GET_NOT_IN_CARD_DETAIL`| **BtnNotInCardDtl** | `p_company_id`, `p_batch_no`, `p_cursor` | Detailed report for missing or HQ-checked coupons. |
| `SP_GET_NOT_IN_CARD_SUMMARY`| **BtnNotInCardSum** | `p_company_id`, `p_batch_no`, `p_cursor` | Summary report (UNION ALL) for missing and HQ-checked coupons. |
| `SP_GET_SUM_BY_BATCH_NO` | **BtnSumByBatchNo** | `p_batch_prefix`, `p_cursor` | Summary grouped by company for a specific batch prefix. |
| `SP_GET_BETWEEN_DATES` | **BetweenDate** | `p_from`, `p_to`, `p_company`, `p_batch`, `p_cursor`| Joins with `CHARITY_CARDS` for full detail between dates. |
| `SP_GET_MARKETS_BETWEEN_DATES`| **BetweenDateMarkets**| `p_from`, `p_to`, `p_market`, `p_cursor`| Total amounts per market between selected dates. |
| `SP_GET_SALES_NOT_ARR_DTL`| **BtnSalesNotArrivedDtl**| `p_from`, `p_to`, `p_market`, `p_cursor`| List of POS receipts not yet in `CARDS_MANUAL_CHECK`. |
| `SP_GET_SALES_NOT_ARR_SUM`| **BtnSalesNotArrivedHdr**| `p_from`, `p_to`, `p_market`, `p_cursor`| Summary counts of sales not arrived per branch. |
| `SP_SEARCH_BOOKS_BY_MARKET`| **BtnSerch** | `p_market_id`, `p_cursor` | Grouped book entries for a specific market. |
| `SP_GET_PRINT_BOOK_DATA` | **PrntBook** | `p_market`, `p_no`, `p_date`, `p_enter`, `p_cursor`| Detailed data for printing a specific book/batch. |
| `SP_GET_BY_DATE_MATCH` | **BtnByDate** | `p_to_date`, `p_cursor` | Cumulative report up to a specific date. |
| `SP_AUTO_INJECT_PROCESS` | **Auto Inject Button** | Multiple IN/OUT params | Main automation engine (Multi-step injection). |

## 🛠️ Key Logic: Auto Inject Process (`SP_AUTO_INJECT_PROCESS`)

This procedure replaces the previous multi-step SQL in the controller:
1.  **Truncate**: Clears `MCECARD.AUTOINSERTCARD`.
2.  **Extract**: Pulls unique barcodes from `MARKETSPOS.ARMYCOUPON_POSRECEIPT` between search dates that are NOT in `CARDS_MANUAL_CHECK`.
3.  **Inject**: Inserts valid barcodes into `MCECARD.CARDS_MANUAL_CHECK` by joining with `CHARITY_CARDS`.
4.  **Audit**: Returns counts for:
    -   `p_type1_count`: Coupons with `AC_TYPE = 1`.
    -   `p_type2_log_count`: `AC_TYPE = 2` that have usage records in `ARMYCOUPON_INFO_LOG`.
    -   `p_type2_pos_count`: `AC_TYPE = 2` that don't have log records but were pulled from POS.

## 📖 Parameter Explanation (Common)

-   `p_company_id`: Filter for `CHARITY_COMPANY` ID.
-   `p_market_id`: Filter for specific market ID.
-   `p_batch_no`: Full batch number string.
-   `p_batch_prefix`: First two digits of the batch number (e.g., "24").
-   `p_from_date / p_to_date`: Date range for filtering results.
-   `p_cursor`: Oracle `SYS_REFCURSOR` for returning data sets to the C# application.
