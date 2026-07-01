-- =============================================================================
-- إصلاح: SP_GET_REPORT_ITEMS_DOC
-- المشكلة: الـ VIEW V_STORE_CHECK_ITEMS تعمل JOIN كارتيزي على STORE_CHECK_ITEMS_CHECK_DTL
--          (الربط على CAPTURENO فقط، بدون SEQ_DTL)، فتُنتج صفوفاً مكررة لنفس المادة
--          بتواريخ إنتاج/انتهاء من مواد أخرى في نفس المعاينة.
-- الأثر: شاشة /EntryDocument/ApprovedDocuments زر "استعلام عن المعاينة" تعرض
--        تاريخ إنتاج/انتهاء خاطئ (صف مادة أخرى) بدل الصحيح.
-- الحل: تقييد صف الفحص بأن يطابق صف المادة  V.SEQ_DTL_CD = V.SEQ_D
--       (مع السماح بـ NULL لحالة مادة بلا فحص). لا يُلمس الـ VIEW ولا كود C#.
-- ملاحظة: البروسيجر موجود مسبقاً — هذا تعديل عليه (CREATE OR REPLACE للاسم نفسه).
-- =============================================================================

CREATE OR REPLACE PROCEDURE COMMDIV.SP_GET_REPORT_ITEMS_DOC (
    P_ITEM_NUM  IN  VARCHAR2,
    P_CURSOR    OUT SYS_REFCURSOR
) AS
    v_capture_no NUMBER;
BEGIN
    -- جلب أحدث معاينة خاصة بهذه المادة
    SELECT MAX(CAPTURENO) INTO v_capture_no
    FROM COMMDIV.STORE_CHECK_ITEMS_DTL
    WHERE ITEMNO = P_ITEM_NUM;

    -- فتح المؤشر لجلب البيانات بشرط رقم المعاينة ورقم المادة
    OPEN P_CURSOR FOR
        SELECT V.CAPTURENO_H, V.DESCRIPTION, V.COMPNO, V.COMPNAME, V.AGGNO, V.ENTERDATE,
               V.STATUS, V.CREATEDUSER, V.STRDATE, V.ENDDATE, V.BOOKNO_H, V.BOOKDATE, V.FLAG,
               V.SEQ_D, V.ITEMNO, V.ITEMQTY, V.RESULT_D, V.NOTE, V.BOOKNO_D, V.CAPTURENO_D,
               V.BARCODE, V.COST_PRICE, V.TEST_RESULT, V.RESULT_BOOKNO, V.RESULT_NOTE,
               V.BATCH_NO_H, V.SEQ_RD, V.CAPTURE_NO_RD, V.SEQ_DTL_RD, V.BATCH_NO_D,
               V.RECEIVED_QTY, V.START_DATE_RD, V.END_DATE_RD, V.RESULT_DATERD, V.RESULT_RD,
               V.STORE_ID, V.CREATED_USER_RD, V.CARETED_DATE_RD, V.UPDATE_QTY_FLAG,
               V.SEQ_CD, V.CAPTURE_NO_CD, V.SEQ_DTL_CD, V.BATCH_NO_CD, V.CHECK_QTY,
               V.START_DATE_CD, V.END_DATE_CD, V.RESULT_DATE_CD, V.CREATED_USER_CD,
               V.CARETED_DATE_CD, V.PROVENANCE_COUNTRY, V.CHECK_NOTES, V.AGRMNT_NO,
               V.AGG_SBSTR, V.AGRMNT_COMP_CODE, V.AGRMNT_TYPE_CODE, V.AGRMNT_START_DATE,
               V.AGRMNT_END_DATE, V.AGRMNT_RECIVE_TYPE, V.AGRMNT_NOTE, V.AGG_STATUS,
               V.AGRMNT_TARGET, V.AGRMNT_PROFIT_RATIO, V.ITMES_STATUS, V.ITEM_PURCAHSE_PRICE,
               V.ITEM_SALES_PRICE, V.COMP_NAME, V.COMP_STATUS, V.COMP_START_DATE,
               V.BARCODE_V, V.ITEM_CODE, V.FULL_NAME, V.COST_PRICE_V, V.BRAND_NAME,
               V.VOLUME_CAPICITY, V.VOLUME_UNIT, V.COUNTRY, V.RESULT_BOOKDATE
        FROM COMMDIV.V_STORE_CHECK_ITEMS V
        WHERE V.CAPTURENO_H = v_capture_no
          AND V.ITEMNO = P_ITEM_NUM
          -- إصلاح التكرار الكارتيزي: صف الفحص (CD) يجب أن يخص نفس صف المادة (D)
          AND (V.SEQ_DTL_CD = V.SEQ_D OR V.SEQ_DTL_CD IS NULL)
          -- وكذلك صف الاستلام (RD) إن وُجد
          AND (V.SEQ_DTL_RD = V.SEQ_D OR V.SEQ_DTL_RD IS NULL);
END;
/
