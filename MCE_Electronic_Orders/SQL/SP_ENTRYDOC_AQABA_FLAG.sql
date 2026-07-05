-- =====================================================================
-- تمييز مستند إدخال العقبة عن عمّان (نفس المستودع/الشركة/الشهر، أسعار مختلفة)
-- المشكلة: شرط NOT EXISTS في GET_HIST_TRAN_SUMMARY1 كان يُخفي مواد العقبة
--          إذا سبق حفظ مستند عمّان لنفس المادة/الشركة/الشهر (والعكس)، لأنه
--          لا يميّز الوحدتين. الحل: عمود جديد IS_AQABA يميّز المستند + مطابقته
--          في شرط الإخفاء بحيث لا يُخفي مستندُ إحدى الوحدتين موادَ الأخرى.
-- الوحدة:   IS_AQABA = 1 => العقبة (وحدة 507) ، 0 => عمّان (الافتراضي)
-- =====================================================================

-- 1) إضافة العمود الجديد (افتراضي 0 = عمّان). المستندات القديمة تبقى NULL/0 = عمّان.
--    نُغلّفها لتفادي الخطأ إن كان العمود موجوداً مسبقاً (تشغيل الملف مرتين).
DECLARE
    v_exists NUMBER;
BEGIN
    SELECT COUNT(*) INTO v_exists
      FROM ALL_TAB_COLUMNS
     WHERE OWNER = 'ARMYINV' AND TABLE_NAME = 'ENTRY_DOCUMENT' AND COLUMN_NAME = 'IS_AQABA';

    IF v_exists = 0 THEN
        EXECUTE IMMEDIATE 'ALTER TABLE ARMYINV.ENTRY_DOCUMENT ADD (IS_AQABA NUMBER DEFAULT 0)';
    END IF;
END;
/

-- 2) SP_INSERT_ENTRY_DOCUMENT: إضافة بارامتر P_IS_AQABA وتخزينه في العمود الجديد.
--    (مبني على النسخة الفعلية على القاعدة: فيها P_SER و P_BILL_IMAGE و SARF_DATE=SYSDATE)
CREATE OR REPLACE PROCEDURE ARMYINV.SP_INSERT_ENTRY_DOCUMENT (
    P_DOC_NUM         IN NUMBER,
    P_GUR_NUM         IN NUMBER,
    P_BILL_NUM        IN NUMBER,
    P_DOC_DATE        IN DATE,
    P_SER             IN VARCHAR2,
    P_SUPPLIER_NUM    IN NUMBER,
    P_STORE_NUM       IN NUMBER,
    P_USER_NAME       IN VARCHAR2,
    P_BILL_IMAGE      IN BLOB   DEFAULT NULL,
    P_IS_AQABA        IN NUMBER DEFAULT 0
) AS
BEGIN
    INSERT INTO ARMYINV.ENTRY_DOCUMENT
        (DOC_NUM, GUR_NUM, BILL_NUM, DOC_DATE, SER, SARF_DATE,
         DOC_SUPPLIER_NUM, FLAG2, FLAG, USER_NAME, BILL_IMAGE, IS_AQABA)
    VALUES
        (P_DOC_NUM, P_GUR_NUM, P_BILL_NUM, P_DOC_DATE, P_SER, SYSDATE,
         P_SUPPLIER_NUM, P_STORE_NUM, 1, P_USER_NAME, P_BILL_IMAGE, NVL(P_IS_AQABA, 0));
END;
/

-- 3) GET_HIST_TRAN_SUMMARY1: شرط NOT EXISTS يطابق الوحدة (IS_AQABA) أيضاً.
--    p_unit = 1 => العقبة ، غير ذلك => عمّان. نطابق NVL(ED.IS_AQABA,0) مع علم الاستعلام.
--    (المستندات القديمة IS_AQABA=NULL تُعامَل كعمّان عبر NVL(...,0)).
CREATE OR REPLACE PROCEDURE ARMYINV.GET_HIST_TRAN_SUMMARY1 (
    p_date_from   IN     DATE,
    p_date_to     IN     DATE,
    p_store       IN     NUMBER,
    p_company     IN     NUMBER,
    p_unit        IN     NUMBER DEFAULT 0,
    p_result         OUT SYS_REFCURSOR)
