-- ============================================================================
-- ARMYINV.GET_ALL_DOCUMENTS_TOTALS
-- يُرجع صفاً واحداً لكل مستند (بدون فلترة FLAG) مع اسم الشركة والمجاميع لكل مستند.
-- المجاميع محسوبة بنفس منطق ARMYINV.GET_COMMITTEE_REPORT (تقرير مستند الادخال):
--   TOTAL_PURCHASE       = Σ (QUNT × سعر الشراء الإفرادي من الاتفاقية)
--   TOTAL_TAX            = Σ قيمة الضريبة لكل مادة (السعر شامل الضريبة)
--   TOTAL_NET            = Σ (QUNT × PRICE)  ← "الاجمالي" الظاهر في التقرير
--   TOTAL_NET_AFTER_TAX  = Σ الصافي بعد استخراج الضريبة  ← "صافي الفاتورة"
-- تستهلكه شاشة /EntryDocument/DocumentsTotals عبر GetAllDocumentsTotalsAPI.
-- ============================================================================
CREATE OR REPLACE PROCEDURE ARMYINV.GET_ALL_DOCUMENTS_TOTALS (
    p_result OUT SYS_REFCURSOR
)
AS
BEGIN
    OPEN p_result FOR
        SELECT
            ED.DOC_NUM,
            ED.BILL_NUM,
            ED.DOC_DATE,
            ED.FLAG,
            ED.DOC_SUPPLIER_NUM              AS COMP_CODE,
            CO.COMP_NAME,
            NVL(ED.IS_AQABA, 0)              AS IS_AQABA,

            -- 1) اجمالي سعر الشراء = Σ (QUNT × سعر الشراء الإفرادي من الاتفاقية)
            ROUND(SUM(DI.QUNT * NVL(AGI.ITEM_PURCAHSE_PRICE, 0)), 3)        AS TOTAL_PURCHASE,

            -- 2) الضريبة = Σ قيمة الضريبة المحسوبة لكل مادة: (NET/(1+rate))*rate
            ROUND(SUM(
                ( (DI.QUNT * DI.PRICE) / (1 + NVL(IP.ITEM_SALE_TAX,0)/100) )
                * (NVL(IP.ITEM_SALE_TAX,0)/100)
            ), 3)                                                          AS TOTAL_TAX,

            -- 3) الاجمالي (سعر البيع) = Σ (QUNT × PRICE) — المبلغ شامل الضريبة
            ROUND(SUM(DI.QUNT * DI.PRICE), 3)                              AS TOTAL_NET,

            -- 4) صافي الفاتورة = Σ الصافي بعد استخراج الضريبة: NET/(1+rate)
            ROUND(SUM(
                (DI.QUNT * DI.PRICE) / (1 + NVL(IP.ITEM_SALE_TAX,0)/100)
            ), 3)                                                          AS TOTAL_NET_AFTER_TAX,

            -- 5) مجموع الصافي = Σ الصافي المخزّن لكل مادة (TOT_PRICE_PER_ITEM0) — بدون تقريب، كما هو
            SUM(NVL(DI.TOT_PRICE_PER_ITEM0, 0))                            AS TOTAL_ITEM_PRICE0

        FROM ARMYINV.ENTRY_DOCUMENT ED
        JOIN COMMDIV.COMPANIES CO
            ON CO.COMP_CODE = ED.DOC_SUPPLIER_NUM
        JOIN ARMYINV.DOC_ITEMS DI
            ON DI.DOC_NUM1 = ED.DOC_NUM
        LEFT JOIN COMMDIV.ITEMS IT
            ON IT.ITEM_CODE = TO_CHAR(DI.ITEM_NUM)
        -- سعر المادة لجلب نسبة الضريبة؛ نوع السعر حسب علم العقبة للوثيقة
        LEFT JOIN COMMDIV.ITEM_PRICE IP
            ON IP.ITEM_CODE = IT.ITEM_CODE
           AND ( (NVL(ED.IS_AQABA,0) = 1 AND IP.ITEM_PRICE_TYPE = 8)
              OR (NVL(ED.IS_AQABA,0) = 0 AND IP.ITEM_PRICE_TYPE <> 8) )
        -- أحدث معاينة للمادة (لجلب اتفاقيتها AGGNO)
        LEFT JOIN COMMDIV.STORE_CHECK_ITEMS_DTL DTL
            ON DTL.ITEMNO = TO_CHAR(DI.ITEM_NUM)
            AND DTL.SEQ = (
                SELECT MAX(SEQ2.SEQ)
                FROM COMMDIV.STORE_CHECK_ITEMS_DTL SEQ2
                WHERE SEQ2.ITEMNO = TO_CHAR(DI.ITEM_NUM)
            )
        LEFT JOIN COMMDIV.STORE_CHECK_ITEMS_HD H
            ON H.CAPTURENO = DTL.CAPTURENO
        -- سعر الشراء الإفرادي من بند اتفاقية المعاينة + المادة
        LEFT JOIN COMMDIV.AGREEMENT_ITEMS AGI
            ON TO_CHAR(AGI.AGRMNT_NO) = TO_CHAR(H.AGGNO)
           AND AGI.ITEM_CODE = TO_CHAR(DI.ITEM_NUM)
        -- بدون WHERE FLAG = 3 : كل المستندات
        GROUP BY
            ED.DOC_NUM,
            ED.BILL_NUM,
            ED.DOC_DATE,
            ED.FLAG,
            ED.DOC_SUPPLIER_NUM,
            CO.COMP_NAME,
            NVL(ED.IS_AQABA, 0)
        ORDER BY ED.DOC_NUM DESC;
END;
/
