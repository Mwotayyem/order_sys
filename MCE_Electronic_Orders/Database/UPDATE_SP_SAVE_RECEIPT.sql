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
    
BEGIN
    -- تحديد رسالة الملاحظات حسب نوع المستخدم
    IF P_USER_TYPE = 1 THEN
        V_NOTES := 'تم طباعته في السوق';
    ELSE
        V_NOTES := 'تم طباعته بالمستودعات';
    END IF;
    
    -- التحقق من وجود رقم تسلسلي للسوق
    SELECT COUNT(*) INTO V_SERIAL_EXISTS
    FROM BRANCHES.RECIPT_SERIALS
    WHERE MARKET_NO = P_MARKET_NO;
    
    IF V_SERIAL_EXISTS = 0 THEN
        P_SUCCESS := 0;
        P_ERROR_MSG := 'لم يتم العثور على رقم تسلسلي للسوق';
        RETURN;
    END IF;
    
    -- الحصول على رقم الوصل الجديد
    SELECT TO_CHAR(SYSDATE,'YY')||'-'||LPAD(P_MARKET_NO,4,'0')||'-'||LPAD(SERIAL+1,6,'0')
    INTO V_RECEIPT_NO
    FROM BRANCHES.RECIPT_SERIALS
    WHERE MARKET_NO = P_MARKET_NO;
    
    -- الحصول على R_ID الجديد
    SELECT BRANCHES.RECIPT_MASTER_SEQ.NEXTVAL INTO V_R_ID FROM DUAL;
    
    -- إدراج البيانات في جدول RECIPTS_MASTER
    INSERT INTO BRANCHES.RECIPTS_MASTER  
    (RECIPT_NO, SUPPLIER_NO, ENT_DATE, RECIPT_FLAG, NUM_OF_PRINT, PRINT_DATE, R_ID, NOTES, STORE)
    VALUES 
    (V_RECEIPT_NO, P_SUPPLIER_NO, SYSDATE, 0, 0, NULL, V_R_ID, V_NOTES, P_STORE_NO);
    
    -- إدراج البيانات في جدول RECIPTS_DTL من XML مع تاريخ الانتهاء
    INSERT INTO BRANCHES.RECIPTS_DTL 
    (RECIPT_NO, ITEM_CODE, ITEM_QTY, ITEM_SALE_PRICE, ITEM_AQABA_PRICE, R_ID, MSS_EXDATE)
    SELECT 
        V_RECEIPT_NO,
        EXTRACTVALUE(VALUE(t), '/Item/ItemCode'),
        EXTRACTVALUE(VALUE(t), '/Item/Quantity'),
        EXTRACTVALUE(VALUE(t), '/Item/Price'),
        EXTRACTVALUE(VALUE(t), '/Item/AqabaPrice'),
        V_R_ID,
        -- ✅ استخراج تاريخ الانتهاء من XML (يأتي بصيغة 2027-09-09T00:00:00)
        CASE 
            WHEN EXTRACTVALUE(VALUE(t), '/Item/TrnExdate') IS NOT NULL 
                 AND LENGTH(TRIM(EXTRACTVALUE(VALUE(t), '/Item/TrnExdate'))) > 0
            THEN TO_DATE(SUBSTR(EXTRACTVALUE(VALUE(t), '/Item/TrnExdate'), 1, 10), 'YYYY-MM-DD')
            ELSE NULL
        END
    FROM TABLE(XMLSEQUENCE(EXTRACT(P_ITEMS_XML, '/Items/Item'))) t;
    
    -- تحديث رقم التسلسل
    UPDATE BRANCHES.RECIPT_SERIALS 
    SET SERIAL = SERIAL + 1 
    WHERE MARKET_NO = P_MARKET_NO;
    
    -- إرجاع القيم
    P_RECEIPT_NO := V_RECEIPT_NO;
    P_R_ID := V_R_ID;
    P_SUCCESS := 1;
    P_ERROR_MSG := 'تم حفظ الوصل بنجاح';
    
    COMMIT;
    
EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK;
        P_SUCCESS := 0;
        P_ERROR_MSG := 'خطأ في حفظ الوصل: ' || SQLERRM;
END SP_SAVE_RECEIPT;
/
