-- =============================================
-- البروسيجرات المحدثة مع إضافة معامل نوع المبيعات (p_custtype)
-- =============================================

-- 1. بروسيجر SP_SALES_REPORT_MULTIPLE
CREATE OR REPLACE PROCEDURE COMMDIV.SP_SALES_REPORT_MULTIPLE(
    p_from_date     IN DATE,
    p_to_date       IN DATE,
    p_branch_nos    IN VARCHAR2,  -- قائمة الأسواق مفصولة بفاصلة مثل "1,2,3,4"
    p_item_no       IN VARCHAR2 DEFAULT NULL,
    p_custtype      IN VARCHAR2 DEFAULT NULL,  -- معامل جديد: NULL أو '1' (كاش) أو '2' (أونلاين)
    p_cursor        OUT SYS_REFCURSOR
)
AS
    INVALID_DATE_RANGE  EXCEPTION;
    INVALID_BRANCH      EXCEPTION;
    v_branch_count      NUMBER; -- متغير لحفظ عدد الأسواق
BEGIN
    -- التحقق من صحة التواريخ
    IF p_from_date > p_to_date THEN
        RAISE INVALID_DATE_RANGE;
    END IF;
    
    -- التحقق من وجود قائمة الأسواق
    IF p_branch_nos IS NULL OR LENGTH(TRIM(p_branch_nos)) = 0 THEN
        RAISE INVALID_BRANCH;
    END IF;
    
    OPEN p_cursor FOR
        WITH markets_list AS (
            SELECT TRIM(REGEXP_SUBSTR(p_branch_nos, '[^,]+', 1, LEVEL)) AS market_id
            FROM DUAL
            CONNECT BY REGEXP_SUBSTR(p_branch_nos, '[^,]+', 1, LEVEL) IS NOT NULL
        )
        SELECT 
            mrkt.MARKET_ID AS BRANCHNO, 
            mrkt.MARKET_NAME AS MARKET_NAME,
            sale.ITEMNO, 
            sale.ITEM_NAME,
            SUM(sale.TOT_QTY) AS NETQTY,
            SUM(sale.TOT_PRICE) AS NETVALUE,
            SUM(sale.DISCOUNT_VALUE) AS DISCOUNT_VALUE,
            SUM(sale.PRICE_AFTER_DISCOUNT) AS PRICE_AFTER_DISCOUNT, 
            SUM(sale.REFUNDS) AS REFUNDS, 
            SUM(sale.PRICE_AFTER_REFUNDS) AS PRICE_AFTER_REFUNDS, 
            SUM(sale.NET_AFTER_DISCOUNT_REFUND) AS NET_AFTER_DISCOUNT_REFUND,
            MIN(sale.FIRST_SALE_DATE) AS FIRST_SALE_DATE, 
            MAX(sale.LAST_SALE_DATE) AS LAST_SALE_DATE,
            sale.CUSTTYPE AS INPERSON_OR_ONLINE
        FROM ALL_MCE.MARKETS_AGG_SALES_DATA@WAREHOUSE sale
        INNER JOIN ALL_MCE.TBL_MARKETS@WAREHOUSE mrkt
            ON (mrkt.MARKET_ID = sale.MARKET_ID)
        INNER JOIN markets_list ml
            ON DECODE(mrkt.MARKET_ID, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, mrkt.MARKET_ID) = TO_NUMBER(ml.market_id)
        WHERE 
            TRUNC(TO_DATE(sale.YEARDT || '-' || LPAD(sale.MONTHDT,2,'0') || '-' || LPAD(sale.DAYDT,2,'0'), 'YYYY-MM-DD')) 
            BETWEEN TRUNC(p_from_date) AND TRUNC(p_to_date)
            AND (p_item_no IS NULL OR sale.ITEMNO = p_item_no)
            AND (p_custtype IS NULL OR sale.CUSTTYPE = TO_NUMBER(p_custtype))  -- فلترة حسب نوع المبيعات
        GROUP BY 
            mrkt.MARKET_ID, 
            mrkt.MARKET_NAME,
            sale.ITEMNO,
            sale.CUSTTYPE,
            sale.ITEM_NAME
        ORDER BY 
            mrkt.MARKET_ID, sale.ITEMNO;
    
    -- احسب عدد الأسواق أولاً
    SELECT COUNT(*)
    INTO v_branch_count
    FROM (
        SELECT TRIM(REGEXP_SUBSTR(p_branch_nos, '[^,]+', 1, LEVEL)) AS market_id
        FROM DUAL
        CONNECT BY REGEXP_SUBSTR(p_branch_nos, '[^,]+', 1, LEVEL) IS NOT NULL
    );
    
    -- اطبع العدد
    DBMS_OUTPUT.PUT_LINE('تم تنفيذ بروسيجر المبيعات المتعددة بنجاح - عدد الأسواق: ' || v_branch_count);
    
EXCEPTION
    WHEN INVALID_DATE_RANGE THEN
        RAISE_APPLICATION_ERROR(-20001, 'خطأ: تاريخ البداية يجب أن يكون أقل من تاريخ النهاية');
        
    WHEN INVALID_BRANCH THEN
        RAISE_APPLICATION_ERROR(-20002, 'خطأ: قائمة الأسواق غير صحيحة أو فارغة');
        
    WHEN OTHERS THEN
        IF p_cursor%ISOPEN THEN
            CLOSE p_cursor;
        END IF;
        RAISE_APPLICATION_ERROR(-20999, 'خطأ في تنفيذ بروسيجر المبيعات: ' || SQLERRM);
        
