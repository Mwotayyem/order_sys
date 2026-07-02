-- =============================================================================
-- تسجيل اسم المستخدم (USER_NAME) في BRANCHES.RECIPTS_MASTER
-- نسخة dev (development)
-- يضيف معامل P_USER_NAME لكل بروسيجر يقوم بإدخال/تعديل/إلغاء وصل
-- ويكتب اسم المستخدم في العمود الجديد USER_NAME على جدول الهدر RECIPTS_MASTER
--
-- الربط بين الهدر والتفاصيل: RECIPT_NO و R_ID
-- =============================================================================


-- =============================================================================
-- 1) SP_SAVE_RECEIPT  (إدخال وصل جديد)  -> USER_NAME في جملة الـ INSERT
-- =============================================================================
CREATE OR REPLACE PROCEDURE COMMDIV.SP_SAVE_RECEIPT (
    P_SUPPLIER_NO    IN NUMBER,
    P_STORE_NO       IN NUMBER,
    P_MARKET_NO      IN NUMBER,
    P_USER_TYPE      IN NUMBER,
    P_ITEMS_XML      IN XMLTYPE,
    P_USER_NAME      IN VARCHAR2 DEFAULT NULL,   -- ✅ جديد: اسم المستخدم
    P_RECEIPT_NO     OUT VARCHAR2,
    P_R_ID           OUT NUMBER,
    P_SUCCESS        OUT NUMBER,
    P_MESSAGE        OUT VARCHAR2
) AS
    V_RECEIPT_NO     VARCHAR2(50);
    V_R_ID           NUMBER;
    V_SERIAL         NUMBER;
    V_YEAR           VARCHAR2(2);
    V_NOTES          VARCHAR2(500);
    V_MARKET_NO_STR  VARCHAR2(4);
    V_ITEM_CODE      VARCHAR2(13);
    V_QUANTITY       NUMBER;
    V_PRICE          NUMBER;
    V_AQABA_PRICE    NUMBER;
    V_TRN_EXDATE_STR VARCHAR2(50);
    V_TRN_EXDATE     DATE;

    EX_NO_SERIAL     EXCEPTION;

BEGIN
    -- الحصول على الرقم التسلسلي التالي باستخدام الـ Function
    BEGIN
        V_SERIAL := BRANCHES.GET_NEXT_RECIPT_SERIAL(P_MARKET_NO);

        IF V_SERIAL IS NULL OR V_SERIAL = 0 THEN
            RAISE EX_NO_SERIAL;
        END IF;

    EXCEPTION
        WHEN EX_NO_SERIAL THEN
            P_SUCCESS := 0;
            P_MESSAGE := 'لم يتم العثور على رقم تسلسلي للسوق';
            RETURN;
        WHEN OTHERS THEN
            P_SUCCESS := 0;
            P_MESSAGE := 'خطأ في الحصول على الرقم التسلسلي: ' || SQLERRM;
            RETURN;
    END;

    -- بناء رقم الوصل
    V_YEAR := TO_CHAR(SYSDATE, 'YY');
    V_MARKET_NO_STR := LPAD(P_MARKET_NO, 4, '0');
    V_RECEIPT_NO := V_YEAR || '-' || V_MARKET_NO_STR || '-' || LPAD(V_SERIAL, 6, '0');

    -- تحديد رسالة الملاحظات حسب نوع المستخدم
    IF P_USER_TYPE = 1 THEN
        V_NOTES := 'تم طباعته في السوق';
    ELSE
        V_NOTES := 'تم طباعته بالمستودعات';
    END IF;

    -- الحصول على R_ID الجديد
    SELECT BRANCHES.RECIPT_MASTER_SEQ.NEXTVAL INTO V_R_ID FROM DUAL;

    -- إدراج البيانات في جدول RECIPTS_MASTER
    INSERT INTO BRANCHES.RECIPTS_MASTER (
        RECIPT_NO,
        SUPPLIER_NO,
        ENT_DATE,
        RECIPT_FLAG,
        NUM_OF_PRINT,
        PRINT_DATE,
        R_ID,
        NOTES,
        STORE,
        USER_NAME                       -- ✅ جديد
    ) VALUES (
        V_RECEIPT_NO,
        P_SUPPLIER_NO,
        SYSDATE,
        0,
        0,
        NULL,
        V_R_ID,
        V_NOTES,
        P_STORE_NO,
        P_USER_NAME                     -- ✅ جديد
    );

    -- إدراج تفاصيل المواد من الـ XML
    FOR item IN (
        SELECT
            EXTRACTVALUE(VALUE(t), '/Item/ItemCode')   AS ITEM_CODE,
            EXTRACTVALUE(VALUE(t), '/Item/Quantity')   AS QUANTITY,
            EXTRACTVALUE(VALUE(t), '/Item/Price')      AS PRICE,
            EXTRACTVALUE(VALUE(t), '/Item/AqabaPrice') AS AQABA_PRICE,
            EXTRACTVALUE(VALUE(t), '/Item/TrnExdate')  AS TRN_EXDATE
        FROM TABLE(XMLSEQUENCE(EXTRACT(P_ITEMS_XML, '/Items/Item'))) t
    ) LOOP

        V_ITEM_CODE      := item.ITEM_CODE;
        V_QUANTITY       := TO_NUMBER(item.QUANTITY);
        V_PRICE          := TO_NUMBER(item.PRICE);
        V_AQABA_PRICE    := TO_NUMBER(item.AQABA_PRICE);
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

    -- إرجاع القيم الناجحة
    P_SUCCESS    := 1;
    P_MESSAGE    := 'تم حفظ الوصل بنجاح';
    P_RECEIPT_NO := V_RECEIPT_NO;
    P_R_ID       := V_R_ID;

    COMMIT;

EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK;
        P_SUCCESS    := 0;
        P_MESSAGE    := 'خطأ في حفظ الوصل: ' || SQLERRM;
        P_RECEIPT_NO := NULL;
        P_R_ID       := NULL;
END SP_SAVE_RECEIPT;
/


-- =============================================================================
-- 2) SP_ADD_RECEIPT_ITEM  (إضافة مادة لوصل قائم)
--    -> بعد إضافة المادة نختم USER_NAME على الهدر
-- =============================================================================
CREATE OR REPLACE PROCEDURE COMMDIV.SP_ADD_RECEIPT_ITEM (
    P_RECEIPT_NO      IN  VARCHAR2,
    P_ITEM_CODE       IN  VARCHAR2,
    P_QTY             IN  NUMBER,
    P_SALE_PRICE      IN  NUMBER,
    P_AQABA_PRICE     IN  NUMBER,
    P_EXPIRY_DATE     IN  VARCHAR2,
    P_USER_NAME       IN  VARCHAR2 DEFAULT NULL,   -- ✅ جديد: اسم المستخدم
    P_SUCCESS         OUT NUMBER,
    P_MESSAGE         OUT VARCHAR2,
    P_SUPPLIER_NO_OUT OUT NUMBER
) AS
    V_RID   NUMBER;
    V_FLAG  NUMBER;
    V_STORE VARCHAR2(50);
    V_COUNT NUMBER;
