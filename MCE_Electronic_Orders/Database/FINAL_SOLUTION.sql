-- ═══════════════════════════════════════════════════════════════════════════════
-- الحل النهائي الكامل - نفذ هذا الملف مرة واحدة فقط
-- ═══════════════════════════════════════════════════════════════════════════════

-- ═══════════════════════════════════════════════════════════════════════════════
-- البروسيجر الأول: SP_SAVE_RECEIPT
-- الوظيفة: حفظ الوصل مع تاريخ الانتهاء المختار من الـ Popup
-- ═══════════════════════════════════════════════════════════════════════════════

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
    IF P_USER_TYPE = 1 THEN
        V_NOTES := 'تم طباعته في السوق';
    ELSE
        V_NOTES := 'تم طباعته بالمستودعات';
    END IF;
    
    SELECT COUNT(*) INTO V_SERIAL_EXISTS
    FROM BRANCHES.RECIPT_SERIALS
    WHERE MARKET_NO = P_MARKET_NO;
    
    IF V_SERIAL_EXISTS = 0 THEN
        P_SUCCESS := 0;
        P_ERROR_MSG := 'لم يتم العثور على رقم تسلسلي للسوق';
        RETURN;
    END IF;
    
    SELECT TO_CHAR(SYSDATE,'YY')||'-'||LPAD(P_MARKET_NO,4,'0')||'-'||LPAD(SERIAL+1,6,'0')
    INTO V_RECEIPT_NO
    FROM BRANCHES.RECIPT_SERIALS
    WHERE MARKET_NO = P_MARKET_NO;
    
    SELECT BRANCHES.RECIPT_MASTER_SEQ.NEXTVAL INTO V_R_ID FROM DUAL;
    
    INSERT INTO BRANCHES.RECIPTS_MASTER  
    (RECIPT_NO, SUPPLIER_NO, ENT_DATE, RECIPT_FLAG, NUM_OF_PRINT, PRINT_DATE, R_ID, NOTES, STORE)
    VALUES 
    (V_RECEIPT_NO, P_SUPPLIER_NO, SYSDATE, 0, 0, NULL, V_R_ID, V_NOTES, P_STORE_NO);
    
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
        
        IF V_TRN_EXDATE_STR IS NOT NULL AND LENGTH(TRIM(V_TRN_EXDATE_STR)) > 0 THEN
            BEGIN
                V_TRN_EXDATE := TO_DATE(SUBSTR(V_TRN_EXDATE_STR, 1, 10), 'YYYY-MM-DD');
            EXCEPTION
                WHEN OTHERS THEN
                    V_TRN_EXDATE := NULL;
            END;
        ELSE
            V_TRN_EXDATE := NULL;
        END IF;
        
        INSERT INTO BRANCHES.RECIPTS_DTL 
        (RECIPT_NO, ITEM_CODE, ITEM_QTY, ITEM_SALE_PRICE, ITEM_AQABA_PRICE, R_ID, MSS_EXDATE)
        VALUES 
        (V_RECEIPT_NO, V_ITEM_CODE, V_QUANTITY, V_PRICE, V_AQABA_PRICE, V_R_ID, V_TRN_EXDATE);
        
    END LOOP;
    
    UPDATE BRANCHES.RECIPT_SERIALS 
    SET SERIAL = SERIAL + 1 
    WHERE MARKET_NO = P_MARKET_NO;
    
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

-- ═══════════════════════════════════════════════════════════════════════════════
-- البروسيجر الثاني: SP_SAVE_AND_CONVERT_RECEIPT
-- الوظيفة: تحويل الوصل لفاتورة مع الخصم الدقيق من MASTER_STORE
-- ═══════════════════════════════════════════════════════════════════════════════

CREATE OR REPLACE PROCEDURE COMMDIV.SP_SAVE_AND_CONVERT_RECEIPT (
    p_receipt_no     IN  VARCHAR2,
    p_market_code    IN  VARCHAR2,
    p_store_no       IN  VARCHAR2,
    p_expiry_dates   IN  CLOB,
    p_user_id        IN  VARCHAR2,
    o_success        OUT NUMBER,
    o_message        OUT VARCHAR2,
    o_voucher        OUT VARCHAR2,
    o_ser            OUT NUMBER
) AS
    v_recipt_flag      NUMBER;
    v_supplier_no      VARCHAR2(50);
    v_voucher2         VARCHAR2(50);
    v_store_ser        VARCHAR2(50);
    v_trn_srl          VARCHAR2(50);
    v_item_count       NUMBER := 0;
    v_expiry_date      DATE;
    v_phone_value      VARCHAR2(200);
    v_time_str         VARCHAR2(10);

    e_receipt_not_found    EXCEPTION;
    e_receipt_not_active   EXCEPTION;
    e_no_items             EXCEPTION;
    e_voucher_error        EXCEPTION;
    e_zero_rows            EXCEPTION;
