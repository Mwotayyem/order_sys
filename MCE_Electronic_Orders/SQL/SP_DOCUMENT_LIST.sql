CREATE OR REPLACE PROCEDURE ARMYINV.GET_ENTRY_DOCUMENT_LIST (
    p_flag     IN NUMBER,
    p_result   OUT SYS_REFCURSOR)
AS
BEGIN
    OPEN p_result FOR
        SELECT ED.DOC_NUM,
               ED.BILL_NUM,
               C.COMP_NAME,
               ED.DOC_DATE
          FROM ARMYINV.ENTRY_DOCUMENT  ED
               JOIN COMMDIV.COMPANIES C ON ED.DOC_SUPPLIER_NUM = C.COMP_CODE
         WHERE ED.FLAG = p_flag
         ORDER BY ED.DOC_NUM DESC;
END;
/

CREATE OR REPLACE PROCEDURE ARMYINV.UPDATE_DOC_STATUS (
    p_doc_num IN NUMBER,
    p_flag IN NUMBER,
    p_note IN VARCHAR2
)
AS
BEGIN
    UPDATE ARMYINV.ENTRY_DOCUMENT
    SET FLAG = p_flag,
        NOTE = p_note
    WHERE DOC_NUM = p_doc_num;
    COMMIT;
END;
/

-- بروسيجر حفظ المستخدم الثاني: يحدث FLAG=3 واسم المستخدم
CREATE OR REPLACE PROCEDURE ARMYINV.SAVE_DOC_USER2 (
    p_doc_num  IN NUMBER,
    p_username IN VARCHAR2
)
AS
BEGIN
    UPDATE ARMYINV.ENTRY_DOCUMENT
    SET FLAG     = 3,
        REC_USER = p_username
    WHERE DOC_NUM = p_doc_num;
    COMMIT;
END;
/

-- ============================================================
-- بروسيجر إدخال رأس مستند جديد مع حفظ تاريخ الصرف (الشهر المختار)
-- ============================================================
CREATE OR REPLACE PROCEDURE ARMYINV.SP_INSERT_ENTRY_DOCUMENT (
    P_DOC_NUM         IN NUMBER,
    P_GUR_NUM         IN NUMBER,
    P_BILL_NUM        IN NUMBER,
    P_DOC_DATE        IN DATE,
    P_SUPPLIER_NUM    IN NUMBER,
    P_USER_NAME       IN VARCHAR2,
    P_STORE_NUM       IN NUMBER DEFAULT NULL
) AS
BEGIN
    INSERT INTO ARMYINV.ENTRY_DOCUMENT 
        (DOC_NUM, GUR_NUM, BILL_NUM, DOC_DATE, DOC_SUPPLIER_NUM, SARF_DATE, FLAG, FLAG2, USER_NAME)
    VALUES 
        (P_DOC_NUM, P_GUR_NUM, P_BILL_NUM, P_DOC_DATE, P_SUPPLIER_NUM, SYSDATE, 1, P_STORE_NUM, P_USER_NAME);
END;
/


CREATE OR REPLACE PROCEDURE ARMYINV.GET_DOC_ITEMS_BY_DOC_NO (
    p_doc_num IN  NUMBER,
    p_result   OUT SYS_REFCURSOR
)
AS
BEGIN
    OPEN p_result FOR
    SELECT
        D.ITEM_NUM,
        D.QUNT,
        D.CUNT_NUM,
        I.SHORT_NAME AS ITEM_NAME
    FROM ARMYINV.ENTRY_DOCUMENT H
    JOIN ARMYINV.DOC_ITEMS D
        ON D.DOC_NUM1 = H.DOC_NUM
    LEFT JOIN COMMDIV.ITEMS I
        ON I.ITEM_CODE = D.ITEM_NUM
    WHERE H.DOC_NUM = p_doc_num;
END;
/

