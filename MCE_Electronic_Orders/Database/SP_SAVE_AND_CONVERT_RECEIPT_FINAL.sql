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
    v_expiry_str       VARCHAR2(50);
    v_phone_value      VARCHAR2(200);
    v_time_str         VARCHAR2(10);

    -- Exception handling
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

    -----------------------------------------------------
    -- 1. التحقق من حالة الوصل
    -----------------------------------------------------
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

    -----------------------------------------------------
    -- 2. التحقق من وجود مواد
    -----------------------------------------------------
    SELECT COUNT(*)
    INTO v_item_count
    FROM BRANCHES.RECIPTS_DTL
    WHERE RECIPT_NO = p_receipt_no;

    IF v_item_count = 0 THEN
        RAISE e_no_items;
    END IF;

    -----------------------------------------------------
    -- 3. الحصول على رقم الفاتورة
    -----------------------------------------------------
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

    -----------------------------------------------------
    -- 4. الحصول على SARF_SERIAL
    -----------------------------------------------------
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
    
    -----------------------------------------------------
    -- 4.5. إنشاء سجل رئيسي في HIST_MASTER مرة واحدة فقط
    -----------------------------------------------------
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

    -----------------------------------------------------
    -- 5. معالجة المواد
    -----------------------------------------------------
    FOR item_rec IN (
        SELECT ITEM_CODE,
               NVL(ITEM_QTY, 0) AS ITEM_QTY,
               NVL(ITEM_SALE_PRICE, 0) AS ITEM_SALE_PRICE,
               NVL(ITEM_AQABA_PRICE, 0) AS ITEM_AQABA_PRICE,
               MSS_EXDATE  -- ✅ قراءة التاريخ المحفوظ من RECIPTS_DTL
        FROM BRANCHES.RECIPTS_DTL
        WHERE RECIPT_NO = p_receipt_no
    ) LOOP

        -- ✅ استخدام التاريخ المحفوظ مسبقاً
        v_expiry_date := item_rec.MSS_EXDATE;

        SELECT ARMYTRAN.TRN_SEQ.NEXTVAL INTO v_trn_srl FROM DUAL;

        -- تخفيض الكمية من MASTER_STORE
        IF v_expiry_date IS NOT NULL THEN
            -- ✅ إذا كان التاريخ محفوظاً، نخصم من الدفعة المحددة
            UPDATE ARMYINV.MASTER_STORE
            SET MSS_QTY = NVL(MSS_QTY, 0) - item_rec.ITEM_QTY
            WHERE MSS_STNO = item_rec.ITEM_CODE
              AND MSS_STORE = p_store_no
              AND TRUNC(MSS_EXDATE) = TRUNC(v_expiry_date);
        ELSE
            -- ⚠️ إذا لم يكن محفوظاً، نخصم بشكل عام
            UPDATE ARMYINV.MASTER_STORE
            SET MSS_QTY = NVL(MSS_QTY, 0) - item_rec.ITEM_QTY
            WHERE MSS_STNO = item_rec.ITEM_CODE
              AND MSS_STORE = p_store_no;
        END IF;

        IF SQL%ROWCOUNT = 0 THEN
            RAISE e_zero_rows;
        END IF;

        -- إدخال تفاصيل المواد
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

    -----------------------------------------------------
    -- 6. تحديث حالة الوصل
    -----------------------------------------------------
    UPDATE BRANCHES.RECIPTS_MASTER
    SET RECIPT_FLAG = 2,
        VOUCHER_DATE = SYSDATE,
        NUM_OF_PRINT = NVL(NUM_OF_PRINT, 0) + 1
    WHERE RECIPT_NO = p_receipt_no
      AND RECIPT_FLAG = 1;

    IF SQL%ROWCOUNT = 0 THEN
        RAISE e_zero_rows;
    END IF;

    -----------------------------------------------------
    -- 7. نجاح العملية
    -----------------------------------------------------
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