BEGIN
    o_success := 0;
    o_message := '';
    o_voucher := '';
    v_time_str := TO_CHAR(SYSDATE, 'HH24MISS');

    BEGIN
        SELECT RECIPT_FLAG, NVL(SUPPLIER_NO, '')
        INTO v_recipt_flag, v_supplier_no
        FROM BRANCHES.RECIPTS_MASTER
        WHERE RECIPT_NO = p_receipt_no;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE e_receipt_not_found;
    END;

    IF v_recipt_flag != 1 THEN
        RAISE e_receipt_not_active;
    END IF;

    SELECT COUNT(*)
    INTO v_item_count
    FROM BRANCHES.RECIPTS_DTL
    WHERE RECIPT_NO = p_receipt_no;

    IF v_item_count = 0 THEN
        RAISE e_no_items;
    END IF;

    BEGIN
        SELECT SER_V2SERIAL
        INTO v_voucher2
        FROM ARMYTRAN.SERIAL_TRAN
        WHERE SER_UNIT = p_market_code
        FOR UPDATE;

        IF v_voucher2 IS NULL THEN
            RAISE e_voucher_error;
        END IF;

        UPDATE ARMYTRAN.SERIAL_TRAN
        SET SER_V2SERIAL = TO_NUMBER(SER_V2SERIAL) + 1
        WHERE SER_UNIT = p_market_code;

        IF SQL%ROWCOUNT = 0 THEN
            RAISE e_zero_rows;
        END IF;

    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE e_voucher_error;
    END;

    BEGIN
        SELECT SARF_SERIAL
        INTO v_store_ser
        FROM ARMYTRAN.SERIAL_STORE
        WHERE SER_STORE = p_store_no
        FOR UPDATE;

        UPDATE ARMYTRAN.SERIAL_STORE
        SET SARF_SERIAL = TO_NUMBER(SARF_SERIAL) + 1
        WHERE SER_STORE = p_store_no;

        IF SQL%ROWCOUNT = 0 THEN
            RAISE e_zero_rows;
        END IF;

    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            v_store_ser := '1';
    END;
    
    v_phone_value := 'وصل شركة رقم ' || p_receipt_no;

    DECLARE
        v_exists NUMBER;
    BEGIN
        SELECT COUNT(*) INTO v_exists
        FROM ARMYINV.HIST_MASTER
        WHERE HIS_VOUCHER = v_voucher2;

        IF v_exists = 0 THEN
            INSERT INTO ARMYINV.HIST_MASTER (
                HIS_VOUCHER, HIS_PHONE, HIS_UNIT, HIS_STORE,HIS_ENTER_DATE,HIS_FLAG,HIS_DOCID,HIS_SUPPLIER
            )
            VALUES (
                v_voucher2, v_phone_value, p_market_code, p_store_no,sysdate,1,'G1G',v_supplier_no
            );

            IF SQL%ROWCOUNT = 0 THEN
                RAISE e_zero_rows;
            END IF;
        END IF;
    END;

    FOR item_rec IN (
        SELECT ITEM_CODE,
               NVL(ITEM_QTY, 0) AS ITEM_QTY,
               NVL(ITEM_SALE_PRICE, 0) AS ITEM_SALE_PRICE,
               NVL(ITEM_AQABA_PRICE, 0) AS ITEM_AQABA_PRICE,
               MSS_EXDATE
        FROM BRANCHES.RECIPTS_DTL
        WHERE RECIPT_NO = p_receipt_no
    ) LOOP

        v_expiry_date := item_rec.MSS_EXDATE;

        SELECT ARMYTRAN.TRN_SEQ.NEXTVAL INTO v_trn_srl FROM DUAL;

        IF v_expiry_date IS NOT NULL THEN
            UPDATE ARMYINV.MASTER_STORE
            SET MSS_QTY = NVL(MSS_QTY, 0) - item_rec.ITEM_QTY
            WHERE MSS_STNO = item_rec.ITEM_CODE
              AND MSS_STORE = p_store_no
              AND TRUNC(MSS_EXDATE) = TRUNC(v_expiry_date);
        ELSE
            UPDATE ARMYINV.MASTER_STORE
            SET MSS_QTY = NVL(MSS_QTY, 0) - item_rec.ITEM_QTY
            WHERE MSS_STNO = item_rec.ITEM_CODE
              AND MSS_STORE = p_store_no;
        END IF;

        IF SQL%ROWCOUNT = 0 THEN
            RAISE e_zero_rows;
        END IF;

        INSERT INTO ARMYINV.HIST_TRAN (
            HIS_DOCID, HIS_STNO, HIS_BARCODE, HIS_LINKNO, HIS_SERIAL,
            HIS_VOUCHER, HIS_SUFFIX, HIS_SUPPLIER, HIS_PHONE, HIS_STDATE,
            HIS_ENDATE, HIS_EXDATE, HIS_TYPE, HIS_BQTY, HIS_QTY,
            HIS_UI, HIS_UP, HIS_CAP, HIS_PROD, HIS_KIND,
            HIS_COST, HIS_PRICE, HIS_TOT_PRICE, HIS_ORDER, HIS_ORDERDATE,
            HIS_STORE, HIS_UNIT, HIS_STAT, HIS_NOTES, HIS_USERID,
            HIS_TIME, HIS_TTYNO, HIS_ENTER_DATE, HIS_FLAG, HIS_ERC, HIS_SRL
        ) VALUES (
            'G1G', item_rec.ITEM_CODE, NULL, NULL, v_store_ser,
            v_voucher2, NULL, v_supplier_no, v_phone_value, NULL,
            NULL, v_expiry_date, NULL, NULL, item_rec.ITEM_QTY,
            NULL, NULL, NULL, NULL, NULL,
            item_rec.ITEM_AQABA_PRICE, item_rec.ITEM_SALE_PRICE,
            (item_rec.ITEM_QTY * CASE p_market_code WHEN '507' THEN item_rec.ITEM_AQABA_PRICE ELSE item_rec.ITEM_SALE_PRICE END), NULL, NULL,
            p_store_no, p_market_code, NULL, NULL, p_user_id,
            v_time_str, NULL, SYSDATE, NULL, NULL, v_trn_srl
        );

        IF SQL%ROWCOUNT = 0 THEN
            RAISE e_zero_rows;
        END IF;

    END LOOP;

    UPDATE BRANCHES.RECIPTS_MASTER
    SET RECIPT_FLAG = 2,
        VOUCHER_DATE = SYSDATE,
        NUM_OF_PRINT = NVL(NUM_OF_PRINT, 0) + 1
    WHERE RECIPT_NO = p_receipt_no
      AND RECIPT_FLAG = 1;

    IF SQL%ROWCOUNT = 0 THEN
        RAISE e_zero_rows;
    END IF;

    o_success := 1;
    o_message := 'تم حفظ وتحويل الوصل إلى فاتورة بنجاح';
    o_voucher := v_voucher2;
    o_ser :=v_store_ser;
    COMMIT;

EXCEPTION
    WHEN e_receipt_not_found THEN
        ROLLBACK;
        o_success := 0;
        o_message := 'الوصل غير موجود';

    WHEN e_receipt_not_active THEN
        ROLLBACK;
        o_success := 0;
        o_message := 'الوصل غير نشط أو تم تحويله مسبقاً';

    WHEN e_no_items THEN
        ROLLBACK;
        o_success := 0;
        o_message := 'الوصل فارغ - لا توجد مواد';

    WHEN e_voucher_error THEN
        ROLLBACK;
        o_success := 0;
        o_message := 'خطأ في الحصول على رقم الفاتورة';

    WHEN e_zero_rows THEN
        ROLLBACK;
        o_success := 0;
        o_message := 'فشل في تحديث المخزون - تأكد من توفر الكمية وصحة تاريخ الانتهاء';

    WHEN OTHERS THEN
        ROLLBACK;
        o_success := 0;
        o_message := 'حدث خطأ غير متوقع: ' || SQLERRM;
END SP_SAVE_AND_CONVERT_RECEIPT;
/

-- ═══════════════════════════════════════════════════════════════════════════════
-- انتهى - تم إنشاء البروسيجرين بنجاح
-- ═══════════════════════════════════════════════════════════════════════════════