CREATE OR REPLACE PROCEDURE ARMYINV.GET_INSPECT_ITEM_DTLS (
    p_doc_num IN NUMBER,
    p_item_num IN VARCHAR2,
    p_result OUT SYS_REFCURSOR
)
AS
BEGIN
    OPEN p_result FOR
        SELECT 
            D.ITEM_NUM,
            D.QUNT,
            D.CUNT_NUM,
            I.SHORT_NAME        AS ITEM_NAME,
            I.FULL_NAME         AS FULL_NAME,
            C.C_DESC            AS COUNTRY,
            ED.DOC_DATE,
            ED.BILL_NUM,
            CO.COMP_NAME,
            INSP.BATCH_NO,
            INSP.START_DATE,
            INSP.END_DATE,
            INSP.RESULT_DATE,
            INSP.PROVENANCE_COUNTRY,
            INSP.CHECK_NOTES,
            INSP.CHECK_QTY
        FROM ARMYINV.ENTRY_DOCUMENT ED
        JOIN ARMYINV.DOC_ITEMS D    ON D.DOC_NUM1 = (ED.DOC_NUM)
        LEFT JOIN COMMDIV.ITEMS I   ON I.ITEM_CODE = TO_CHAR(D.ITEM_NUM)
        LEFT JOIN COMMDIV.ITEM_COUNTRY_CODES C ON TO_CHAR(C.C_CODE) = D.CUNT_NUM
        LEFT JOIN COMMDIV.COMPANIES CO ON CO.COMP_CODE = ED.DOC_SUPPLIER_NUM
        JOIN (
            SELECT 
                CHK.BATCH_NO,
                CHK.START_DATE,
                CHK.END_DATE,
                CHK.RESULT_DATE,
                CHK.PROVENANCE_COUNTRY,
                CHK.CHECK_NOTES,
                CHK.CHECK_QTY,
                DTL.ITEMNO
            FROM COMMDIV.STORE_CHECK_ITEMS_DTL DTL
            JOIN COMMDIV.STORE_CHECK_ITEMS_CHECK_DTL CHK
              ON CHK.SEQ_DTL = DTL.SEQ AND CHK.CAPTURE_NO = DTL.CAPTURENO
            WHERE DTL.SEQ = (
                SELECT MAX(SEQ) 
                FROM COMMDIV.STORE_CHECK_ITEMS_DTL 
                WHERE ITEMNO = p_item_num
            )
        ) INSP ON INSP.ITEMNO = TO_CHAR(D.ITEM_NUM)
        WHERE ED.DOC_NUM = p_doc_num
          AND D.ITEM_NUM = p_item_num;
END;
/

-- ============================================================
-- قائمة المستندات المعتمدة (FLAG = 3) للمستخدم الثالث
-- ============================================================
CREATE OR REPLACE PROCEDURE ARMYINV.GET_APPROVED_DOCUMENT_LIST (
    p_result OUT SYS_REFCURSOR
)
AS
BEGIN
    OPEN p_result FOR
        SELECT ED.DOC_NUM,
               ED.GUR_NUM,
               ED.BILL_NUM,
               C.COMP_NAME,
               ED.DOC_DATE,
               ED.SER,
               ED.NOTE,
               ED.REC_USER
          FROM ARMYINV.ENTRY_DOCUMENT ED
          JOIN COMMDIV.COMPANIES C ON ED.DOC_SUPPLIER_NUM = C.COMP_CODE
         WHERE ED.FLAG = 3
         ORDER BY ED.DOC_DATE DESC;
END;
/