END SP_SALES_REPORT_MULTIPLE;
/

-- 2. بروسيجر GET_AGREEMENT_SALES_MULTIPLE
CREATE OR REPLACE PROCEDURE COMMDIV.GET_AGREEMENT_SALES_MULTIPLE (
    p_branch_nos  IN VARCHAR2,  
    p_from_date   IN DATE,
    p_to_date     IN DATE,
    p_agr         IN VARCHAR2,
    p_custtype    IN VARCHAR2 DEFAULT NULL,  -- معامل جديد: NULL أو '1' (كاش) أو '2' (أونلاين)
    p_result      OUT SYS_REFCURSOR
)
IS
BEGIN
    OPEN p_result FOR
        WITH markets_list AS (
            SELECT TO_NUMBER(TRIM(REGEXP_SUBSTR(p_branch_nos, '[^,]+', 1, LEVEL))) AS market_id
            FROM DUAL
            CONNECT BY REGEXP_SUBSTR(p_branch_nos, '[^,]+', 1, LEVEL) IS NOT NULL
        )
        SELECT 
            mrkt.MARKET_ID AS BRANCHNO, 
            mrkt.MARKET_NAME AS MARKET_NAME,
            sale.ITEMNO,
            sale.ITEM_NAME AS ITEM_NAME,
            sale.ITEM_PRICE as "السعر",
            SUM(sale.TOT_QTY) AS NETQTY,
            SUM(sale.TOT_PRICE) AS NETVALUE,
            SUM(sale.DISCOUNT_VALUE) AS DISCOUNT_VALUE,
            SUM(sale.PRICE_AFTER_DISCOUNT) AS PRICE_AFTER_DISCOUNT, 
            SUM(sale.REFUNDS) AS REFUNDS, 
            SUM(sale.PRICE_AFTER_REFUNDS) AS PRICE_AFTER_REFUNDS, 
            SUM(sale.NET_AFTER_DISCOUNT_REFUND) AS NET_AFTER_DISCOUNT_REFUND,
            MIN(sale.FIRST_SALE_DATE) AS FIRST_SALE_DATE, 
            MAX(sale.LAST_SALE_DATE) AS LAST_SALE_DATE,
            sale.CUSTTYPE AS INPERSON_OR_ONLINE
        FROM ALL_MCE.MARKETS_AGG_SALES_DATA@WAREHOUSE sale
        INNER JOIN ALL_MCE.TBL_MARKETS@WAREHOUSE mrkt
            ON (mrkt.MARKET_ID = sale.MARKET_ID)
        INNER JOIN COMMDIV.AGREEMENT_ITEMS agritm
            ON (agritm.ITEM_CODE = sale.ITEMNO)
        INNER JOIN markets_list ml
            ON mrkt.market_id = DECODE(ml.market_id, 216, 2, 202, 3, 100, 4, 225, 7, 132, 8, ml.market_id)  
        WHERE 
            agritm.AGRMNT_NO = p_agr
            AND TRUNC(TO_DATE(sale.YEARDT || '-' || LPAD(sale.MONTHDT,2,'0') || '-' || LPAD(sale.DAYDT,2,'0'), 'YYYY-MM-DD')) 
                BETWEEN TRUNC(p_from_date) AND TRUNC(p_to_date)
            AND (p_custtype IS NULL OR sale.CUSTTYPE = TO_NUMBER(p_custtype))  -- فلترة حسب نوع المبيعات
        GROUP BY 
            mrkt.MARKET_ID,
            mrkt.MARKET_NAME,
            sale.ITEMNO,
            sale.ITEM_NAME,
            sale.CUSTTYPE,
            sale.ITEM_PRICE
        ORDER BY 
            mrkt.MARKET_ID;

    DBMS_OUTPUT.PUT_LINE('تم تنفيذ بروسيجر الاتفاقيات المتعددة بنجاح - رقم الاتفاقية: ' || p_agr);
    
EXCEPTION
    WHEN OTHERS THEN
        IF p_result%ISOPEN THEN
            CLOSE p_result;
        END IF;
        RAISE_APPLICATION_ERROR(-20999, 'خطأ في تنفيذ بروسيجر الاتفاقيات: ' || SQLERRM);
END GET_AGREEMENT_SALES_MULTIPLE;
/

-- 3. بروسيجر MARKETS_SALESNEW (إذا كان موجوداً)
-- ملاحظة: إذا كان هذا البروسيجر موجوداً، يجب تعديله أيضاً بنفس الطريقة
-- CREATE OR REPLACE PROCEDURE COMMDIV.MARKETS_SALESNEW(
--     p_market_ids   IN VARCHAR2,
--     p_from_date    IN DATE,
--     p_to_date      IN DATE,
--     p_custtype     IN VARCHAR2 DEFAULT NULL,  -- معامل جديد
--     p_cursor       OUT SYS_REFCURSOR
-- )
-- AS
-- BEGIN
--     OPEN p_cursor FOR
--         SELECT ...
--         WHERE ...
--             AND (p_custtype IS NULL OR sale.CUSTTYPE = TO_NUMBER(p_custtype))
--         ...
-- END MARKETS_SALESNEW;
-- /