BEGIN
    -- 1. فحص وجود الوصل
    BEGIN
        SELECT R_ID, RECIPT_FLAG, SUPPLIER_NO, STORE
        INTO V_RID, V_FLAG, P_SUPPLIER_NO_OUT, V_STORE
        FROM BRANCHES.RECIPTS_MASTER
        WHERE RECIPT_NO = P_RECEIPT_NO;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            P_SUCCESS := 0;
            P_MESSAGE := 'الوصل غير موجود';
            RETURN;
    END;

    -- 2. التحقق من حالة الوصل
    IF V_FLAG = 2 THEN
        P_SUCCESS := 0;
        P_MESSAGE := 'لا يمكن إضافة مواد لوصل محول إلى فاتورة';
        RETURN;
    ELSIF V_FLAG = 3 THEN
        P_SUCCESS := 0;
        P_MESSAGE := 'لا يمكن إضافة مواد لوصل ملغي';
        RETURN;
    END IF;

    -- 3. التأكد من عدم وجود المادة المضافة مسبقاً
    SELECT COUNT(*) INTO V_COUNT
    FROM BRANCHES.RECIPTS_DTL
    WHERE RECIPT_NO = P_RECEIPT_NO
      AND ITEM_CODE = P_ITEM_CODE;

    IF V_COUNT > 0 THEN
        P_SUCCESS := 0;
        P_MESSAGE := 'المادة موجودة مسبقاً في هذا الوصل. استخدم التعديل بدلاً من الإضافة';
        RETURN;
    END IF;

    -- 4. إدخال المادة
    INSERT INTO BRANCHES.RECIPTS_DTL
    (RECIPT_NO, ITEM_CODE, ITEM_QTY, ITEM_SALE_PRICE, ITEM_AQABA_PRICE, R_ID, MSS_EXDATE)
    VALUES
    (P_RECEIPT_NO, P_ITEM_CODE, P_QTY, P_SALE_PRICE, P_AQABA_PRICE, V_RID,
     CASE WHEN P_EXPIRY_DATE IS NOT NULL THEN TO_DATE(P_EXPIRY_DATE, 'YYYY-MM-DD') ELSE NULL END);

    -- ✅ ختم اسم المستخدم الذي قام بالإضافة على الهدر
    UPDATE BRANCHES.RECIPTS_MASTER
    SET USER_NAME = P_USER_NAME
    WHERE RECIPT_NO = P_RECEIPT_NO
      AND R_ID = V_RID;

    COMMIT;
    P_SUCCESS := 1;
    P_MESSAGE := 'تم إضافة المادة للوصل بنجاح';
EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK;
        P_SUCCESS := 0;
        P_MESSAGE := 'حدث خطأ في قاعدة البيانات: ' || SQLERRM;
END SP_ADD_RECEIPT_ITEM;
/


-- =============================================================================
-- 3) SP_UPDATE_RECEIPT_ITEM_QTY  (تعديل كمية مادة)
--    -> عند تحديث الكمية نختم USER_NAME على الهدر
-- =============================================================================
CREATE OR REPLACE PROCEDURE COMMDIV.SP_UPDATE_RECEIPT_ITEM_QTY (
    p_itemCode      IN VARCHAR2,
    p_newQty        IN NUMBER,
    p_fullReceiptNo IN VARCHAR2,
    p_storeNo       IN VARCHAR2,
    p_success       OUT NUMBER,        -- 1 للنجاح، 0 للفشل
    p_message       OUT VARCHAR2,
    p_availableQty  OUT NUMBER,        -- الكمية المتاحة في المستودع
    -- ⚠️ البروسيجر مشترك بين dev و master على نفس القاعدة.
    -- المعاملان التاليان اختياريان (DEFAULT NULL) كي تبقى نداءات master القديمة (٧ معاملات) تعمل دون كسر.
    p_expiryDate    IN VARCHAR2 DEFAULT NULL,
    p_userName      IN VARCHAR2 DEFAULT NULL   -- ✅ جديد: اسم المستخدم
)
AS
    v_reciptFlag   NUMBER;
    v_voucherDate  DATE;
    v_currentQty   NUMBER;
    v_availableQty NUMBER;
    v_qtyDifference NUMBER;
    v_rowsAffected NUMBER;
    v_exDate       DATE;