AS
    v_is_aqaba NUMBER := CASE WHEN p_unit = 1 THEN 1 ELSE 0 END; -- علم الوحدة لمطابقة الإخفاء
BEGIN
    IF p_unit = 0 THEN
        OPEN p_result FOR
            WITH
                HT_DATA
                AS
                    (SELECT HT.HIS_UNIT, HT.HIS_STNO, HT.HIS_VOUCHER, HT.HIS_PRICE, HT.HIS_QTY, HT.HIS_LABQT, HT.HIS_ENTER_DATE,
                            SUBSTR (HT.HIS_DOCID, 1, 2)     AS DOC_TYPE
                       FROM ARMYINV.HIST_TRAN HT
                      WHERE     HT.HIS_ENTER_DATE >= p_date_from AND HT.HIS_UNIT <> '507'
                            AND HT.HIS_ENTER_DATE < p_date_to
                            AND HT.HIS_STORE = CASE WHEN p_store = 1000 THEN 17 ELSE p_store END
                            AND NOT EXISTS
                                    (SELECT 1
                                       FROM ARMYINV.DOC_ITEMS  DI
                                            JOIN ARMYINV.ENTRY_DOCUMENT ED ON DI.DOC_NUM1 = ED.DOC_NUM
                                      WHERE     DI.ITEM_NUM = HT.HIS_STNO
                                            AND ED.DOC_SUPPLIER_NUM = p_company
                                            AND ED.ser = TO_CHAR (p_date_from, 'MM/YYYY')
                                            AND NVL (ED.IS_AQABA, 0) = v_is_aqaba)),
                AGGREGATED_DATA
                AS
                    (  SELECT HT.HIS_STNO,
                              MAX (HT.HIS_PRICE) AS ACTUAL_PRICE,
                              SUM (CASE WHEN HT.DOC_TYPE = 'G1' THEN HT.HIS_QTY WHEN HT.DOC_TYPE = 'F1' THEN -HT.HIS_QTY ELSE 0 END) AS TOTAL_QTY,
                              MAX (HT.HIS_LABQT) AS HIS_LABQT, MAX (HT.HIS_ENTER_DATE) AS MAX_DATE, MAX (HT.DOC_TYPE) AS DOC_TYPE
                         FROM HT_DATA HT
                     GROUP BY HT.HIS_STNO),
                BASE
                AS
                    (SELECT NULL AS HIS_UNIT,
                            NULL AS HIS_VOUCHER,
                            AD.HIS_STNO, ARMYGEN.GetDesc1 (100, AD.HIS_STNO) AS ITEM_DESC,
                            AD.ACTUAL_PRICE AS HIS_PRICE, AD.TOTAL_QTY AS HIS_QTY, AD.HIS_LABQT, AD.MAX_DATE AS HIS_ENTER_DATE, AD.DOC_TYPE,
                            (SELECT MAX (AGR.AGRMNT_NO)
                               FROM COMMDIV.AGREEMENT_ITEMS  AGITM
                                    JOIN COMMDIV.AGREEMENTS AGR ON AGR.AGRMNT_NO = AGITM.AGRMNT_NO
                              WHERE     AGITM.ITEM_CODE = AD.HIS_STNO AND AGR.AGRMNT_COMP_CODE = p_company
                                    AND AD.MAX_DATE BETWEEN AGR.AGRMNT_START_DATE AND AGR.AGRMNT_END_DATE) AS AGRMNT_NO,
                            CC.C_DESC AS COUNTRY_DESC, NVL (IP.ITEM_SALE_TAX, 0) / 100 AS ITEM_SALE_TAX, (AD.TOTAL_QTY * AD.ACTUAL_PRICE) AS NET_VALUE
                       FROM AGGREGATED_DATA  AD
                            LEFT JOIN COMMDIV.ITEMS I ON I.ITEM_CODE = AD.HIS_STNO
                            LEFT JOIN COMMDIV.ITEM_COUNTRY_CODES CC ON CC.C_CODE = I.COUNTRY_CODE
                            LEFT JOIN COMMDIV.ITEM_PRICE IP ON IP.ITEM_CODE = I.ITEM_CODE AND IP.ITEM_PRICE_TYPE <> 8
                      WHERE     AD.TOTAL_QTY <> 0
                            AND EXISTS
                                    (SELECT 1
                                       FROM COMMDIV.AGREEMENT_ITEMS  AGITM
                                            JOIN COMMDIV.AGREEMENTS AGR ON AGR.AGRMNT_NO = AGITM.AGRMNT_NO
                                      WHERE     AGITM.ITEM_CODE = AD.HIS_STNO AND AGR.AGRMNT_COMP_CODE = p_company
                                            AND AD.MAX_DATE BETWEEN AGR.AGRMNT_START_DATE AND AGR.AGRMNT_END_DATE))
              SELECT HIS_UNIT, HIS_VOUCHER, HIS_STNO, ITEM_DESC, HIS_PRICE, HIS_QTY, HIS_LABQT, HIS_ENTER_DATE, DOC_TYPE, AGRMNT_NO, COUNTRY_DESC, ITEM_SALE_TAX, NET_VALUE,
                     ROUND (NET_VALUE / (1 + NVL (ITEM_SALE_TAX, 0)), 3) AS NET_VALUE_AFTER_TAX,
                     ROUND ((NET_VALUE / (1 + NVL (ITEM_SALE_TAX, 0))) * NVL (ITEM_SALE_TAX, 0), 3) AS TAX_AMOUNT
                FROM BASE
            ORDER BY HIS_STNO;
    ELSE
        OPEN p_result FOR
            WITH
                HT_DATA
                AS
                    (SELECT HT.HIS_UNIT, HT.HIS_STNO, HT.HIS_VOUCHER, HT.HIS_COST, HT.HIS_QTY, HT.HIS_LABQT, HT.HIS_ENTER_DATE,
                            SUBSTR (HT.HIS_DOCID, 1, 2)     AS DOC_TYPE
                       FROM ARMYINV.HIST_TRAN HT
                      WHERE     HT.HIS_ENTER_DATE >= p_date_from AND HT.HIS_UNIT = '507'
                            AND HT.HIS_ENTER_DATE < p_date_to
                            AND HT.HIS_STORE = CASE WHEN p_store = 1000 THEN 17 ELSE p_store END
                            AND NOT EXISTS
                                    (SELECT 1
                                       FROM ARMYINV.DOC_ITEMS  DI
                                            JOIN ARMYINV.ENTRY_DOCUMENT ED ON DI.DOC_NUM1 = ED.DOC_NUM
                                      WHERE     DI.ITEM_NUM = HT.HIS_STNO
                                            AND ED.DOC_SUPPLIER_NUM = p_company
                                            AND ED.ser = TO_CHAR (p_date_from, 'MM/YYYY')
                                            AND NVL (ED.IS_AQABA, 0) = v_is_aqaba)),
                AGGREGATED_DATA
                AS
                    (  SELECT HT.HIS_STNO,
                              MAX (HT.HIS_COST) AS ACTUAL_PRICE,
                              SUM (CASE WHEN HT.DOC_TYPE = 'G1' THEN HT.HIS_QTY WHEN HT.DOC_TYPE = 'F1' THEN -HT.HIS_QTY ELSE 0 END) AS TOTAL_QTY,
                              MAX (HT.HIS_LABQT) AS HIS_LABQT, MAX (HT.HIS_ENTER_DATE) AS MAX_DATE, MAX (HT.DOC_TYPE) AS DOC_TYPE
                         FROM HT_DATA HT
                     GROUP BY HT.HIS_STNO),
                BASE
                AS
                    (SELECT NULL AS HIS_UNIT,
                            NULL AS HIS_VOUCHER,
                            AD.HIS_STNO, ARMYGEN.GetDesc1 (100, AD.HIS_STNO) AS ITEM_DESC,
                            AD.ACTUAL_PRICE AS HIS_PRICE, AD.TOTAL_QTY AS HIS_QTY, AD.HIS_LABQT, AD.MAX_DATE AS HIS_ENTER_DATE, AD.DOC_TYPE,
                            (SELECT MAX (AGR.AGRMNT_NO)
                               FROM COMMDIV.AGREEMENT_ITEMS  AGITM
                                    JOIN COMMDIV.AGREEMENTS AGR ON AGR.AGRMNT_NO = AGITM.AGRMNT_NO
                              WHERE     AGITM.ITEM_CODE = AD.HIS_STNO AND AGR.AGRMNT_COMP_CODE = p_company
                                    AND AD.MAX_DATE BETWEEN AGR.AGRMNT_START_DATE AND AGR.AGRMNT_END_DATE) AS AGRMNT_NO,
                            CC.C_DESC AS COUNTRY_DESC, NVL (IP.ITEM_SALE_TAX, 0) / 100 AS ITEM_SALE_TAX, (AD.TOTAL_QTY * AD.ACTUAL_PRICE) AS NET_VALUE
                       FROM AGGREGATED_DATA  AD
                            LEFT JOIN COMMDIV.ITEMS I ON I.ITEM_CODE = AD.HIS_STNO
                            LEFT JOIN COMMDIV.ITEM_COUNTRY_CODES CC ON CC.C_CODE = I.COUNTRY_CODE
                            LEFT JOIN COMMDIV.ITEM_PRICE IP ON IP.ITEM_CODE = I.ITEM_CODE AND IP.ITEM_PRICE_TYPE = 8
                      WHERE     AD.TOTAL_QTY <> 0
                            AND EXISTS
                                    (SELECT 1
                                       FROM COMMDIV.AGREEMENT_ITEMS  AGITM
                                            JOIN COMMDIV.AGREEMENTS AGR ON AGR.AGRMNT_NO = AGITM.AGRMNT_NO
                                      WHERE     AGITM.ITEM_CODE = AD.HIS_STNO AND AGR.AGRMNT_COMP_CODE = p_company
                                            AND AD.MAX_DATE BETWEEN AGR.AGRMNT_START_DATE AND AGR.AGRMNT_END_DATE))
              SELECT HIS_UNIT, HIS_VOUCHER, HIS_STNO, ITEM_DESC, HIS_PRICE, HIS_QTY, HIS_LABQT, HIS_ENTER_DATE, DOC_TYPE, AGRMNT_NO, COUNTRY_DESC, ITEM_SALE_TAX, NET_VALUE,
                     ROUND (NET_VALUE / (1 + NVL (ITEM_SALE_TAX, 0)), 3) AS NET_VALUE_AFTER_TAX,
                     ROUND ((NET_VALUE / (1 + NVL (ITEM_SALE_TAX, 0))) * NVL (ITEM_SALE_TAX, 0), 3) AS TAX_AMOUNT
                FROM BASE
            ORDER BY HIS_STNO;
    END IF;
END;
/

-- 4) منح الصلاحيات لمستخدم التطبيق (الماستر يتصل بـ commdiv)
--    ملاحظة: الشاشة تعمل أصلاً على الماستر، أي المنح لـ commdiv قائم. هذه الأسطر
--    احتياطية لضمان بقاء EXECUTE بعد CREATE OR REPLACE. نفّذها بمالك ARMYINV.
GRANT EXECUTE ON ARMYINV.SP_INSERT_ENTRY_DOCUMENT TO commdiv;
GRANT EXECUTE ON ARMYINV.GET_HIST_TRAN_SUMMARY1  TO commdiv;
