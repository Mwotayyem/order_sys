-- ==================================================================================
-- FIX ORA-01422 & NULL EXPIRY DATE
-- 1. Modify SP_SEARCH_RECEIPTS1 to include MSS_EXDATE
-- 2. Modify SP_UPDATE_RECEIPT_ITEM_QTY to use p_expiryDate
-- ==================================================================================

-- 1. Update SP_SEARCH_RECEIPTS1
CREATE OR REPLACE PROCEDURE COMMDIV.SP_SEARCH_RECEIPTS1 (
    p_receiptNo IN VARCHAR2 DEFAULT NULL,
    p_pattern IN VARCHAR2 DEFAULT NULL,
    p_maxRows IN NUMBER DEFAULT 20,
    p_exists OUT NUMBER,
    p_cursor OUT SYS_REFCURSOR
)
AS
    v_count NUMBER := 0;
BEGIN
    IF p_receiptNo IS NOT NULL THEN
        SELECT COUNT(*) INTO v_count FROM BRANCHES.RECIPTS_MASTER WHERE RECIPT_NO = p_receiptNo;
        p_exists := v_count;
        
        IF v_count > 0 THEN
            OPEN p_cursor FOR
                SELECT d.RECIPT_NO, 
                       d.ITEM_CODE, 
                       d.ITEM_QTY, 
                       d.ITEM_SALE_PRICE, 
                       d.ITEM_AQABA_PRICE, 
                       d.R_ID, 
                       m.RECIPT_FLAG, 
                       m.NOTES, 
                       m.STORE,
                       d.MSS_EXDATE  -- ✅ إضافة التاريخ هنا
                FROM BRANCHES.RECIPTS_DTL d
                INNER JOIN BRANCHES.RECIPTS_MASTER m ON d.RECIPT_NO = m.RECIPT_NO
                WHERE d.RECIPT_NO = p_receiptNo
                ORDER BY d.ITEM_CODE;
        ELSE
            OPEN p_cursor FOR
                SELECT NULL AS RECIPT_NO, NULL AS ITEM_CODE, NULL AS ITEM_QTY,
                       NULL AS ITEM_SALE_PRICE, NULL AS ITEM_AQABA_PRICE,
                       NULL AS R_ID, NULL AS RECIPT_FLAG, NULL AS NOTES, NULL AS STORE,
                       NULL AS MSS_EXDATE
                FROM DUAL WHERE 1=0;
        END IF;
        
    ELSIF p_pattern IS NOT NULL THEN
        p_exists := 1;
        OPEN p_cursor FOR
            SELECT d.RECIPT_NO, 
                   d.ITEM_CODE, 
                   d.ITEM_QTY, 
                   d.ITEM_SALE_PRICE, 
                   d.ITEM_AQABA_PRICE, 
                   d.R_ID, 
                   m.RECIPT_FLAG, 
                   m.NOTES, 
                   m.STORE,
                   d.MSS_EXDATE  -- ✅ إضافة التاريخ هنا
            FROM BRANCHES.RECIPTS_DTL d
            INNER JOIN BRANCHES.RECIPTS_MASTER m ON d.RECIPT_NO = m.RECIPT_NO
            WHERE m.RECIPT_NO LIKE p_pattern
            ORDER BY d.RECIPT_NO DESC
            FETCH FIRST p_maxRows ROWS ONLY;
    ELSE
        p_exists := 0;
        OPEN p_cursor FOR
            SELECT NULL AS RECIPT_NO, NULL AS ITEM_CODE, NULL AS ITEM_QTY,
                   NULL AS ITEM_SALE_PRICE, NULL AS ITEM_AQABA_PRICE,
                   NULL AS R_ID, NULL AS RECIPT_FLAG, NULL AS NOTES, NULL AS STORE,
                   NULL AS MSS_EXDATE
                FROM DUAL WHERE 1=0;
    END IF;
END SP_SEARCH_RECEIPTS1;
/