BEGIN
    -- تهيئة القيم
    p_success := 0;
    p_availableQty := 0;

    -- 1. التحقق من اكتمال البيانات
    IF p_itemCode IS NULL OR p_fullReceiptNo IS NULL OR p_storeNo IS NULL THEN
        p_message := 'البيانات المطلوبة غير مكتملة';
        RETURN;
    END IF;

    -- 2. التحقق من صحة الكمية الجديدة
    IF p_newQty <= 0 THEN
        p_message := 'الكمية يجب أن تكون رقماً صحيحاً أكبر من صفر';
        RETURN;
    END IF;

    -- 3. التحقق من وجود الوصل وحالته
    BEGIN
        SELECT RECIPT_FLAG, VOUCHER_DATE
        INTO v_reciptFlag, v_voucherDate
        FROM BRANCHES.RECIPTS_MASTER
        WHERE RECIPT_NO = p_fullReceiptNo;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            p_message := 'الوصل غير موجود';
            RETURN;
    END;

    -- 4. التحقق من VOUCHER_DATE
    IF v_voucherDate IS NOT NULL THEN
        p_message := 'لا يمكن تعديل هذا الوصل - تم تحويله إلى فاتورة';
        RETURN;
    END IF;

    -- 5. التحقق من حالة الوصل
    IF v_reciptFlag = 3 THEN
        p_message := 'لا يمكن تعديل وصل ملغي';
        RETURN;
    END IF;

    IF v_reciptFlag != 1 THEN
        p_message := 'لا يمكن تعديل هذا الوصل - الحالة غير صحيحة';
        RETURN;
    END IF;

    -- 6. التحقق من وجود المادة في الوصل
    BEGIN
        SELECT ITEM_QTY
        INTO v_currentQty
        FROM BRANCHES.RECIPTS_DTL
        WHERE RECIPT_NO = p_fullReceiptNo
          AND ITEM_CODE = p_itemCode;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            p_message := 'المادة غير موجودة في هذا الوصل';
            RETURN;
    END;

    -- 7. التحقق من الكمية المتاحة في المستودع
    --    ملاحظة: master ينادي البروسيجر بدون p_expiryDate (NULL) فنرجع للسلوك القديم بدون فلترة بتاريخ الانتهاء.
    BEGIN
        IF p_expiryDate IS NOT NULL AND LENGTH(TRIM(p_expiryDate)) > 0 THEN
            SELECT MSS_CQTY
            INTO v_availableQty
            FROM ARMYINV.MASTER_STORE
            WHERE MSS_STNO = p_itemCode
              AND MSS_STORE = p_storeNo
              AND TRUNC(MSS_EXDATE) = TRUNC(TO_DATE(p_expiryDate, 'YYYY/MM/DD'));
        ELSE
            SELECT SUM(MSS_CQTY)
            INTO v_availableQty
            FROM ARMYINV.MASTER_STORE
            WHERE MSS_STNO = p_itemCode
              AND MSS_STORE = p_storeNo;

            IF v_availableQty IS NULL THEN
                RAISE NO_DATA_FOUND;
            END IF;
        END IF;

        p_availableQty := v_availableQty;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            p_message := 'لا توجد بيانات للمادة في المستودع المحدد';
            RETURN;
    END;

    -- 8. حساب الفرق والتحقق من توفر الكمية
    v_qtyDifference := p_newQty - v_availableQty;

    IF v_availableQty < p_newQty THEN
        p_message := 'الكمية المتاحة في المستودع: ' || v_availableQty ||
                     '، والكمية المطلوبة إضافية: ' || v_qtyDifference;
        RETURN;
    END IF;

    -- 9. تحديث الكمية
    UPDATE BRANCHES.RECIPTS_DTL
    SET ITEM_QTY = p_newQty
    WHERE RECIPT_NO = p_fullReceiptNo
      AND ITEM_CODE = p_itemCode;

    v_rowsAffected := SQL%ROWCOUNT;

    IF v_rowsAffected > 0 THEN
        -- ✅ ختم اسم المستخدم الذي قام بالتعديل على الهدر
        UPDATE BRANCHES.RECIPTS_MASTER
        SET USER_NAME = p_userName
        WHERE RECIPT_NO = p_fullReceiptNo;

        p_success := 1;
        p_message := 'تم حفظ الكمية بنجاح';
        COMMIT;
    ELSE
        p_success := 0;
        p_message := 'فشل في تحديث الكمية';
        ROLLBACK;
    END IF;

EXCEPTION
    WHEN OTHERS THEN
        p_success := 0;
        p_message := 'خطأ: ' || SQLERRM;
        ROLLBACK;
END SP_UPDATE_RECEIPT_ITEM_QTY;
/


