-- =============================================================================
-- SP_GET_REPORT_ITEMS_DOC  (نسخة master — جداول مباشرة بدل الفيو المعقّد)
-- =============================================================================
-- الغرض: زر "استعلام عن المعاينة" في EntryDocument/DocumentList، وكذلك InspectItem
--        و CheckInspectionExists و HasInspection. يجلب صف/صفوف نموذج المعاينة لمادة.
--
-- المشكلة التي يحلّها (2026-07-08):
--   النسخة السابقة كانت تشتقّ الاتفاقية من GUR_NUM للوثيقة (P_DOC_NUM) ثم تفلتر بها،
--   فتُقصي المعاينة عندما تختلف اتفاقية الوثيقة عن اتفاقية المعاينة الحقيقية.
--   مثال: المعاينة 54 اتفاقيتها H.AGGNO=2024710123 (الصحيحة) بينما GUR_NUM للوثيقة 163
--   =2023710120 → لا تطابق → "لا يوجد له معاينة" رغم وجود البيانات في الجدولين.
--
-- القرار (المستخدم 2026-07-08): الاتفاقية الصحيحة = STORE_CHECK_ITEMS_HD.AGGNO دائماً.
--   نتوقف عن اشتقاق الاتفاقية من P_DOC_NUM/GUR_NUM. يبقى P_DOC_NUM في التوقيع للتوافق
--   مع الكود فقط (يُتجاهل داخلياً).
--
-- مصادر البيانات المباشرة (بدل V_STORE_CHECK_ITEMS / COMMDIV_VIEW):
--   رأس المعاينة      : COMMDIV.STORE_CHECK_ITEMS_HD  (AGGNO, STRDATE, COMPNO, ...)
--   تفاصيل المعاينة   : COMMDIV.STORE_CHECK_ITEMS_DTL (SEQ, ITEMNO, BARCODE, ...)
--   صف الفحص/التواريخ : COMMDIV.STORE_CHECK_ITEMS_CHECK_DTL (START_DATE, END_DATE, ...)
--   الاتفاقية         : COMMDIV.AGREEMENTS  حيث AGRMNT_NO = TO_CHAR(H.AGGNO)
--   الشركة            : COMMDIV.COMPANIES   حيث COMP_CODE = AGREEMENTS.AGRMNT_COMP_CODE
--   بيانات الصنف      : COMMDIV.ITEMS (FULL_NAME, VOLUME_CAPICITY, BRAND_CODE, COUNTRY_CODE)
--                       + ITEM_BRAND_CODES / ITEM_COUNTRY_CODES للأسماء (ربط TO_CHAR(C_CODE)).
--
-- خرائط "فترة المعاينة": من = H.STRDATE ، إلى = AG.AGRMNT_END_DATE.
-- تاريخ الإنتاج/الانتهاء في نموذج المعاينة = CD.START_DATE / CD.END_DATE.
-- VOLUME_UNIT لا مصدر مباشر واضح → يُرجَع NULL (غير حرج).
--
-- ملاحظة master: يُنفَّذ بمستخدم commdiv (المالك) — لا حاجة لأي GRANT.
-- =============================================================================

CREATE OR REPLACE PROCEDURE COMMDIV.SP_GET_REPORT_ITEMS_DOC (
    P_ITEM_NUM  IN  VARCHAR2,
    P_CURSOR    OUT SYS_REFCURSOR,
    P_DOC_NUM   IN  NUMBER DEFAULT NULL   -- للتوافق فقط، يُتجاهل
) AS
    v_capture_no NUMBER;
