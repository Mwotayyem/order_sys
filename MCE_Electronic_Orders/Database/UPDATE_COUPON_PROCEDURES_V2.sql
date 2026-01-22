-- 1. GetCouponInfo
CREATE OR REPLACE PROCEDURE MCECARD.GetCouponInfo (
    P_BARCODE IN VARCHAR2,
    P_CURSOR OUT SYS_REFCURSOR
) AS
BEGIN
    OPEN P_CURSOR FOR
        SELECT 
            A.CH_BARCODE AS "باركود الكوبون",
            MCECARD.GetComDesc(A.CH_COMPANY) AS "الشركة",
            A.CH_BATCH_NO AS "رقم الدفعة",
            A.CH_SERIAL AS "الرقم التسلسلي",
            TO_NUMBER(A.CH_AMOUNT) AS "قيمة الكوبون الأصلية",
            DECODE(B.AC_ISACTIVE, 1, 'فعّال', 'غير فعّال') AS "حالة الكوبون",
            CASE 
                WHEN B.AC_TYPE = 2 THEN 'متعدد' 
                WHEN B.AC_TYPE = 1 THEN 'كوبون لمرة واحدة' 
                ELSE '' 
            END AS "نوع الكوبون",
            C.CURDATETIME AS "تاريخ العملية",
            C.RECEIPTNO AS "رقم الفاتورة",
            C.POSNO AS "رقم النقطة",
            NVL(C.PAYVALUECHECK, 0) AS "المبلغ المستخدم من الكوبون",
            TO_NUMBER(B.AC_BALANCE) AS "الرصيد المتبقي",
            CASE 
                WHEN C.PAYVALUECHECKNUMBER IS NOT NULL THEN 'كوبون'
                ELSE 'كاش'
            END AS "نوع الدفع"
        FROM MCECARD.CHARITY_CARDS A
        LEFT JOIN MARKETSPOS.ARMYCOUPON_INFO B
            ON B.AC_ID = A.CH_BARCODE
        LEFT JOIN MARKETSPOS.ARMYCOUPON_POSRECEIPT C
            ON C.PAYVALUECHECKNUMBER = A.CH_BARCODE
        WHERE A.CH_BARCODE = P_BARCODE
        ORDER BY C.CURDATETIME ASC;
END;
/

-- 2. GetCouponInfoBySerial
CREATE OR REPLACE PROCEDURE MCECARD.GetCouponInfoBySerial (
    P_SERIAL IN VARCHAR2,
    P_BATCHNO IN VARCHAR2,
    P_COMPANY IN VARCHAR2,
    P_CURSOR OUT SYS_REFCURSOR
) AS
BEGIN
    OPEN P_CURSOR FOR
        SELECT 
            A.CH_BARCODE AS "باركود الكوبون",
            MCECARD.GetComDesc(A.CH_COMPANY) AS "الشركة",
            A.CH_BATCH_NO AS "رقم الدفعة",
            A.CH_SERIAL AS "الرقم التسلسلي",
            TO_NUMBER(A.CH_AMOUNT) AS "قيمة الكوبون الأصلية",
            DECODE(B.AC_ISACTIVE, 1, 'فعّال', 'غير فعّال') AS "حالة الكوبون",
            CASE 
                WHEN B.AC_TYPE = 2 THEN 'متعدد' 
                WHEN B.AC_TYPE = 1 THEN 'كوبون لمرة واحدة' 
                ELSE '' 
            END AS "نوع الكوبون",
            DECODE(B.AC_CHKINMARKET, 1, 'غير مباع', 'مباع') AS "حالة البيع",
            DECODE(B.AC_CHKINMARKET, 1, '', MARKETSDATA.GetMarketDesc(C.BRANCHNO)) AS "السوق",
            TO_CHAR(C.CURDATETIME, 'DD/MM/YYYY') AS "التاريخ",
            C.RECEIPTNO AS "رقم الفاتورة",
            C.POSNO AS "رقم النقطة",
            NVL(C.PAYVALUECHECK, 0) AS "المبلغ المستخدم من الكوبون",
            TO_NUMBER(B.AC_BALANCE) AS "الرصيد المتبقي",
            CASE 
                WHEN C.PAYVALUECHECKNUMBER IS NOT NULL THEN 'كوبون'
                ELSE 'كاش'
            END AS "نوع الدفع"
        FROM MCECARD.CHARITY_CARDS A 
        LEFT JOIN MARKETSPOS.ARMYCOUPON_INFO B 
            ON B.AC_ID = A.CH_BARCODE
        LEFT JOIN MARKETSPOS.ARMYCOUPON_POSRECEIPT C 
            ON C.PAYVALUECHECKNUMBER = A.CH_BARCODE
        WHERE LTRIM(A.CH_COMPANY, '0') = P_COMPANY
          AND (A.CH_BATCH_NO = P_BATCHNO OR P_BATCHNO IS NULL)
          AND (P_SERIAL IS NULL OR A.CH_SERIAL = P_SERIAL)
        ORDER BY C.CURDATETIME ASC;
END;
/