-- 2. Update SP_UPDATE_RECEIPT_ITEM_QTY (Done)
CREATE OR REPLACE PROCEDURE COMMDIV.SP_UPDATE_RECEIPT_ITEM_QTY (
    p_itemCode IN VARCHAR2,
    p_newQty IN NUMBER,
    p_fullReceiptNo IN VARCHAR2,
    p_storeNo IN VARCHAR2,
    p_expiryDate IN VARCHAR2,
    p_success OUT NUMBER,
    p_message OUT VARCHAR2,
    p_availableQty OUT NUMBER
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
    p_success := 0;
    p_availableQty := 0;
    
    IF p_expiryDate IS NOT NULL AND LENGTH(TRIM(p_expiryDate)) > 0 THEN
       BEGIN
          v_exDate := TO_DATE(SUBSTR(p_expiryDate, 1, 10), 'YYYY-MM-DD');
       EXCEPTION WHEN OTHERS THEN
          BEGIN
             v_exDate := TO_DATE(SUBSTR(p_expiryDate, 1, 10), 'DD-MM-YYYY');
          EXCEPTION WHEN OTHERS THEN
             v_exDate := NULL;
          END;
       END;
    ELSE
       v_exDate := NULL;
    END IF;

    IF p_itemCode IS NULL OR p_fullReceiptNo IS NULL OR p_storeNo IS NULL THEN
        p_message := 'البيانات المطلوبة غير مكتملة';
        RETURN;
    END IF;
    
    IF p_newQty <= 0 THEN
        p_message := 'الكمية يجب أن تكون رقماً صحيحاً أكبر من صفر';
        RETURN;
    END IF;
    
    BEGIN
        SELECT RECIPT_FLAG, VOUCHER_DATE INTO v_reciptFlag, v_voucherDate
        FROM BRANCHES.RECIPTS_MASTER WHERE RECIPT_NO = p_fullReceiptNo;
    EXCEPTION WHEN NO_DATA_FOUND THEN
        p_message := 'الوصل غير موجود';
        RETURN;
    END;
    
    IF v_voucherDate IS NOT NULL THEN
        p_message := 'لا يمكن تعديل هذا الوصل - تم تحويله إلى فاتورة';
        RETURN;
    END IF;
    
    IF v_reciptFlag = 3 THEN
        p_message := 'لا يمكن تعديل وصل ملغي';
        RETURN;
    END IF;
    
    BEGIN
        SELECT ITEM_QTY INTO v_currentQty
        FROM BRANCHES.RECIPTS_DTL
        WHERE RECIPT_NO = p_fullReceiptNo AND ITEM_CODE = p_itemCode
          AND ( (v_exDate IS NULL AND MSS_EXDATE IS NULL) 
                OR (v_exDate IS NOT NULL AND TRUNC(MSS_EXDATE) = TRUNC(v_exDate)) );
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            p_message := 'المادة غير موجودة في هذا الوصل بهذا التاريخ';
            RETURN;
        WHEN TOO_MANY_ROWS THEN
            p_message := 'خطأ: يوجد أكثر من سجل لهذه المادة بنفس التاريخ في الوصل (ORA-01422)';
            RETURN;
    END;
    
    BEGIN
        SELECT MSS_CQTY INTO v_availableQty
        FROM ARMYINV.MASTER_STORE
        WHERE MSS_STNO = p_itemCode AND MSS_STORE = p_storeNo
          AND ( (v_exDate IS NULL AND MSS_EXDATE IS NULL) 
                OR (v_exDate IS NOT NULL AND TRUNC(MSS_EXDATE) = TRUNC(v_exDate)) );
        p_availableQty := v_availableQty;
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            p_message := 'لا توجد بيانات للمادة في المستودع المحدد بهذا التاريخ';
            RETURN;
        WHEN TOO_MANY_ROWS THEN
            SELECT SUM(MSS_CQTY) INTO v_availableQty
            FROM ARMYINV.MASTER_STORE
            WHERE MSS_STNO = p_itemCode AND MSS_STORE = p_storeNo
              AND ( (v_exDate IS NULL AND MSS_EXDATE IS NULL) 
                    OR (v_exDate IS NOT NULL AND TRUNC(MSS_EXDATE) = TRUNC(v_exDate)) );
            p_availableQty := v_availableQty;
    END;
    
    IF v_availableQty < p_newQty THEN
        p_message := 'الكمية المتاحة في المستودع: ' || v_availableQty || '، والكمية المطلوبة: ' || p_newQty;
        RETURN;
    END IF;
    
    UPDATE BRANCHES.RECIPTS_DTL
    SET ITEM_QTY = p_newQty
    WHERE RECIPT_NO = p_fullReceiptNo AND ITEM_CODE = p_itemCode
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
EXCEPTION WHEN OTHERS THEN
    p_success := 0;
    p_message := 'خطأ: ' || SQLERRM;
    ROLLBACK;
END SP_UPDATE_RECEIPT_ITEM_QTY;
/
