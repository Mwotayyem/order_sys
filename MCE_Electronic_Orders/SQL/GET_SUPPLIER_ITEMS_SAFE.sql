CREATE OR REPLACE PROCEDURE COMMDIV.GET_SUPPLIER_ITEMS (
    p_supplier_no IN NUMBER,
    p_store_no IN VARCHAR2,
    p_market_no IN VARCHAR2,
    p_cursor OUT SYS_REFCURSOR
)
AS
    v_allow_expired_agreement NUMBER := 0;
BEGIN
    -- السماح بالاتفاقيات المنتهية لجميع المستودعات ما عدا 17 و 1000 و 0
    IF NVL(NULLIF(LTRIM(TRIM(p_store_no), '0'), ''), '0') NOT IN ('0', '17', '1000') THEN
        v_allow_expired_agreement := 1;
    END IF;

    OPEN p_cursor FOR
    WITH supplier_items AS (
        -- استخدام TO_CHAR لمنع ORA-01722
        SELECT DISTINCT TO_CHAR(sf.SYS_MINOR) AS ITEM_CODE, sf.SYS_DESC AS ITEM_NAME
        FROM ARMYGEN.SYSTEMF sf
        WHERE sf.SYS_MAJOR = 100
          AND TO_CHAR(sf.SYS_MINOR) IN (
              SELECT DISTINCT TO_CHAR(rf1.RF1_STNO)
              FROM ARMYINV.REQ_FOLLOW1 rf1
              INNER JOIN ARMYINV.MASTER_REQ mr ON mr.REQ_LINKNO = rf1.RF1_LINKNO
              WHERE (v_allow_expired_agreement = 1 OR trunc(mr.REQ_ENDATE) >= trunc(SYSDATE))
                AND mr.REQ_SUPPLIER = p_supplier_no
          )
    ),
    item_barcode_check AS (
        SELECT DISTINCT TO_CHAR(ibc.ITEM_NO) AS ITEM_NO, si.ITEM_CODE, si.ITEM_NAME
        FROM VOUCHER.ITEM_BARCODE ibc
        INNER JOIN supplier_items si ON (TO_CHAR(ibc.ITEM_BAR) = si.ITEM_CODE OR TO_CHAR(ibc.ITEM_NO) = si.ITEM_CODE)
    ),
    agreements_data AS (
        SELECT DISTINCT
            si.ITEM_CODE,
            i.SHORT_NAME AS SYS_DESC,
            MAX(ag.AGRMNT_NO) AS AGRMNT_NO
        FROM supplier_items si
        INNER JOIN COMMDIV.AGREEMENT_ITEMS ai ON TO_CHAR(ai.ITEM_CODE) = si.ITEM_CODE
        INNER JOIN COMMDIV.AGREEMENTS ag ON ag.AGRMNT_NO = ai.AGRMNT_NO
        INNER JOIN COMMDIV.ITEMS i ON TO_CHAR(i.ITEM_CODE) = TO_CHAR(ai.ITEM_CODE)
        WHERE ag.AGRMNT_COMP_CODE = p_supplier_no
          AND (v_allow_expired_agreement = 1 OR trunc(ag.AGRMNT_END_DATE) >= trunc(SYSDATE))
          AND ag.STATUS = 1
        GROUP BY si.ITEM_CODE, i.SHORT_NAME
    ),
    master_store_data AS (
        SELECT DISTINCT
            si.ITEM_CODE,
            ms.MSS_CQTY,
            ms.MSS_PRICE,
            ms.MSS_STORE,
            ms.MSS_EXDATE,
            ms.MSS_CAP,
            ms.MSS_UI
        FROM supplier_items si
        INNER JOIN ARMYINV.MASTER_STORE ms ON TO_CHAR(ms.MSS_STNO) = si.ITEM_CODE
        WHERE TO_CHAR(ms.MSS_STORE) = TRIM(p_store_no)
          AND TO_CHAR(ms.MSS_STNO) <> '11033778'
          AND NVL(ms.MSS_CQTY, 0) >= 0
          AND (ms.MSS_STOP IS NULL OR TRIM(UPPER(ms.MSS_STOP)) <> 'S')
    ),
    store_details AS (
        SELECT DISTINCT
            si.ITEM_CODE,
            ms.MSS_STOP,
            ip.ITEM_SALE_PRICE AS AQABA_PRICE,
            ms.MSS_CQTY,
            ROW_NUMBER() OVER (PARTITION BY si.ITEM_CODE ORDER BY ms.MSS_STOP DESC) AS rn
        FROM supplier_items si
        INNER JOIN ARMYINV.MASTER_STORE ms ON TO_CHAR(ms.MSS_STNO) = si.ITEM_CODE
        INNER JOIN COMMDIV.ITEM_PRICE ip ON TO_CHAR(ip.ITEM_CODE) = si.ITEM_CODE
                                           AND ip.ITEM_PRICE_TYPE = 8
        WHERE TO_CHAR(ms.MSS_STORE) = TRIM(p_store_no)
          AND (ms.MSS_STOP IS NULL OR TRIM(UPPER(ms.MSS_STOP)) <> 'S')
    ),
    agreement_end_date AS (
        SELECT DISTINCT
            si.ITEM_CODE,
            mr.REQ_ENDATE
        FROM supplier_items si
        INNER JOIN (
            SELECT
                TO_CHAR(rf1.RF1_STNO) AS RF1_STNO,
                MAX(rf1.RF1_LINKNO) AS MAX_LINKNO
            FROM ARMYINV.REQ_FOLLOW1 rf1
            GROUP BY TO_CHAR(rf1.RF1_STNO)
        ) max_req ON max_req.RF1_STNO = si.ITEM_CODE
        INNER JOIN ARMYINV.MASTER_REQ mr ON mr.REQ_LINKNO = max_req.MAX_LINKNO
        WHERE (v_allow_expired_agreement = 1 OR trunc(mr.REQ_ENDATE) >= trunc(SYSDATE))
    ),
    moh_data AS (
        SELECT DISTINCT
            si.ITEM_CODE,
            NVL(MAX(TO_CHAR(moh.J_EXDATE, 'DD-MM-YYYY')), TO_CHAR(SYSDATE, 'DD-MM-YYYY')) AS MOH_DATE,
            NVL(MAX(moh.J_NNN), 0) AS JNN
        FROM supplier_items si
        INNER JOIN agreements_data ad ON ad.ITEM_CODE = si.ITEM_CODE
        -- استخدم TO_CHAR لمنع ORA-01722 مع الجدول JEHADJ.MOH
        INNER JOIN JEHADJ.MOH moh ON TO_CHAR(moh.SYS_MINOR) = si.ITEM_CODE
        WHERE (v_allow_expired_agreement = 1 OR TRUNC(moh.J_EXDATE) >= TRUNC(SYSDATE))
          AND TO_CHAR(moh.J_LINLKNO) = TO_CHAR(ad.AGRMNT_NO)
        GROUP BY si.ITEM_CODE
    ),
    supplier_check AS (
        SELECT DISTINCT
            si.ITEM_CODE,
            mr.REQ_SUPPLIER
        FROM supplier_items si
        INNER JOIN (
            SELECT
                TO_CHAR(rf1.RF1_STNO) AS RF1_STNO,
                MAX(mr.REQ_ENDATE) AS MAX_ENDATE
            FROM ARMYINV.REQ_FOLLOW1 rf1
            INNER JOIN ARMYINV.MASTER_REQ mr ON mr.REQ_LINKNO = rf1.RF1_LINKNO
            WHERE rf1.RF1_FLAG IS NULL
            GROUP BY TO_CHAR(rf1.RF1_STNO)
        ) max_dates ON max_dates.RF1_STNO = si.ITEM_CODE
        INNER JOIN ARMYINV.REQ_FOLLOW1 rf1 ON TO_CHAR(rf1.RF1_STNO) = si.ITEM_CODE
        INNER JOIN ARMYINV.MASTER_REQ mr ON mr.REQ_LINKNO = rf1.RF1_LINKNO
        WHERE mr.REQ_ENDATE = max_dates.MAX_ENDATE
          AND mr.REQ_SUPPLIER = p_supplier_no
          AND rf1.RF1_FLAG IS NULL
    ),
    hist_voucher_check AS (
        SELECT DISTINCT
            si.ITEM_CODE
        FROM supplier_items si
        INNER JOIN ARMYINV.HIST_TRAN ht ON TO_CHAR(ht.HIS_STNO) = si.ITEM_CODE
        WHERE TO_CHAR(ht.HIS_UNIT) = TRIM(p_market_no)
          AND TO_CHAR(ht.HIS_ENTER_DATE, 'YYYY') = TO_CHAR(SYSDATE, 'YYYY')
    ),
    special_item_store AS (
        SELECT DISTINCT
            '11033778' AS ITEM_CODE,
            ms.MSS_CQTY,
            ms.MSS_PRICE,
            ms.MSS_STORE,
            ms.MSS_EXDATE,
            ms.MSS_CAP,
            ms.MSS_UI
        FROM ARMYINV.MASTER_STORE ms
        WHERE TO_CHAR(ms.MSS_STNO) = '11033778'
          AND TO_CHAR(ms.MSS_STORE) = TRIM(p_store_no)
          AND NVL(ms.MSS_CQTY, 0) >= 0
          AND (ms.MSS_STOP IS NULL OR TRIM(UPPER(ms.MSS_STOP)) <> 'S')
    )
    SELECT DISTINCT
        si.ITEM_CODE,
        si.ITEM_NAME,
        ibc.ITEM_NO AS BARCODE_ITEM_NO,
        ad.SYS_DESC AS AGREEMENT_DESC,
        ad.AGRMNT_NO,
        CASE
            WHEN si.ITEM_CODE <> '11033778' THEN msd.MSS_CQTY
            ELSE sis.MSS_CQTY
        END AS TRN_BQTY,
        CASE
            WHEN si.ITEM_CODE <> '11033778' THEN msd.MSS_PRICE
            ELSE sis.MSS_PRICE
        END AS ITEM_SALE_PRICE,
        CASE
            WHEN si.ITEM_CODE <> '11033778' THEN msd.MSS_STORE
            ELSE sis.MSS_STORE
        END AS TRN_STORE,
        CASE
            WHEN si.ITEM_CODE <> '11033778' THEN msd.MSS_EXDATE
            ELSE sis.MSS_EXDATE
        END AS TRN_EXDATE,
        CASE
            WHEN si.ITEM_CODE <> '11033778' THEN msd.MSS_CAP
            ELSE sis.MSS_CAP
        END AS TRN_CAP,
        CASE
            WHEN si.ITEM_CODE <> '11033778' THEN msd.MSS_UI
            ELSE sis.MSS_UI
        END AS TRN_SUPPLIER,
        sd.MSS_STOP,
        sd.AQABA_PRICE AS ITEM_AQABA_PRICE,
        aed.REQ_ENDATE,
        md.MOH_DATE,
        md.JNN,
        sc.REQ_SUPPLIER,
        CASE
            WHEN si.ITEM_CODE = '11033778' THEN 'مادة خاصة'
            ELSE 'مادة عادية'
        END AS ITEM_TYPE
    FROM supplier_items si
    INNER JOIN agreements_data ad ON ad.ITEM_CODE = si.ITEM_CODE
    INNER JOIN agreement_end_date aed ON aed.ITEM_CODE = si.ITEM_CODE
    INNER JOIN moh_data md ON md.ITEM_CODE = si.ITEM_CODE
    INNER JOIN supplier_check sc ON sc.ITEM_CODE = si.ITEM_CODE
    INNER JOIN COMMDIV.ITEMS_MARKET itm_mrkt
        ON TO_CHAR(itm_mrkt.AGR_NO) = TO_CHAR(ad.AGRMNT_NO)
       AND TO_CHAR(itm_mrkt.MARKET_ID) = TRIM(p_market_no)
    LEFT JOIN item_barcode_check ibc ON ibc.ITEM_CODE = si.ITEM_CODE
    LEFT JOIN master_store_data msd ON msd.ITEM_CODE = si.ITEM_CODE
    LEFT JOIN store_details sd ON sd.ITEM_CODE = si.ITEM_CODE AND sd.rn = 1
    LEFT JOIN hist_voucher_check hvc ON hvc.ITEM_CODE = si.ITEM_CODE
    LEFT JOIN special_item_store sis ON sis.ITEM_CODE = si.ITEM_CODE
    WHERE (
        (si.ITEM_CODE <> '11033778' AND msd.MSS_CQTY IS NOT NULL) OR
        (si.ITEM_CODE = '11033778' AND sis.MSS_CQTY IS NOT NULL)
    )
    ORDER BY si.ITEM_CODE;
END GET_SUPPLIER_ITEMS;
/