-- ============================================================
-- بيانات ضبط لجنة الاستلام الكاملة لمستند واحد
-- ============================================================
-- ⚠️ متطلّب صلاحية (نفّذه بمستخدم commdiv مرة واحدة قبل هذا البروسيجر):
--   البروسيجر definer-rights بمالك ARMYINV، وأُضيف له STORE_CHECK_ITEMS_HD
--   لجلب اتفاقية المعاينة AGGNO — لذا يحتاج ARMYINV صلاحية SELECT عليه:
--     GRANT SELECT ON COMMDIV.STORE_CHECK_ITEMS_HD TO ARMYINV;
-- ============================================================
CREATE OR REPLACE PROCEDURE ARMYINV.GET_COMMITTEE_REPORT (
    p_doc_num IN NUMBER,
    p_result  OUT SYS_REFCURSOR
)
AS
BEGIN
    OPEN p_result FOR
     SELECT
            ED.DOC_NUM,
            -- رقم الاتفاقية = اتفاقية المعاينة (STORE_CHECK_ITEMS_HD.AGGNO) لا GUR_NUM للوثيقة
            -- ليتطابق مع نموذج المعاينة SP_GET_REPORT_ITEMS_DOC (قرار المستخدم 2026-07-08).
            -- بديل: عند غياب معاينة للمادة نُبقي GUR_NUM حتى لا يظهر فارغاً.
            NVL(TO_CHAR(H.AGGNO), TO_CHAR(ED.GUR_NUM)) AS GUR_NUM,
            ED.BILL_NUM,
            ED.DOC_DATE,
            ED.SER AS "تاريخ الصرف للتوريد المباشر",
            ED.SARF_DATE,
            ED.NOTE,
            ED.FLAG2 AS STORE_NUM,
            NVL(ED.IS_AQABA, 0) AS IS_AQABA,   -- علم العقبة: 1 خاص للعقبة، 0 عادي
            CO.COMP_NAME,
            ED.DOC_SUPPLIER_NUM AS COMP_CODE,  -- رمز الشركة الموردة
            AG.AGRMNT_END_DATE,
            DI.ITEM_NUM,
            IT.SHORT_NAME       AS ITEM_NAME,
            CC.C_DESC           AS COUNTRY_NAME,
            DI.QUNT,
            DI.PRICE,
            -- سعر الشراء الإفرادي من اتفاقية المعاينة (AGREEMENT_ITEMS) + إجماليه
            NVL(AGI.ITEM_PURCAHSE_PRICE, 0)             AS PURCHASE_PRICE,
            ROUND(DI.QUNT * NVL(AGI.ITEM_PURCAHSE_PRICE, 0), 3) AS TOTAL_PURCHASE,
            -- نسبة الضريبة للمادة (كنسبة، مثل 16) من ITEM_PRICE حسب علم العقبة IS_AQABA
            -- (عقبة IS_AQABA=1 → ITEM_PRICE_TYPE=8 ، عادي → <>8) — نفس منطق GET_HIST_TRAN_SUMMARY1
            NVL(IP.ITEM_SALE_TAX, 0)                    AS ITEM_SALE_TAX,
            -- قيمة الضريبة المحسوبة لكل مادة (السعر شامل الضريبة): (NET/(1+rate))*rate
            ROUND(
                ( (DI.QUNT * DI.PRICE) / (1 + NVL(IP.ITEM_SALE_TAX,0)/100) )
                * (NVL(IP.ITEM_SALE_TAX,0)/100)
            , 3)                                        AS TAX_AMOUNT,
            -- الصافي لكل مادة (بعد استخراج الضريبة): NET/(1+rate)
            ROUND(
                (DI.QUNT * DI.PRICE) / (1 + NVL(IP.ITEM_SALE_TAX,0)/100)
            , 3)                                        AS NET_AFTER_TAX,
            DTL.BATCH_NO,
            CHK.START_DATE,
            CHK.END_DATE,
            ROUND((CHK.END_DATE - CHK.START_DATE)/360 ) AS ITEM_AGE,
            SYSDATE  "تاريخ الضبط",
            CHK.ENTER_DATE      AS INSPECT_DATE,
            DTL.RESULT_BOOKNO,
            DTL.RESULT_NOTE,
            CHK.PROVENANCE_COUNTRY,
            CHK.CHECK_NOTES,
            DTL.TEST_RESULT,
            DTL.RESULT
        FROM ARMYINV.ENTRY_DOCUMENT ED
        JOIN COMMDIV.COMPANIES CO
            ON CO.COMP_CODE = ED.DOC_SUPPLIER_NUM
        JOIN ARMYINV.DOC_ITEMS DI
            ON DI.DOC_NUM1 = ED.DOC_NUM
        LEFT JOIN COMMDIV.ITEMS IT
            ON IT.ITEM_CODE = TO_CHAR(DI.ITEM_NUM)
        LEFT JOIN COMMDIV.ITEM_COUNTRY_CODES CC
            ON TO_CHAR(CC.C_CODE) = IT.COUNTRY_CODE
        -- سعر المادة لجلب نسبة الضريبة؛ نوع السعر حسب علم العقبة للوثيقة
        LEFT JOIN COMMDIV.ITEM_PRICE IP
            ON IP.ITEM_CODE = IT.ITEM_CODE
           AND ( (NVL(ED.IS_AQABA,0) = 1 AND IP.ITEM_PRICE_TYPE = 8)
              OR (NVL(ED.IS_AQABA,0) = 0 AND IP.ITEM_PRICE_TYPE <> 8) )
         JOIN COMMDIV.STORE_CHECK_ITEMS_DTL DTL
            ON DTL.ITEMNO = TO_CHAR(DI.ITEM_NUM)
            AND DTL.SEQ = (
                SELECT MAX(SEQ2.SEQ)
                FROM COMMDIV.STORE_CHECK_ITEMS_DTL SEQ2
                WHERE SEQ2.ITEMNO = TO_CHAR(DI.ITEM_NUM)
            )
        -- رأس المعاينة لجلب اتفاقيتها الصحيحة AGGNO
        LEFT JOIN COMMDIV.STORE_CHECK_ITEMS_HD H
            ON H.CAPTURENO = DTL.CAPTURENO
        -- الاتفاقية تُربط على اتفاقية المعاينة H.AGGNO (لا GUR_NUM)
        LEFT JOIN COMMDIV.AGREEMENTS AG
            ON TO_CHAR(AG.AGRMNT_NO) = TO_CHAR(H.AGGNO)
        -- سعر الشراء الإفرادي من بند الاتفاقية (اتفاقية المعاينة + المادة)
        LEFT JOIN COMMDIV.AGREEMENT_ITEMS AGI
            ON TO_CHAR(AGI.AGRMNT_NO) = TO_CHAR(H.AGGNO)
           AND AGI.ITEM_CODE = TO_CHAR(DI.ITEM_NUM)
        LEFT JOIN COMMDIV.STORE_CHECK_ITEMS_CHECK_DTL CHK
            ON CHK.SEQ_DTL = DTL.SEQ
            AND CHK.CAPTURE_NO = DTL.CAPTURENO
        WHERE ED.DOC_NUM = p_doc_num
        ORDER BY DI.ITEM_NUM;
