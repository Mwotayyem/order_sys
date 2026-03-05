-- Oracle 11g Standalone Stored Procedures for Charity Card Management
-- Based on original C# Controller Logic (not VB code.txt)
-- Execute these in the MCECARD schema.

--------------------------------------------------------
-- 1. SP_GET_ALL_COMPANIES
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_ALL_COMPANIES (
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT CH_COM_ID, CH_COM_DESC FROM MCECARD.CHARITY_COMPANY ORDER BY CH_COM_DESC;
END;
/

--------------------------------------------------------
-- 2. SP_GET_ALL_MARKETS
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_ALL_MARKETS (
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT MARKETID, MARKETDESC FROM MCEPOS.MARKETS ORDER BY MARKETDESC;
END;
/

--------------------------------------------------------
-- 3. SP_GET_ALL_CARDS_REPORT
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_ALL_CARDS_REPORT (
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT ch.CH_COMPANY,
           MCECARD.GetComDesc (ch.CH_COMPANY) AS ComID,
           COUNT (CASE WHEN ai.AC_TYPE = 1 THEN ch.CH_SERIAL END)
           + COUNT (CASE WHEN ai.AC_TYPE = 2 THEN ch.CH_SERIAL END) AS CountOut,
           SUM (CASE WHEN ai.AC_TYPE = 1 THEN TO_NUMBER(ch.CH_AMOUNT) ELSE 0 END)
           + SUM (CASE WHEN ai.AC_TYPE = 2 THEN TO_NUMBER(ch.CH_AMOUNT) ELSE 0 END) AS SumOut,
           COUNT (DISTINCT CASE WHEN ai.AC_TYPE = 1 THEN cm.CA_SERIAL END)
           + COUNT (DISTINCT CASE WHEN ai.AC_TYPE = 2 THEN cm.CA_BARCODE END) AS CountIn,
           SUM (CASE WHEN ai.AC_TYPE = 1 THEN cm.CA_AMOUNT ELSE 0 END)
           + SUM (CASE WHEN ai.AC_TYPE = 2 THEN cm.CA_AMOUNT ELSE 0 END) AS SumIn
    FROM MCECARD.CHARITY_CARDS ch
    LEFT JOIN (
        SELECT CA_BARCODE,
               MAX (CA_SERIAL) AS CA_SERIAL,
               SUM (CA_AMOUNT) AS CA_AMOUNT
        FROM MCECARD.CARDS_MANUAL_CHECK
        GROUP BY CA_BARCODE
    ) cm ON cm.CA_BARCODE = ch.CH_BARCODE
    LEFT JOIN (
        SELECT AC_ID, MAX (AC_TYPE) AS AC_TYPE
        FROM MARKETSPOS.ARMYCOUPON_INFO
        GROUP BY AC_ID
    ) ai ON ai.AC_ID = ch.CH_BARCODE
    GROUP BY ch.CH_COMPANY, MCECARD.GetComDesc (ch.CH_COMPANY)
    ORDER BY ch.CH_COMPANY;
END;
/

--------------------------------------------------------
-- 4. SP_GET_CARDS_BY_BATCH
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_CARDS_BY_BATCH (
    p_company_id IN NUMBER,
    p_zero_in IN NUMBER, -- 1 for True, 0 for False
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    IF p_zero_in = 1 THEN
        OPEN p_cursor FOR
        SELECT ch.CH_COMPANY AS CompanyId,
               MCECARD.GetComDesc(ch.CH_COMPANY) AS CompanyName,
               ch.CH_BATCH_NO AS BatchNo,
               COUNT(DISTINCT ch.CH_SERIAL) AS CountOut,
               SUM(DISTINCT TO_NUMBER(ch.CH_AMOUNT)) AS SumOut,
               NVL(SUM(cm.CountIn), 0) AS CountIn,
               NVL(SUM(cm.SumIn), 0) AS SumIn
        FROM MCECARD.CHARITY_CARDS ch
        LEFT JOIN (
            SELECT CA_BARCODE, COUNT(DISTINCT CA_SERIAL) AS CountIn, SUM(CA_AMOUNT) AS SumIn
            FROM MCECARD.CARDS_MANUAL_CHECK
            GROUP BY CA_BARCODE
        ) cm ON cm.CA_BARCODE = ch.CH_BARCODE
        WHERE (p_company_id IS NULL OR ch.CH_COMPANY = p_company_id)
        GROUP BY ch.CH_COMPANY, MCECARD.GetComDesc(ch.CH_COMPANY), ch.CH_BATCH_NO
        HAVING NVL(SUM(cm.CountIn), 0) = 0
        ORDER BY ch.CH_COMPANY, ch.CH_BATCH_NO;
    ELSE
        OPEN p_cursor FOR
        SELECT ch.CH_COMPANY AS CompanyId,
               MCECARD.GetComDesc(ch.CH_COMPANY) AS CompanyName,
               ch.CH_BATCH_NO AS BatchNo,
               COUNT(DISTINCT ch.CH_SERIAL) AS CountOut,
               SUM(DISTINCT TO_NUMBER(ch.CH_AMOUNT)) AS SumOut,
               NVL(SUM(cm.CountIn), 0) AS CountIn,
               NVL(SUM(cm.SumIn), 0) AS SumIn
        FROM MCECARD.CHARITY_CARDS ch
        LEFT JOIN (
            SELECT CA_BARCODE, COUNT(DISTINCT CA_SERIAL) AS CountIn, SUM(CA_AMOUNT) AS SumIn
            FROM MCECARD.CARDS_MANUAL_CHECK
            GROUP BY CA_BARCODE
        ) cm ON cm.CA_BARCODE = ch.CH_BARCODE
        WHERE (p_company_id IS NULL OR ch.CH_COMPANY = p_company_id)
        GROUP BY ch.CH_COMPANY, MCECARD.GetComDesc(ch.CH_COMPANY), ch.CH_BATCH_NO
        ORDER BY ch.CH_COMPANY, ch.CH_BATCH_NO;
    END IF;
END;
/

--------------------------------------------------------
-- 5. SP_GET_CARDS_BY_BATCH_AMT
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_CARDS_BY_BATCH_AMT (
    p_company_id IN NUMBER,
    p_batch_prefix IN VARCHAR2,
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT ch.CH_COMPANY AS CompanyId,
           MCECARD.GetComDesc(ch.CH_COMPANY) AS CompanyName,
           COUNT(DISTINCT ch.CH_SERIAL) AS CountOut,
           SUM(NVL(TO_NUMBER(ch.CH_AMOUNT), 0)) AS SumOut,
           NVL(SUM(cm.CountIn), 0) AS CountIn,
           NVL(SUM(cm.SumIn), 0) AS SumIn,
           ch.CH_BATCH_NO AS BatchNo
    FROM MCECARD.CHARITY_CARDS ch
    LEFT JOIN (
        SELECT CA_BARCODE,
               COUNT(DISTINCT CA_SERIAL) AS CountIn,
               SUM(NVL(CA_AMOUNT, 0)) AS SumIn
        FROM MCECARD.CARDS_MANUAL_CHECK
        GROUP BY CA_BARCODE
    ) cm ON cm.CA_BARCODE = ch.CH_BARCODE
    WHERE (p_company_id IS NULL OR ch.CH_COMPANY = p_company_id)
      AND (p_batch_prefix IS NULL OR SUBSTR(ch.CH_BATCH_NO, 1, 2) = p_batch_prefix)
    GROUP BY ch.CH_COMPANY, MCECARD.GetComDesc(ch.CH_COMPANY), ch.CH_BATCH_NO
    ORDER BY ch.CH_COMPANY, ch.CH_BATCH_NO;
END;
/

--------------------------------------------------------
-- 6. SP_GET_NOT_IN_CARD_DETAIL
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_NOT_IN_CARD_DETAIL (
    p_company_id IN NUMBER,
    p_batch_no IN VARCHAR2,
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT MCECARD.GetComDesc(C.CH_COMPANY) AS CompanyName,
           C.CH_BATCH_NO AS BatchNo,
           C.CH_SERIAL AS Serial,
           TO_NUMBER(C.CH_AMOUNT) AS Amount,
           CASE 
               WHEN NVL(AI.AC_TYPE, 1) = 1 THEN TO_NUMBER(C.CH_AMOUNT)
               WHEN AI.AC_TYPE = 2 THEN 
                   TO_NUMBER(C.CH_AMOUNT) - NVL((
                       SELECT SUM(TO_NUMBER(CA_AMOUNT))
                       FROM MCECARD.CARDS_MANUAL_CHECK CMC2
                       WHERE CMC2.CA_BARCODE = C.CH_BARCODE
                   ), 0)
           END AS RemainingAmount
    FROM MCECARD.CHARITY_CARDS C
    LEFT OUTER JOIN MARKETSPOS.ARMYCOUPON_INFO AI ON AI.AC_ID = C.CH_BARCODE
    WHERE C.CH_COMPANY = p_company_id
      AND (p_batch_no IS NULL OR C.CH_BATCH_NO = p_batch_no)
      AND (
          (NVL(AI.AC_TYPE, 1) = 1 AND NOT EXISTS (
              SELECT 1 FROM MCECARD.CARDS_MANUAL_CHECK CMC
              WHERE CMC.CA_BARCODE = C.CH_BARCODE
          ))
          OR
          (AI.AC_TYPE = 2 AND AI.AC_CHKINMCEHQ = 1)
      )
    ORDER BY C.CH_BATCH_NO, C.CH_SERIAL;
END;
/

--------------------------------------------------------
-- 7. SP_GET_NOT_IN_CARD_SUMMARY
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_NOT_IN_CARD_SUMMARY (
    p_company_id IN NUMBER,
    p_batch_no IN VARCHAR2,
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT CompanyName, BatchNo, "Count", Amount, SumAmount, CouponType FROM (
        SELECT 
            MCECARD.GetComDesc(CH_COMPANY) AS CompanyName,
            CH_BATCH_NO AS BatchNo,
            COUNT(CH_SERIAL) AS "Count",
            SUM(TO_NUMBER(CH_AMOUNT)) AS Amount,
            SUM(TO_NUMBER(CH_AMOUNT)) AS SumAmount,
            1 AS CouponType
        FROM MCECARD.CHARITY_CARDS C
        LEFT OUTER JOIN MCECARD.CARDS_MANUAL_CHECK ON MCECARD.CARDS_MANUAL_CHECK.CA_BARCODE = C.CH_BARCODE
        WHERE MCECARD.CARDS_MANUAL_CHECK.CA_BARCODE IS NULL 
          AND CH_COMPANY = p_company_id
          AND (p_batch_no IS NULL OR CH_BATCH_NO = p_batch_no)
        GROUP BY CH_COMPANY, CH_BATCH_NO
        UNION ALL
        SELECT 
            MCECARD.GetComDesc(C.CH_COMPANY) AS CompanyName,
            C.CH_BATCH_NO AS BatchNo,
            COUNT(DISTINCT C.CH_BARCODE) AS "Count",
            (SELECT SUM(TO_NUMBER(CH_AMOUNT)) 
             FROM MCECARD.CHARITY_CARDS CC
             WHERE CC.CH_COMPANY = C.CH_COMPANY 
               AND CC.CH_BATCH_NO = C.CH_BATCH_NO
               AND EXISTS (
                   SELECT 1 FROM MCECARD.CARDS_MANUAL_CHECK CMC2 
                   WHERE CMC2.CA_BARCODE = CC.CH_BARCODE
               )
               AND EXISTS (
                   SELECT 1 FROM MARKETSPOS.ARMYCOUPON_INFO ACI2 
                   WHERE ACI2.AC_ID = CC.CH_BARCODE 
                     AND ACI2.AC_CHKINMCEHQ = 1
               )
            ) AS Amount,
            SUM(TO_NUMBER(CMC.CA_AMOUNT)) AS SumAmount,
            2 AS CouponType
        FROM MCECARD.CHARITY_CARDS C
        INNER JOIN MCECARD.CARDS_MANUAL_CHECK CMC ON CMC.CA_BARCODE = C.CH_BARCODE
        INNER JOIN MARKETSPOS.ARMYCOUPON_INFO ACI ON ACI.AC_ID = C.CH_BARCODE
        WHERE C.CH_COMPANY = p_company_id
          AND ACI.AC_CHKINMCEHQ = 1
          AND (p_batch_no IS NULL OR C.CH_BATCH_NO = p_batch_no)
        GROUP BY C.CH_COMPANY, C.CH_BATCH_NO
    ) ORDER BY BatchNo, CouponType;
END;
/

--------------------------------------------------------
-- 8. SP_GET_SUM_BY_BATCH_NO
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_SUM_BY_BATCH_NO (
    p_batch_prefix IN VARCHAR2,
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT 
        CH_COMPANY AS CompanyId,
        MCECARD.GetComDesc(CH_COMPANY) AS CompanyName,
        COUNT(CH_SERIAL) AS CountOut,
        NVL(SUM(TO_NUMBER(CH_AMOUNT)), 0) AS SumOut,
        COUNT(CA_SERIAL) AS CountIn,
        NVL(SUM(CA_AMOUNT), 0) AS SumIn
    FROM MCECARD.CHARITY_CARDS
    LEFT JOIN MCECARD.CARDS_MANUAL_CHECK ON MCECARD.CARDS_MANUAL_CHECK.CA_BARCODE = MCECARD.CHARITY_CARDS.CH_BARCODE
    WHERE SUBSTR(CH_BATCH_NO, 1, 2) = p_batch_prefix
    GROUP BY CH_COMPANY, MCECARD.GetComDesc(CH_COMPANY)
    ORDER BY CH_COMPANY;
END;
/

--------------------------------------------------------
-- 9. SP_GET_BETWEEN_DATES
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_BETWEEN_DATES (
    p_from_date IN DATE,
    p_to_date IN DATE,
    p_company_id IN NUMBER,
    p_batch_no IN VARCHAR2,
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT 
        CA_COMPANY AS CompanyId,
        MCECARD.GetComDesc(CA_COMPANY) AS CompanyName,
        CH_BATCH_NO AS BatchNo,
        SUBSTR(CA_BARCODE, 15, 3) AS BarcodeSubstring,
        SUM(CA_AMOUNT) AS TotalAmount,
        CA_MARKET_ID AS MarketId,
        MARKETSDATA.GetMarketDesc(CA_MARKET_ID) AS MarketName,
        CA_BOOK_NO AS BookNo,
        CA_BOOK_DATE AS BookDate,
        CA_ENTER_DATE AS EnterDate,
        SUM(TO_NUMBER(C.CH_AMOUNT)) AS CouponAmount
    FROM MCECARD.CARDS_MANUAL_CHECK
    INNER JOIN MCECARD.CHARITY_CARDS C ON C.CH_BARCODE = MCECARD.CARDS_MANUAL_CHECK.CA_BARCODE
    WHERE CA_ENTER_DATE BETWEEN p_from_date AND p_to_date
      AND (p_company_id IS NULL OR CA_COMPANY = p_company_id)
      AND (p_batch_no IS NULL OR CH_BATCH_NO = p_batch_no)
    GROUP BY CA_COMPANY, CH_BATCH_NO, CA_MARKET_ID, CA_BOOK_NO, CA_BOOK_DATE, CA_ENTER_DATE, SUBSTR(CA_BARCODE, 15, 3)
    ORDER BY CA_COMPANY, CH_BATCH_NO, CA_MARKET_ID;
END;
/

--------------------------------------------------------
-- 10. SP_GET_MARKETS_BETWEEN_DATES
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_MARKETS_BETWEEN_DATES (
    p_from_date IN DATE,
    p_to_date IN DATE,
    p_market_id IN NUMBER,
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT 
        CA_MARKET_ID,
        MCEPOS.GetAccCode(CA_MARKET_ID) AS AccNo,
        MARKETSDATA.GetMarketDesc(CA_MARKET_ID) AS MName,
        SUM(CA_AMOUNT) AS Total
    FROM MCECARD.CARDS_MANUAL_CHECK 
    WHERE CA_ENTER_DATE BETWEEN p_from_date AND p_to_date
      AND (p_market_id IS NULL OR CA_MARKET_ID = p_market_id)
    GROUP BY CA_MARKET_ID 
    ORDER BY 2;
END;
/

--------------------------------------------------------
-- 11. SP_GET_SALES_NOT_ARR_DTL
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_SALES_NOT_ARR_DTL (
    p_from_date IN DATE,
    p_to_date IN DATE,
    p_market_id IN NUMBER,
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT 
        MCEPOS.GetMarketIdByStoreID(Decode(BRANCHNO,2,216,3,202,4,100,7,225,8,132,BRANCHNO)) MarketID,
        MCEPOS.GetMarketDescStore(Decode(BRANCHNO,2,216,3,202,4,100,7,225,8,132,BRANCHNO)) MarketName,
        CASHIERNO,
        CASHIERNAME,
        POSNO,
        RECEIPTNO,
        to_char(CURDATETIME,'dd/MM/yyyy') SlipDate,
        Substr(PAYVALUECHECKNUMBER,18,3) CoNo,
        MCECARD.GetComDesc(Substr(PAYVALUECHECKNUMBER,18,3)) As Company,
        PAYVALUECHECKNUMBER,
        Substr(PAYVALUECHECKNUMBER,9,6) As AcNo,
        To_Number(Substr(PAYVALUECHECKNUMBER,15,3)) As Amnt 
    FROM MARKETSPOS.ARMYCOUPON_POSRECEIPT 
    WHERE CURDATETIME BETWEEN p_from_date AND p_to_date
      AND RECEIPTTYPE = 1
      AND PAYVALUECHECKNUMBER NOT IN (SELECT CA_BARCODE FROM MCECARD.CARDS_MANUAL_CHECK)
      AND (p_market_id IS NULL OR Decode(BRANCHNO,2,216,3,202,4,100,7,225,8,132,BRANCHNO) = p_market_id)
    ORDER BY 6, 5, 8;
END;
/

--------------------------------------------------------
-- 12. SP_GET_SALES_NOT_ARR_SUM
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_SALES_NOT_ARR_SUM (
    p_from_date IN DATE,
    p_to_date IN DATE,
    p_market_id IN NUMBER,
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT 
        BRANCHNO,
        MCEPOS.GetMarketDescStore(Decode(BRANCHNO,2,216,3,202,4,100,7,225,8,132,BRANCHNO)) MarketName,
        Count(PAYVALUECHECKNUMBER) Cnt,
        Sum(to_number(Substr(PAYVALUECHECKNUMBER,15,3))) Total 
    FROM MARKETSPOS.ARMYCOUPON_POSRECEIPT 
    WHERE CURDATETIME BETWEEN p_from_date AND p_to_date
      AND PAYVALUECHECKNUMBER NOT IN (SELECT CA_BARCODE FROM MCECARD.CARDS_MANUAL_CHECK)
      AND RECEIPTTYPE = 1  
      AND (p_market_id IS NULL OR Decode(BRANCHNO,2,216,3,202,4,100,7,225,8,132,BRANCHNO) = p_market_id)
    GROUP BY BRANCHNO 
    ORDER BY 3 DESC;
END;
/

--------------------------------------------------------
-- 13. SP_SEARCH_BOOKS_BY_MARKET
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_SEARCH_BOOKS_BY_MARKET (
    p_market_id IN NUMBER,
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT CA_MARKET_ID, 
           MARKETSDATA.GetMarketDesc(CA_MARKET_ID) AS MarketName,
           CA_BOOK_NO, CA_BOOK_DATE, CA_ENTER_DATE, 
           Count(CA_SERIAL) Cnt, Sum(CA_AMOUNT) Amnt
    FROM MCECARD.CARDS_MANUAL_CHECK 
    WHERE CA_MARKET_ID = p_market_id 
    GROUP BY CA_BOOK_NO, CA_BOOK_DATE, CA_ENTER_DATE, CA_MARKET_ID 
    ORDER BY CA_ENTER_DATE Desc;
END;
/

--------------------------------------------------------
-- 14. SP_GET_PRINT_BOOK_DATA
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_PRINT_BOOK_DATA (
    p_market_id IN NUMBER,
    p_book_no IN VARCHAR2,
    p_book_date IN DATE,
    p_enter_date IN DATE,
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT CA_MARKET_ID, MARKETDESC, CA_AMOUNT, count(CA_AMOUNT) AS AmntCount, 
           (CA_AMOUNT * count(CA_AMOUNT)) AS Tot, 
           CA_BOOK_NO, CA_BOOK_DATE, CA_COMPANY, 
           MCECARD.GetComDesc(CA_COMPANY) AS CompanyName, 
           CH_BATCH_NO 
    FROM MCECARD.CARDS_MANUAL_CHECK 
    INNER JOIN MCEPOS.MARKETS ON MCEPOS.MARKETS.MARKETID = MCECARD.CARDS_MANUAL_CHECK.CA_MARKET_ID
    INNER JOIN MCECARD.CHARITY_CARDS ON MCECARD.CHARITY_CARDS.CH_BARCODE = MCECARD.CARDS_MANUAL_CHECK.CA_BARCODE
    WHERE CA_MARKET_ID = p_market_id
      AND CA_ENTER_DATE = p_enter_date
      AND CA_BOOK_NO = p_book_no
      AND CA_BOOK_DATE = p_book_date
    GROUP BY CA_MARKET_ID, MARKETDESC, CA_AMOUNT, CA_BOOK_NO, CA_BOOK_DATE, CA_COMPANY, CH_BATCH_NO 
    ORDER BY CA_COMPANY, CA_AMOUNT, CH_BATCH_NO;
END;
/

--------------------------------------------------------
-- 15. SP_GET_BY_DATE_MATCH
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_GET_BY_DATE_MATCH (
    p_to_date IN DATE,
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT
        C.CH_COMPANY                         AS COMID,
        MCECARD.GetComDesc(C.CH_COMPANY)     AS COMNAME,
        C.CH_BATCH_NO                        AS BATCH_NO,
        COUNT(C.CH_SERIAL)                   AS COUNTOUT,
        SUM(NVL(TO_NUMBER(C.CH_AMOUNT),0))  AS SUMOUT,
        NVL(I.COUNTIN, 0)                    AS COUNTIN,
        NVL(I.SUMIN,   0)                    AS SUMIN
    FROM MCECARD.CHARITY_CARDS C
    LEFT JOIN (
        SELECT
            M.CA_COMPANY,
            CC.CH_BATCH_NO,
            COUNT(M.CA_SERIAL) AS COUNTIN,
            SUM(M.CA_AMOUNT)   AS SUMIN
        FROM MCECARD.CARDS_MANUAL_CHECK M
        INNER JOIN MCECARD.CHARITY_CARDS CC ON CC.CH_BARCODE = M.CA_BARCODE
        WHERE M.CA_ENTER_DATE <= p_to_date
        GROUP BY M.CA_COMPANY, CC.CH_BATCH_NO
    ) I ON I.CA_COMPANY = C.CH_COMPANY AND I.CH_BATCH_NO = C.CH_BATCH_NO
    GROUP BY C.CH_COMPANY, C.CH_BATCH_NO, I.COUNTIN, I.SUMIN
    ORDER BY C.CH_COMPANY, C.CH_BATCH_NO;
END;
/

--------------------------------------------------------
-- 16. PRO_COUPON_TRAN
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.PRO_COUPON_TRAN (
    p_enter_date IN DATE,
    p_book_no IN VARCHAR2,
    p_book_date IN DATE,
    p_search_from_date IN DATE,
    p_search_to_date IN DATE,
    p_type1_count OUT NUMBER,
    p_type2_log_count OUT NUMBER,
    p_type2_pos_count OUT NUMBER
) AS 
BEGIN
    -- 1. Truncate temp table
    EXECUTE IMMEDIATE 'TRUNCATE TABLE MCECARD.AUTOINSERTCARD';
    
    -- 2. Insert into temp table from POS receipts
    INSERT INTO MCECARD.AUTOINSERTCARD (CA_BARCODE, CA_AMOUNT, CA_MARKET_ID, CA_BOOK_NO, CA_BOOK_DATE, CA_ENTER_DATE)
    SELECT DISTINCT 
        PAYVALUECHECKNUMBER, 
        TO_NUMBER(SUBSTR(PAYVALUECHECKNUMBER, 15, 3)), 
        MCEPOS.GetMarketIdByStoreID(DECODE(BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, BRANCHNO)), 
        p_book_no, 
        p_book_date, 
        p_enter_date
    FROM MARKETSPOS.ARMYCOUPON_POSRECEIPT 
    WHERE CURDATETIME BETWEEN p_search_from_date AND p_search_to_date
      AND RECEIPTTYPE = 1 
      AND PAYVALUECHECKNUMBER NOT IN (SELECT CA_BARCODE FROM MCECARD.CARDS_MANUAL_CHECK);

    -- 3. Insert into CARDS_MANUAL_CHECK from temp table (Auto-Join logic)
    INSERT INTO MCECARD.CARDS_MANUAL_CHECK (CA_BARCODE, CA_AMOUNT, CA_MARKET_ID, CA_BOOK_NO, CA_BOOK_DATE, CA_ENTER_DATE, CA_SERIAL, CA_COMPANY)
    SELECT 
        A.CA_BARCODE, 
        A.CA_AMOUNT, 
        A.CA_MARKET_ID, 
        A.CA_BOOK_NO, 
        A.CA_BOOK_DATE, 
        A.CA_ENTER_DATE, 
        C.CH_SERIAL, 
        C.CH_COMPANY
    FROM MCECARD.AUTOINSERTCARD A
    INNER JOIN MCECARD.CHARITY_CARDS C ON C.CH_BARCODE = A.CA_BARCODE;

    -- 4. Calculate counts for report
    -- Type 1 Count
    SELECT COUNT(*) INTO p_type1_count
    FROM MCECARD.AUTOINSERTCARD A
    JOIN MARKETSPOS.ARMYCOUPON_INFO INFO ON INFO.AC_ID = A.CA_BARCODE
    WHERE INFO.AC_TYPE = 1;

    -- Type 2 Log Count
    SELECT COUNT(DISTINCT A.CA_BARCODE) INTO p_type2_log_count
    FROM MCECARD.AUTOINSERTCARD A
    JOIN MARKETSPOS.ARMYCOUPON_INFO INFO ON INFO.AC_ID = A.CA_BARCODE
    WHERE INFO.AC_TYPE = 2
      AND EXISTS (
          SELECT 1 FROM MARKETSPOS.ARMYCOUPON_INFO_LOG L
          WHERE COALESCE(L.new_ac_id, L.old_ac_id) = A.CA_BARCODE
            AND NVL(L.old_ac_balance, 0) > NVL(L.new_ac_balance, 0)
      );

    -- Type 2 POS Count
    SELECT COUNT(DISTINCT A.CA_BARCODE) INTO p_type2_pos_count
    FROM MCECARD.AUTOINSERTCARD A
    JOIN MARKETSPOS.ARMYCOUPON_INFO INFO ON INFO.AC_ID = A.CA_BARCODE
    WHERE INFO.AC_TYPE = 2
      AND NOT EXISTS (
          SELECT 1 FROM MARKETSPOS.ARMYCOUPON_INFO_LOG L
          WHERE COALESCE(L.new_ac_id, L.old_ac_id) = A.CA_BARCODE
            AND NVL(L.old_ac_balance, 0) > NVL(L.new_ac_balance, 0)
      );

    COMMIT;
END;
/

--------------------------------------------------------
-- 19. GetCouponInfo (Summary for single barcode)
--------------------------------------------------------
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
            DECODE(B.AC_CHKINMARKET, 1, 'غير مباع', 'مباع') AS "حالة البيع",
            null AS "السوق",
            null AS "التاريخ",
            null AS "رقم الفاتورة",
            null AS "رقم النقطة",
            null AS "المبلغ المستخدم من الكوبون",
            TO_NUMBER(B.AC_BALANCE) AS "الرصيد المتبقي",
            CASE 
                WHEN B.AC_TYPE = 1 THEN 'لمره واحده'
                ELSE 'متعدد'
            END AS "نوع الدفع"
        FROM MCECARD.CHARITY_CARDS A 
        LEFT JOIN MARKETSPOS.ARMYCOUPON_INFO B 
            ON B.AC_ID = A.CH_BARCODE
        WHERE A.CH_BARCODE = P_BARCODE;
END;
/

--------------------------------------------------------
-- 20. GetCouponInfoBySerial (Summary for Search)
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.GetCouponInfoBySerial (
    P_SERIAL IN VARCHAR2,
    P_BATCHNO IN VARCHAR2,
    P_COMPANY IN VARCHAR2,
    P_CURSOR OUT SYS_REFCURSOR
) AS
BEGIN
    OPEN P_CURSOR FOR
        SELECT DISTINCT
            A.CH_BARCODE AS "باركود الكوبون",
            MCECARD.GetComDesc(A.CH_COMPANY) AS "الشركة",
            A.CH_BATCH_NO AS "رقم الدفعة",
            A.CH_SERIAL AS "الرقم التسلسلي",
            TO_NUMBER(A.CH_AMOUNT) AS "قيمة الكوبون الأصلية",
            DECODE(B.AC_ISACTIVE, 1, 'فعّال', 'غير فعّال') AS "حالة الكوبون",
            DECODE(B.AC_CHKINMARKET, 1, 'غير مباع', 'مباع') AS "حالة البيع",
            null AS "السوق",
            null AS "التاريخ",
            null AS "رقم الفاتورة",
            null AS "رقم النقطة",
            null AS "المبلغ المستخدم من الكوبون",
            TO_NUMBER(B.AC_BALANCE) AS "الرصيد المتبقي",
            CASE 
                WHEN B.AC_TYPE = 1 THEN 'لمره واحده'
                ELSE 'متعدد'
            END AS "نوع الدفع"
        FROM MCECARD.CHARITY_CARDS A 
        LEFT JOIN MARKETSPOS.ARMYCOUPON_INFO B 
            ON B.AC_ID = A.CH_BARCODE
        LEFT JOIN MARKETSPOS.ARMYCOUPON_POSRECEIPT C 
            ON C.PAYVALUECHECKNUMBER = A.CH_BARCODE
        WHERE LTRIM(A.CH_COMPANY, '0') = P_COMPANY
          AND (A.CH_BATCH_NO = P_BATCHNO OR P_BATCHNO IS NULL)
          AND (P_SERIAL IS NULL OR A.CH_SERIAL = P_SERIAL)
        ORDER BY A.CH_BARCODE ASC;
END;
/

--------------------------------------------------------
-- 21. GetCouponDetails (Transaction History)
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.GetCouponDetails (
    P_BARCODE IN VARCHAR2,
    P_CURSOR OUT SYS_REFCURSOR
) AS
BEGIN
    OPEN P_CURSOR FOR
        SELECT 
            MARKETSDATA.GetMarketDesc(C.BRANCHNO) AS "السوق",
            TO_CHAR(C.CURDATETIME, 'DD/MM/YYYY HH24:MI') AS "التاريخ",
            C.RECEIPTNO AS "رقم الفاتورة",
            C.POSNO AS "رقم النقطة",
            NVL(C.PAYVALUECHECK, 0) AS "المبلغ المستخدم"
        FROM MARKETSPOS.ARMYCOUPON_POSRECEIPT C 
        WHERE C.PAYVALUECHECKNUMBER = P_BARCODE
        ORDER BY C.CURDATETIME DESC;
END;
/

--------------------------------------------------------
-- 17. SP_AUTO_INJECT_MKT_REPORT
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_AUTO_INJECT_MKT_REPORT (
    p_month_year IN VARCHAR2, -- MM/YYYY
    p_book_no IN VARCHAR2,
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT CA_MARKET_ID, MARKETSDATA.GetMarketDesc(CA_MARKET_ID) MarketName, Count(DISTINCT CA_BARCODE) CNT, Sum(to_number(CA_AMOUNT)) Total 
    FROM MCECARD.CARDS_MANUAL_CHECK 
    WHERE TO_CHAR(CA_BOOK_DATE, 'MM/YYYY') = p_month_year 
      AND (p_book_no IS NULL OR CA_BOOK_NO LIKE '%' || p_book_no)
    GROUP BY CA_MARKET_ID 
    ORDER BY 4 DESC;
END;
/

--------------------------------------------------------
-- 18. SP_AUTO_INJECT_CO_REPORT
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.SP_AUTO_INJECT_CO_REPORT (
    p_month_year IN VARCHAR2,
    p_book_no IN VARCHAR2,
    p_cursor OUT SYS_REFCURSOR
) AS 
BEGIN
    OPEN p_cursor FOR
    SELECT B.CH_COMPANY, MCECARD.GetComDesc(B.CH_COMPANY) CoName, B.CH_BATCH_NO, Count(DISTINCT A.CA_BARCODE) CNT, Sum(to_number(A.CA_AMOUNT)) Total 
    FROM MCECARD.CARDS_MANUAL_CHECK A 
    INNER JOIN MCECARD.CHARITY_CARDS B ON B.CH_BARCODE = A.CA_BARCODE 
    WHERE TO_CHAR(A.CA_BOOK_DATE, 'MM/YYYY') = p_month_year 
      AND (p_book_no IS NULL OR A.CA_BOOK_NO LIKE '%' || p_book_no)
    GROUP BY B.CH_BATCH_NO, B.CH_COMPANY 
    ORDER BY 1, 3;
END;
/

--------------------------------------------------------
-- 22. GetCouponUsageDetails (Transaction History)
--------------------------------------------------------
CREATE OR REPLACE PROCEDURE MCECARD.GetCouponUsageDetails (
    P_BARCODE IN VARCHAR2,
    P_CURSOR  OUT SYS_REFCURSOR
) AS
BEGIN
    OPEN P_CURSOR FOR
        SELECT 
            MARKETSDATA.GetMarketDesc(C.BRANCHNO)            AS "السوق",
            TO_CHAR(C.CURDATETIME, 'DD/MM/YYYY HH24:MI')     AS "التاريخ",
            C.RECEIPTNO                                       AS "رقم الفاتورة",
            C.POSNO                                           AS "رقم النقطة",
            NVL(C.PAYVALUECHECK, 0)                          AS "المبلغ المستخدم من الكوبون"
        FROM MARKETSPOS.ARMYCOUPON_POSRECEIPT C
        WHERE C.PAYVALUECHECKNUMBER = P_BARCODE
        ORDER BY C.CURDATETIME DESC;
END GetCouponUsageDetails;
/
