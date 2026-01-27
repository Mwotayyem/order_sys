-- ==================================================================================
-- FIX ORA-01422: exact fetch returns more than requested number of rows
-- Adding p_expiryDate to differentiate between items with same code in one receipt
-- ==================================================================================

-- 1. Update SP_UPDATE_RECEIPT_ITEM_QTY
CREATE OR REPLACE PROCEDURE COMMDIV.SP_UPDATE_RECEIPT_ITEM_QTY (
    p_itemCode IN VARCHAR2,
    p_newQty IN NUMBER,
    p_fullReceiptNo IN VARCHAR2,
    p_storeNo IN VARCHAR2,
    p_expiryDate IN VARCHAR2,     -- المعامل الجديد
    p_success OUT NUMBER,        -- 1 للنجاح، 0 للفشل
    p_message OUT VARCHAR2,
    p_availableQty OUT NUMBER    -- الكمية المتاحة في المستودع
)
AS
    v_reciptFlag NUMBER;
    v_voucherDate DATE;
    v_currentQty NUMBER;
    v_availableQty NUMBER;
    v_qtyDifference NUMBER;
    v_rowsAffected NUMBER;
    v_exDate DATE;
BEGIN
    -- تهيئة القيم
    p_success := 0;
    p_availableQty := 0;
    
    -- تحويل التاريخ إذا وجد
    IF p_expiryDate IS NOT NULL AND LENGTH(TRIM(p_expiryDate)) > 0 THEN
       BEGIN
          v_exDate := TO_DATE(SUBSTR(p_expiryDate, 1, 10), 'YYYY-MM-DD');
       EXCEPTION WHEN OTHERS THEN
          v_exDate := NULL;
       END;
    ELSE
       v_exDate := NULL;
    END IF;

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
    
    IF v_reciptFlag = 2 THEN
        p_message := 'لا يمكن تعديل وصل تم تحويله لفاتورة';
        RETURN;
    END IF;
    
    -- 6. التحقق من وجود المادة في الوصل (مع فلترة التاريخ)
    BEGIN
        SELECT ITEM_QTY
        INTO v_currentQty
        FROM BRANCHES.RECIPTS_DTL
        WHERE RECIPT_NO = p_fullReceiptNo 
          AND ITEM_CODE = p_itemCode
          AND ( (v_exDate IS NULL AND MSS_EXDATE IS NULL) 
                OR (v_exDate IS NOT NULL AND TRUNC(MSS_EXDATE) = TRUNC(v_exDate)) );
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            p_message := 'المادة غير موجودة في هذا الوصل بهذا التاريخ';
            RETURN;
        WHEN TOO_MANY_ROWS THEN
            p_message := 'خطأ: يوجد أكثر من سجل لهذه المادة بنفس التاريخ في هذا الوصل';
            RETURN;
    END;
    
    -- 7. التحقق من الكمية المتاحة في المستودع
    BEGIN
        SELECT MSS_CQTY
        INTO v_availableQty
        FROM ARMYINV.MASTER_STORE
        WHERE MSS_STNO = p_itemCode
          AND MSS_STORE = p_storeNo;
          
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
                     '، والكمية المطلوبة: ' || p_newQty;
        RETURN;
    END IF;
    
    -- 9. تحديث الكمية
    UPDATE BRANCHES.RECIPTS_DTL
    SET ITEM_QTY = p_newQty
    WHERE RECIPT_NO = p_fullReceiptNo 
      AND ITEM_CODE = p_itemCode
      AND ( (v_exDate IS NULL AND MSS_EXDATE IS NULL) 
            OR (v_exDate IS NOT NULL AND TRUNC(MSS_EXDATE) = TRUNC(v_exDate)) );
    
    v_rowsAffected := SQL%ROWCOUNT;
    
    IF v_rowsAffected > 0 THEN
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

-- 2. Update SP_DELETE_RECEIPT_ITEM
CREATE OR REPLACE PROCEDURE COMMDIV.SP_DELETE_RECEIPT_ITEM(
    p_itemCode    IN VARCHAR2,
    p_receiptNo   IN VARCHAR2,
    p_expiryDate  IN VARCHAR2,     -- المعامل الجديد
    p_rowsAffected OUT NUMBER,
    p_success     OUT NUMBER,
    p_message     OUT VARCHAR2
)
IS
    v_reciptFlag  NUMBER;
    v_voucherDate DATE;
    v_exDate      DATE;
BEGIN
    p_success := 0;
    p_rowsAffected := 0;

    -- تحويل التاريخ إذا وجد
    IF p_expiryDate IS NOT NULL AND LENGTH(TRIM(p_expiryDate)) > 0 THEN
       BEGIN
          v_exDate := TO_DATE(SUBSTR(p_expiryDate, 1, 10), 'YYYY-MM-DD');
       EXCEPTION WHEN OTHERS THEN
          v_exDate := NULL;
       END;
    ELSE
       v_exDate := NULL;
    END IF;

    -- التحقق من حالة الوصل
    BEGIN
        SELECT RECIPT_FLAG, VOUCHER_DATE
        INTO v_reciptFlag, v_voucherDate
        FROM BRANCHES.RECIPTS_MASTER
        WHERE RECIPT_NO = p_receiptNo;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            p_message := 'الوصل غير موجود';
            RETURN;
    END;

    IF v_voucherDate IS NOT NULL OR v_reciptFlag = 2 THEN
        p_message := 'لا يمكن الحذف - تم تحويل الوصل لفاتورة';
        RETURN;
    END IF;

    IF v_reciptFlag = 3 THEN
        p_message := 'الوصل ملغي بالفعل';
        RETURN;
    END IF;

    -- الحذف مع معيار التاريخ
    DELETE FROM BRANCHES.RECIPTS_DTL
    WHERE RECIPT_NO = p_receiptNo
      AND ITEM_CODE = p_itemCode
      AND ( (v_exDate IS NULL AND MSS_EXDATE IS NULL) 
            OR (v_exDate IS NOT NULL AND TRUNC(MSS_EXDATE) = TRUNC(v_exDate)) );

    p_rowsAffected := SQL%ROWCOUNT;

    IF p_rowsAffected > 0 THEN
        p_success := 1;
        p_message := 'تم حذف المادة بنجاح';
        COMMIT;
    ELSE
        p_message := 'المادة غير موجودة أو تم حذفها مسبقاً بنفس المعايير';
        ROLLBACK;
    END IF;

EXCEPTION
    WHEN OTHERS THEN
        p_success := 0;
        p_message := 'خطأ: ' || SQLERRM;
        ROLLBACK;
END SP_DELETE_RECEIPT_ITEM;
/
