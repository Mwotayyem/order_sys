CREATE OR REPLACE PROCEDURE COMMDIV.SP_CHECK_RECEIPT_QUANTITY (
    p_receipt_no  IN  VARCHAR2,
    o_success     OUT NUMBER,
    o_message     OUT VARCHAR2
) AS
    v_errors VARCHAR2(4000) := '';
BEGIN
    o_success := 1;
    o_message := '';

    -- فحص كل المواد في الوصل ومقارنتها بالمستودع
    -- ملاحظة: المطابقة على تاريخ الانتهاء تستخدم TRUNC ليتطابق المنطق تماماً مع
    -- بروسيجر التحويل SP_SAVE_AND_CONVERT_RECEIPT (الذي يخصم بشرط TRUNC(MSS_EXDATE) = TRUNC(v_expiry_date))
    -- وإلا قد يفشل الفحص ويظهر "المتوفرة 0" بسبب اختلاف جزء الوقت فقط رغم أن التحويل سينجح.
    FOR r IN (
        SELECT rd.ITEM_CODE,
               NVL(SUM(rd.ITEM_QTY), 0) AS REQ_QTY,
               NVL(ms.MSS_QTY, 0)       AS AVAIL_QTY
        FROM BRANCHES.RECIPTS_DTL rd
        INNER JOIN BRANCHES.RECIPTS_MASTER rm ON rm.RECIPT_NO = rd.RECIPT_NO
        LEFT JOIN ARMYINV.MASTER_STORE ms
               ON ms.MSS_STNO = rd.ITEM_CODE
              AND ms.MSS_STORE = rm.STORE
              AND TRUNC(ms.MSS_EXDATE) = TRUNC(rd.MSS_EXDATE)
        WHERE rd.RECIPT_NO = p_receipt_no
        GROUP BY rd.ITEM_CODE, rd.MSS_EXDATE, ms.MSS_QTY
        HAVING NVL(SUM(rd.ITEM_QTY), 0) > NVL(ms.MSS_QTY, 0)
    ) LOOP
        v_errors := v_errors || '• المادة (' || r.ITEM_CODE || '): المطلوبة ' || r.REQ_QTY || ' | المتوفرة ' || r.AVAIL_QTY || CHR(10);
    END LOOP;

    IF LENGTH(v_errors) > 0 THEN
        o_success := 0;
        o_message := '⚠️ الكميات التالية غير متوفرة في المستودع:' || CHR(10) || v_errors;
    END IF;
EXCEPTION
    WHEN OTHERS THEN
        o_success := 0;
        o_message := 'خطأ أثناء فحص الكميات: ' || SQLERRM;
END SP_CHECK_RECEIPT_QUANTITY;
/
