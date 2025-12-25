/*
==================================================================================
STORED PROCEDURES DEFINITIONS (Run these in your Oracle Database)
==================================================================================

-- 1. GetCouponInfo
CREATE OR REPLACE PROCEDURE GetCouponInfo (
    P_BARCODE IN VARCHAR2,
    P_CURSOR OUT SYS_REFCURSOR
) AS
BEGIN
    OPEN P_CURSOR FOR
        SELECT 
            MCECARD.GetComDesc(CH_COMPANY) AS "الشركة",
            CH_BATCH_NO AS "رقم الدفعة",
            To_number(CH_AMOUNT) AS "قيمة الكوبون",
            DECODE(AC_ISACTIVE, 1, 'فعـال', 'غير فعـال') AS "حالة الكوبون",
            DECODE(AC_CHKINMARKET, 1, 'غير مبـاع', 'مبـاع') AS "حالة البيع",
            DECODE(AC_CHKINMARKET, 1, '', MARKETSDATA.GetMarketDesc(C.BRANCHNO)) AS "السوق",
            TO_CHAR(TO_DATE(C.CURDATETIME, 'DD/MM/YYYY'), 'DD/MM/YYYY') AS "التاريخ",
            C.RECEIPTNO AS "رقم الفاتورة",
            C.POSNO AS "رقم النقطة"
        FROM MCECARD.CHARITY_CARDS A 
        INNER JOIN MARKETSPOS.ARMYCOUPON_INFO B ON B.AC_ID = A.CH_BARCODE
        LEFT JOIN MARKETSPOS.ARMYCOUPON_POSRECEIPT C ON C.PAYVALUECHECKNUMBER = A.CH_BARCODE
        WHERE CH_BARCODE = P_BARCODE;
END;
/

-- 2. GetCouponInfoBySerial
CREATE OR REPLACE PROCEDURE GetCouponInfoBySerial (
    P_SERIAL IN VARCHAR2,
    P_BATCHNO IN VARCHAR2,
    P_COMPANY IN VARCHAR2,
    P_CURSOR OUT SYS_REFCURSOR
) AS
BEGIN
    OPEN P_CURSOR FOR
        SELECT 
            MCECARD.GetComDesc(CH_COMPANY) AS "الشركة",
            CH_BATCH_NO AS "رقم الدفعة",
            CH_SERIAL AS "الرقم التسلسلي",
            To_number(CH_AMOUNT) AS "قيمة الكوبون",
            DECODE(AC_ISACTIVE, 1, 'فعـال', 'غير فعـال') AS "حالة الكوبون",
            DECODE(AC_CHKINMARKET, 1, 'غير مبـاع', 'مبـاع') AS "حالة البيع",
            DECODE(AC_CHKINMARKET, 1, '', MARKETSDATA.GetMarketDesc(C.BRANCHNO)) AS "السوق",
            TO_CHAR(TO_DATE(C.CURDATETIME, 'DD/MM/YYYY'), 'DD/MM/YYYY') AS "التاريخ",
            C.RECEIPTNO AS "رقم الفاتورة",
            C.POSNO AS "رقم النقطة",
            CH_BARCODE AS "الباركود"
        FROM MCECARD.CHARITY_CARDS A 
        INNER JOIN MARKETSPOS.ARMYCOUPON_INFO B ON B.AC_ID = A.CH_BARCODE
        LEFT JOIN MARKETSPOS.ARMYCOUPON_POSRECEIPT C ON C.PAYVALUECHECKNUMBER = A.CH_BARCODE
        WHERE CH_COMPANY = P_COMPANY
          AND (CH_BATCH_NO = P_BATCHNO OR P_BATCHNO IS NULL)
          AND (P_SERIAL IS NULL OR CH_SERIAL = P_SERIAL);
END;
/
==================================================================================
*/