-- =============================================================================
-- 4) SP_DELETE_RECEIPT_ITEM  (حذف مادة من وصل)
--    -> بعد حذف المادة نختم USER_NAME على الهدر
-- =============================================================================
CREATE OR REPLACE PROCEDURE COMMDIV.SP_DELETE_RECEIPT_ITEM (
    p_itemCode     IN VARCHAR2,
    p_receiptNo    IN VARCHAR2,
    p_rowsAffected OUT NUMBER,
    p_success      OUT NUMBER,
    p_message      OUT VARCHAR2,
    -- ⚠️ مشترك مع master (ينادي بـ ٥ معاملات بدون اسم مستخدم) => DEFAULT NULL
    p_userName     IN VARCHAR2 DEFAULT NULL   -- ✅ جديد: اسم المستخدم
)
AS
BEGIN
    -- محاولة حذف المادة
    DELETE FROM BRANCHES.RECIPTS_DTL
    WHERE ITEM_CODE = p_itemCode
      AND RECIPT_NO = p_receiptNo;

    -- الحصول على عدد الصفوف المتأثرة
    p_rowsAffected := SQL%ROWCOUNT;

    -- التحقق من نجاح العملية
    IF p_rowsAffected > 0 THEN
        -- ✅ ختم اسم المستخدم الذي قام بالحذف على الهدر
        UPDATE BRANCHES.RECIPTS_MASTER
        SET USER_NAME = p_userName
        WHERE RECIPT_NO = p_receiptNo;

        p_success := 1;
        p_message := 'تم حذف المادة بنجاح';
        COMMIT;
    ELSE
        p_success := 0;
        p_message := 'لم يتم العثور على المادة';
    END IF;

EXCEPTION
    WHEN OTHERS THEN
        p_success := 0;
        p_rowsAffected := 0;
        p_message := 'خطأ: ' || SQLERRM;
        ROLLBACK;
END SP_DELETE_RECEIPT_ITEM;
/


-- =============================================================================
-- 5) SP_DELETE_RECEIPT  (إلغاء وصل كامل)
--    -> عند الإلغاء نختم USER_NAME على الهدر
-- =============================================================================
CREATE OR REPLACE PROCEDURE COMMDIV.SP_DELETE_RECEIPT (
    P_RECEIPT_NO IN  VARCHAR2,
    P_RID        IN  NUMBER,
    P_SUCCESS    OUT NUMBER,
    P_MESSAGE    OUT VARCHAR2,
    P_USER_NAME  IN  VARCHAR2 DEFAULT NULL    -- ✅ جديد: اسم المستخدم (مشترك => DEFAULT NULL)
) AS
    V_FLAG NUMBER;
BEGIN
    BEGIN
        SELECT RECIPT_FLAG
        INTO V_FLAG
        FROM BRANCHES.RECIPTS_MASTER
        WHERE RECIPT_NO = P_RECEIPT_NO
          AND (P_RID IS NULL OR R_ID = P_RID);
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            P_SUCCESS := 0;
            P_MESSAGE := 'الوصل غير موجود أو ملغي مسبقاً';
            RETURN;
    END;

    IF V_FLAG = 2 THEN
        P_SUCCESS := 0;
        P_MESSAGE := 'تم تحويل الوصل إلى فاتورة (لا يمكن الحذف)';
        RETURN;
    END IF;

    IF V_FLAG IN (0, 1) THEN
        UPDATE BRANCHES.RECIPTS_MASTER
        SET RECIPT_FLAG = 3,
            NUM_OF_PRINT = 0,
            PRINT_DATE = NULL,
            USER_NAME = P_USER_NAME          -- ✅ ختم اسم المستخدم الذي ألغى الوصل
        WHERE RECIPT_NO = P_RECEIPT_NO
          AND (P_RID IS NULL OR R_ID = P_RID)
          AND RECIPT_FLAG = V_FLAG;

        IF SQL%ROWCOUNT > 0 THEN
            P_SUCCESS := 1;
            P_MESSAGE := 'تم إلغاء الوصل بنجاح';
            COMMIT;
        ELSE
            P_SUCCESS := 0;
            P_MESSAGE := 'لم يتم تحديث الوصل (مشكلة تزامن)';
        END IF;
    ELSE
        P_SUCCESS := 0;
        P_MESSAGE := 'الوصل ملغي مسبقاً';
    END IF;

EXCEPTION
    WHEN OTHERS THEN
        P_SUCCESS := 0;
        P_MESSAGE := 'خطأ أثناء إلغاء الوصل: ' || SQLERRM;
END SP_DELETE_RECEIPT;
/