BEGIN
    -- أحدث معاينة فعلية لهذه المادة (نتجاهل معاينات النقل الآلي Admin_Transfer)
    SELECT MAX(D.CAPTURENO)
      INTO v_capture_no
      FROM COMMDIV.STORE_CHECK_ITEMS_DTL D
      JOIN COMMDIV.STORE_CHECK_ITEMS_HD  H ON H.CAPTURENO = D.CAPTURENO
     WHERE D.ITEMNO = P_ITEM_NUM
       AND H.CREATEDUSER <> 'Admin_Transfer';

    OPEN P_CURSOR FOR
        WITH CD_ONE AS (
            -- صف فحص واحد لكل (CAPTURE_NO, SEQ_DTL): نُفضّل صفاً بتواريخ فعلية ثم الأحدث
            SELECT * FROM (
                SELECT CD.*,
                       ROW_NUMBER() OVER (
                           PARTITION BY CD.CAPTURE_NO, CD.SEQ_DTL
                           ORDER BY CASE WHEN CD.START_DATE IS NOT NULL
                                          OR CD.END_DATE  IS NOT NULL
                                         THEN 0 ELSE 1 END,
                                    NVL(CD.CARETED_DATE, CD.ENTER_DATE) DESC NULLS LAST,
                                    CD.SEQ DESC
                       ) AS RN
                  FROM COMMDIV.STORE_CHECK_ITEMS_CHECK_DTL CD
            ) WHERE RN = 1
        ),
        RD_ONE AS (
            SELECT * FROM (
                SELECT RD.*,
                       ROW_NUMBER() OVER (
                           PARTITION BY RD.CAPTURE_NO, RD.SEQ_DTL
                           ORDER BY CASE WHEN RD.START_DATE IS NOT NULL
                                          OR RD.END_DATE  IS NOT NULL
                                         THEN 0 ELSE 1 END,
                                    RD.CARETED_DATE DESC NULLS LAST,
                                    RD.SEQ DESC
                       ) AS RN
                  FROM COMMDIV.STORE_CHECK_ITEMS_RECEIVED_DTL RD
            ) WHERE RN = 1
        )
        SELECT H.CAPTURENO              AS CAPTURENO_H,
               H.DESCRIPTION,
               H.COMPNO,
               NVL(CO.COMP_NAME, H.COMPNAME) AS COMPNAME,
               H.AGGNO,
               H.ENTERDATE,
               H.STATUS,
               H.CREATEDUSER,
               H.STRDATE,                            -- "فترة المعاينة من"
               H.ENDDATE,
               H.BOOKNO                AS BOOKNO_H,
               H.BOOKDATE,
               H.FLAG,
               D.SEQ                   AS SEQ_D,
               D.ITEMNO,
               D.ITEMQTY,
               D.RESULT                AS RESULT_D,
               D.NOTE,
               D.BOOKNO                AS BOOKNO_D,
               D.CAPTURENO             AS CAPTURENO_D,
               D.BARCODE,
               D.COST_PRICE,
               D.TEST_RESULT,
               D.RESULT_BOOKNO,
               D.RESULT_NOTE,
               D.BATCH_NO              AS BATCH_NO_H,
               RD.SEQ                  AS SEQ_RD,
               RD.CAPTURE_NO           AS CAPTURE_NO_RD,
               RD.SEQ_DTL              AS SEQ_DTL_RD,
               RD.BATCH_NO             AS BATCH_NO_D,
               RD.RECEIVED_QTY,
               RD.START_DATE           AS START_DATE_RD,
               RD.END_DATE             AS END_DATE_RD,
               RD.RESULT_DATE          AS RESULT_DATERD,
               RD.RESULT               AS RESULT_RD,
               D.STORE_ID,
               RD.CREATED_USER         AS CREATED_USER_RD,
               RD.CARETED_DATE         AS CARETED_DATE_RD,
               RD.UPDATE_QTY_FLAG,
               CD.SEQ                  AS SEQ_CD,
               CD.CAPTURE_NO           AS CAPTURE_NO_CD,
               CD.SEQ_DTL              AS SEQ_DTL_CD,
               CD.BATCH_NO             AS BATCH_NO_CD,
               CD.CHECK_QTY,
               CD.START_DATE           AS START_DATE_CD,   -- تاريخ الإنتاج
               CD.END_DATE             AS END_DATE_CD,      -- تاريخ الانتهاء
               CD.RESULT_DATE          AS RESULT_DATE_CD,
               CD.CREATED_USER         AS CREATED_USER_CD,
               CD.CARETED_DATE         AS CARETED_DATE_CD,
               CD.PROVENANCE_COUNTRY,
               CD.CHECK_NOTES,
               AG.AGRMNT_NO,
               AG.AGRMNT_COMP_CODE,
               AG.AGRMNT_TYPE_CODE,
               AG.AGRMNT_START_DATE,
               AG.AGRMNT_END_DATE,                          -- "فترة المعاينة إلى"
               AG.AGRMNT_RECIVE_TYPE,
               AG.AGRMNT_NOTE,
               AG.STATUS               AS AGG_STATUS,
               AG.AGRMNT_TARGET,
               AG.AGRMNT_PROFIT_RATIO,
               IT.STATUS               AS ITMES_STATUS,
               CO.COMP_NAME,
               CO.COMP_STATUS,
               CO.COMP_START_DATE,
               D.BARCODE               AS BARCODE_V,
               IT.ITEM_CODE,
               IT.FULL_NAME,
               D.COST_PRICE            AS COST_PRICE_V,
               BR.C_DESC               AS BRAND_NAME,
               IT.VOLUME_CAPICITY,
               CAST(NULL AS VARCHAR2(50)) AS VOLUME_UNIT,   -- لا مصدر مباشر
               CU.C_DESC               AS COUNTRY,
               D.RESULT_BOOKDATE
          FROM COMMDIV.STORE_CHECK_ITEMS_HD H
          JOIN COMMDIV.STORE_CHECK_ITEMS_DTL D
            ON D.CAPTURENO = H.CAPTURENO
          LEFT JOIN RD_ONE RD
            ON RD.CAPTURE_NO = D.CAPTURENO
           AND RD.SEQ_DTL    = D.SEQ
          LEFT JOIN CD_ONE CD
            ON CD.CAPTURE_NO = D.CAPTURENO
           AND CD.SEQ_DTL    = D.SEQ
          -- الاتفاقية: اتفاقية المعاينة نفسها
          LEFT JOIN COMMDIV.AGREEMENTS AG
            ON AG.AGRMNT_NO = TO_CHAR(H.AGGNO)
          -- الشركة من الاتفاقية
          LEFT JOIN COMMDIV.COMPANIES CO
            ON CO.COMP_CODE = AG.AGRMNT_COMP_CODE
          -- بيانات الصنف
          LEFT JOIN COMMDIV.ITEMS IT
            ON IT.ITEM_CODE = D.ITEMNO
          LEFT JOIN COMMDIV.ITEM_BRAND_CODES BR
            ON TO_CHAR(BR.C_CODE) = TO_CHAR(IT.BRAND_CODE)
          LEFT JOIN COMMDIV.ITEM_COUNTRY_CODES CU
            ON TO_CHAR(CU.C_CODE) = TO_CHAR(IT.COUNTRY_CODE)
         WHERE H.CAPTURENO  = v_capture_no
           AND D.ITEMNO     = P_ITEM_NUM
           AND H.CREATEDUSER <> 'Admin_Transfer'
         ORDER BY D.SEQ;
END;
/