END;
/

-- ============================================================
-- بروسيجر الاستعلام المجمع عن حركات المستودع حسب المورد والاتفاقية
-- ============================================================
CREATE OR REPLACE PROCEDURE ARMYINV.GET_HIST_TRAN_SUMMARY1 (
    p_date_from   IN  DATE,
    p_date_to     IN  DATE,
    p_store       IN  NUMBER,
    p_company     IN  NUMBER,
    p_result      OUT SYS_REFCURSOR
)
AS
BEGIN
OPEN p_result FOR
WITH HT_DATA AS (
    SELECT 
        HT.HIS_STNO,
        HT.HIS_PRICE,
        HT.HIS_QTY,
        HT.HIS_LABQT,
        HT.HIS_ENTER_DATE,
        SUBSTR(HT.HIS_DOCID, 1, 2) AS DOC_TYPE
    FROM ARMYINV.HIST_TRAN HT
    WHERE HT.HIS_ENTER_DATE >= p_date_from
      AND HT.HIS_ENTER_DATE <  p_date_to
      AND HT.HIS_STORE = CASE WHEN p_store = 1000 THEN 17 ELSE p_store END 
),
AGGREGATED_DATA AS (
    SELECT
        HT.HIS_STNO,
        HT.HIS_PRICE,
        SUM(CASE 
            WHEN HT.DOC_TYPE = 'G1' THEN HT.HIS_QTY
            WHEN HT.DOC_TYPE = 'F1' THEN -HT.HIS_QTY
            ELSE 0
        END) AS TOTAL_QTY,
        MAX(HT.HIS_LABQT) AS HIS_LABQT,
        MAX(HT.HIS_ENTER_DATE) AS MAX_DATE,
        MAX(HT.DOC_TYPE) AS DOC_TYPE
    FROM HT_DATA HT
    GROUP BY HT.HIS_STNO, HT.HIS_PRICE
),
BASE AS (
    SELECT
        NULL AS HIS_UNIT,
        NULL AS HIS_VOUCHER,
        AD.HIS_STNO,
        ARMYGEN.GetDesc1(100, AD.HIS_STNO)                    AS ITEM_DESC,
        AD.HIS_PRICE,
        AD.TOTAL_QTY                                          AS HIS_QTY,
        AD.HIS_LABQT,
        AD.MAX_DATE                                           AS HIS_ENTER_DATE,
        AD.DOC_TYPE,
        (
            SELECT MAX(AGR.AGRMNT_NO)
            FROM COMMDIV.AGREEMENT_ITEMS AGITM
            JOIN COMMDIV.AGREEMENTS AGR ON AGR.AGRMNT_NO = AGITM.AGRMNT_NO
            WHERE AGITM.ITEM_CODE = AD.HIS_STNO
              AND AGR.AGRMNT_COMP_CODE = p_company
              AND AD.MAX_DATE BETWEEN AGR.AGRMNT_START_DATE AND AGR.AGRMNT_END_DATE
        )                                                      AS AGRMNT_NO,
        CC.C_DESC                                              AS COUNTRY_DESC,
        NVL(IP.ITEM_SALE_TAX, 0) / 100                        AS ITEM_SALE_TAX,
        (AD.TOTAL_QTY * AD.HIS_PRICE)                          AS NET_VALUE
    FROM AGGREGATED_DATA AD
    LEFT JOIN COMMDIV.ITEMS I ON I.ITEM_CODE = AD.HIS_STNO
    LEFT JOIN COMMDIV.ITEM_COUNTRY_CODES CC ON CC.C_CODE = I.COUNTRY_CODE
    LEFT JOIN COMMDIV.ITEM_PRICE IP ON IP.ITEM_CODE = I.ITEM_CODE AND IP.ITEM_PRICE_TYPE <> 8
    WHERE AD.TOTAL_QTY <> 0 
      AND EXISTS (
        SELECT 1
        FROM COMMDIV.AGREEMENT_ITEMS AGITM
        JOIN COMMDIV.AGREEMENTS AGR ON AGR.AGRMNT_NO = AGITM.AGRMNT_NO
        WHERE AGITM.ITEM_CODE = AD.HIS_STNO
          AND AGR.AGRMNT_COMP_CODE = p_company
          AND AD.MAX_DATE BETWEEN AGR.AGRMNT_START_DATE AND AGR.AGRMNT_END_DATE
    )
)
SELECT
    HIS_UNIT,             HIS_VOUCHER,      HIS_STNO, 
    ITEM_DESC,            HIS_PRICE,        HIS_QTY, 
    HIS_LABQT,            HIS_ENTER_DATE,   DOC_TYPE, 
    AGRMNT_NO,            COUNTRY_DESC,     ITEM_SALE_TAX, 
    NET_VALUE,
    ROUND(NET_VALUE / (1 + NVL(ITEM_SALE_TAX, 0)), 3)          AS NET_VALUE_AFTER_TAX,
    ROUND((NET_VALUE / (1 + NVL(ITEM_SALE_TAX, 0))) * NVL(ITEM_SALE_TAX, 0), 3) AS TAX_AMOUNT
FROM BASE;
END;
/

