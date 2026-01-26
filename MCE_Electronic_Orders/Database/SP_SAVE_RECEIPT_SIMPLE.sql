-- ✅ الحل النهائي البسيط لحفظ التاريخ

CREATE OR REPLACE PROCEDURE COMMDIV.SP_SAVE_RECEIPT (
    P_SUPPLIER_NO IN NUMBER,
    P_STORE_NO IN NUMBER,
    P_MARKET_NO IN NUMBER,
    P_USER_TYPE IN NUMBER,
    P_ITEMS_XML IN XMLTYPE,
    P_RECEIPT_NO OUT VARCHAR2,
    P_R_ID OUT NUMBER,
    P_SUCCESS OUT NUMBER,
    P_ERROR_MSG OUT VARCHAR2
)
AS
    V_RECEIPT_NO VARCHAR2(50);
    V_R_ID NUMBER;
    V_NOTES VARCHAR2(500);
    V_SERIAL_EXISTS NUMBER;
    V_ITEM_CODE VARCHAR2(13);
    V_QUANTITY NUMBER;
    V_PRICE NUMBER;
    V_AQABA_PRICE NUMBER;
    V_TRN_EXDATE_STR VARCHAR2(50);
    V_TRN_EXDATE DATE;
    
BEGIN
    -- تحديد رسالة الملاحظات
    IF P_USER_TYPE = 1 THEN
        V_NOTES := 'تم طباعته في السوق';
    ELSE
        V_NOTES := 'تم طباعته بالمستودعات';
    END IF;
    
    -- التحقق من السيريال
    SELECT COUNT(*) INTO V_SERIAL_EXISTS
    FROM BRANCHES.RECIPT_SERIALS
    WHERE MARKET_NO = P_MARKET_NO;
    
    IF V_SERIAL_EXISTS = 0 THEN
        P_SUCCESS := 0;
        P_ERROR_MSG := 'لم يتم العثور على رقم تسلسلي للسوق';
        RETURN;
    END IF;
    
    -- الحصول على رقم الوصل
    SELECT TO_CHAR(SYSDATE,'YY')||'-'||LPAD(P_MARKET_NO,4,'0')||'-'||LPAD(SERIAL+1,6,'0')
    INTO V_RECEIPT_NO
    FROM BRANCHES.RECIPT_SERIALS
    WHERE MARKET_NO = P_MARKET_NO;
    
    -- الحصول على R_ID
    SELECT BRANCHES.RECIPT_MASTER_SEQ.NEXTVAL INTO V_R_ID FROM DUAL;
    
    -- إدراج MASTER
    INSERT INTO BRANCHES.RECIPTS_MASTER  
    (RECIPT_NO, SUPPLIER_NO, ENT_DATE, RECIPT_FLAG, NUM_OF_PRINT, PRINT_DATE, R_ID, NOTES, STORE)
    VALUES 
    (V_RECEIPT_NO, P_SUPPLIER_NO, SYSDATE, 0, 0, NULL, V_R_ID, V_NOTES, P_STORE_NO);
    
    -- ✅ إدراج المواد واحدة تلو الأخرى مع معالجة التاريخ
    FOR item IN (
        SELECT 
            EXTRACTVALUE(VALUE(t), '/Item/ItemCode') AS ITEM_CODE,
            EXTRACTVALUE(VALUE(t), '/Item/Quantity') AS QUANTITY,
            EXTRACTVALUE(VALUE(t), '/Item/Price') AS PRICE,
            EXTRACTVALUE(VALUE(t), '/Item/AqabaPrice') AS AQABA_PRICE,
            EXTRACTVALUE(VALUE(t), '/Item/TrnExdate') AS TRN_EXDATE
        FROM TABLE(XMLSEQUENCE(EXTRACT(P_ITEMS_XML, '/Items/Item'))) t
    ) LOOP
        
        V_ITEM_CODE := item.ITEM_CODE;
        V_QUANTITY := TO_NUMBER(item.QUANTITY);
        V_PRICE := TO_NUMBER(item.PRICE);
        V_AQABA_PRICE := TO_NUMBER(item.AQABA_PRICE);
        V_TRN_EXDATE_STR := item.TRN_EXDATE;
        
        -- ✅ معالجة التاريخ
        IF V_TRN_EXDATE_STR IS NOT NULL AND LENGTH(TRIM(V_TRN_EXDATE_STR)) > 0 THEN
            BEGIN
                -- إزالة الوقت (T00:00:00) وأخذ التاريخ فقط
                V_TRN_EXDATE := TO_DATE(SUBSTR(V_TRN_EXDATE_STR, 1, 10), 'YYYY-MM-DD');
            EXCEPTION
                WHEN OTHERS THEN
                    V_TRN_EXDATE := NULL;
            END;
        ELSE
            V_TRN_EXDATE := NULL;
        END IF;
        
        -- ✅ إدراج في RECIPTS_DTL مع التاريخ
        INSERT INTO BRANCHES.RECIPTS_DTL 
        (RECIPT_NO, ITEM_CODE, ITEM_QTY, ITEM_SALE_PRICE, ITEM_AQABA_PRICE, R_ID, MSS_EXDATE)
        VALUES 
        (V_RECEIPT_NO, V_ITEM_CODE, V_QUANTITY, V_PRICE, V_AQABA_PRICE, V_R_ID, V_TRN_EXDATE);
        
    END LOOP;
    
    -- تحديث السيريال
    UPDATE BRANCHES.RECIPT_SERIALS 
    SET SERIAL = SERIAL + 1 
    WHERE MARKET_NO = P_MARKET_NO;
    
    -- النجاح
    P_RECEIPT_NO := V_RECEIPT_NO;
    P_R_ID := V_R_ID;
    P_SUCCESS := 1;
    P_ERROR_MSG := 'تم حفظ الوصل بنجاح';
    
    COMMIT;
    
EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK;
        P_SUCCESS := 0;
        P_ERROR_MSG := 'خطأ: ' || SQLERRM;
END SP_SAVE_RECEIPT;
/
