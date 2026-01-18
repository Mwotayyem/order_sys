-- =============================================
-- Author:      System
-- Create date: 2026-01-18
-- Description: استعلام المواد الأكثر مبيعاً من نقاط البيع
-- =============================================
CREATE OR REPLACE PROCEDURE SP_GET_TOP_SELLING_ITEMS (
    P_CURYEAR       IN  NUMBER,
    P_BRANCHNO      IN  NUMBER,
    P_FROM_DATE     IN  VARCHAR2,
    P_TO_DATE       IN  VARCHAR2,
    P_RESULT        OUT SYS_REFCURSOR
)
AS
BEGIN
    OPEN P_RESULT FOR
        SELECT
            DTL.ITEMNO AS ITEMNO,
            MAX(DTL.ITEMSHORTNAME) AS ITEMSHORTNAME,
            MAX(DTL.BARCODE) AS BARCODE,
            SUM(DTL.ITEMQTY) AS TOTALQTYSOLD,
            COUNT(DISTINCT DTL.RECEIPTNO) AS NUMBEROFRECEEIPTS,
            SUM(DTL.TOTAL_PRICE) AS TOTALSALES
        FROM 
            ALL_MCE.TBL_IN_POSRECEIPTDTL DTL
        WHERE 
            DTL.CURYEAR = P_CURYEAR
            AND DTL.BRANCHNO = P_BRANCHNO
            AND TRUNC(DTL.CREATED_DATE) BETWEEN TO_DATE(P_FROM_DATE, 'DD/MM/YYYY') 
                                            AND TO_DATE(P_TO_DATE, 'DD/MM/YYYY')
            AND EXISTS (
                SELECT 1 
                FROM ALL_MCE.TBL_IN_POSRECEIPT REC
                WHERE REC.CURYEAR = DTL.CURYEAR
                  AND REC.BRANCHNO = DTL.BRANCHNO
                  AND REC.RECEIPTNO = DTL.RECEIPTNO
                  AND REC.RECEIPTTYPE = 1
            )
        GROUP BY 
            DTL.ITEMNO
        HAVING SUM(DTL.ITEMQTY) > 0
        ORDER BY 
            SUM(DTL.ITEMQTY) DESC
        FETCH FIRST 100 ROWS ONLY;
END SP_GET_TOP_SELLING_ITEMS;
/
