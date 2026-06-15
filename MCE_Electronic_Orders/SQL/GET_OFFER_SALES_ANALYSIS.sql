CREATE OR REPLACE PROCEDURE COMMDIV.GET_OFFER_SALES_ANALYSIS
(
    P_BRANCH     IN VARCHAR2,
    P_FROM_DATE  IN DATE,
    P_TO_DATE    IN DATE,
    P_OFFER_ID   IN VARCHAR2,
    P_RESULT     OUT SYS_REFCURSOR
)
AS
BEGIN
    OPEN P_RESULT FOR
    WITH branch_filter AS (
        SELECT TO_NUMBER(token) AS branch_no
        FROM (
            SELECT TRIM(REGEXP_SUBSTR(P_BRANCH, '[^,]+', 1, LEVEL)) AS token
            FROM dual
            CONNECT BY REGEXP_SUBSTR(P_BRANCH, '[^,]+', 1, LEVEL) IS NOT NULL
        )
        WHERE REGEXP_LIKE(token, '^[0-9]+$')
    ),
    offer_filter AS (
        SELECT TO_NUMBER(token) AS offer_id
        FROM (
            SELECT TRIM(REGEXP_SUBSTR(P_OFFER_ID, '[^,]+', 1, LEVEL)) AS token
            FROM dual
            CONNECT BY REGEXP_SUBSTR(P_OFFER_ID, '[^,]+', 1, LEVEL) IS NOT NULL
        )
        WHERE REGEXP_LIKE(token, '^[0-9]+$')
    )
    SELECT
        DECODE(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO) AS "Branchno",
        COMMDIV.fun_GetMarketDesc(B.BRANCHNO) AS "MarketName",
        A.OFFRESID AS "OfferId",
        A.ITEMNO AS "ItemNo",
        A.ITEMSHORTNAME AS "ItemName",
        NVL(A.ITEMPRICE, 0) AS "OfferPrice",
        NVL(C.OFFER_DESC, '-') AS "OfferDesc",
        NVL(C.ITEM_CURR_PRICE, 0) AS "OriginalPrice",
        CASE
            WHEN NVL(TRIM(TO_CHAR(C.OFFER_COMPANY)), '0') = '0' THEN 0
            WHEN NOT REGEXP_LIKE(TRIM(TO_CHAR(C.OFFER_COMPANY)), '^[0-9]+$') THEN 0
            ELSE TO_NUMBER(C.OFFER_COMPANY)
        END AS "CompanyNo",
        COMMDIV.GetCompDesc(
            CASE
                WHEN REGEXP_LIKE(TRIM(TO_CHAR(C.OFFER_COMPANY)), '^[0-9]+$') THEN TO_NUMBER(C.OFFER_COMPANY)
                ELSE 0
            END
        ) AS "CompanyName",
        SUM(CASE B.RECEIPTTYPE WHEN 1 THEN 1 WHEN 2 THEN -1 END * NVL(A.ITEMQTY, 0)) AS "Quantity",
        SUM(CASE B.RECEIPTTYPE WHEN 1 THEN 1 WHEN 2 THEN -1 END * NVL(A.ITEMQTY, 0)) * (NVL(C.ITEM_CURR_PRICE, 0) - A.ITEMPRICE) AS "ReturnValue",
        ROUND(
            CASE
                WHEN SUM(
                    CASE B.RECEIPTTYPE WHEN 1 THEN 1 WHEN 2 THEN -1 END
                    * NVL(A.ITEMQTY, 0)
                    * (
                        NVL(C.ITEM_COMPANY_COST, 0)
                        / NULLIF(NVL(C.ITEM_COMPANY_COST, 0) + NVL(C.ITEM_MCE_COST, 0), 0)
                        * (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0))
                    )
                ) IS NULL THEN 0
                WHEN (NVL(C.ITEM_COMPANY_COST, 0) + NVL(C.ITEM_MCE_COST, 0)) = 0 THEN 0
                ELSE NVL(
                    SUM(
                        CASE B.RECEIPTTYPE WHEN 1 THEN 1 WHEN 2 THEN -1 END
                        * NVL(A.ITEMQTY, 0)
                        * (
                            NVL(C.ITEM_COMPANY_COST, 0)
                            / NULLIF(NVL(C.ITEM_COMPANY_COST, 0) + NVL(C.ITEM_MCE_COST, 0), 0)
                            * (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0))
                        )
                    ),
                    0
                )
            END,
            3
        ) AS "CompanyShare",
        ROUND(
            CASE
                WHEN SUM(
                    CASE B.RECEIPTTYPE WHEN 1 THEN 1 WHEN 2 THEN -1 END
                    * NVL(A.ITEMQTY, 0)
                    * (
                        NVL(C.ITEM_MCE_COST, 0)
                        / NULLIF(NVL(C.ITEM_COMPANY_COST, 0) + NVL(C.ITEM_MCE_COST, 0), 0)
                        * (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0))
                    )
                ) IS NULL THEN 0
                WHEN (NVL(C.ITEM_COMPANY_COST, 0) + NVL(C.ITEM_MCE_COST, 0)) = 0 THEN 0
                ELSE NVL(
                    SUM(
                        CASE B.RECEIPTTYPE WHEN 1 THEN 1 WHEN 2 THEN -1 END
                        * NVL(A.ITEMQTY, 0)
                        * (
                            NVL(C.ITEM_MCE_COST, 0)
                            / NULLIF(NVL(C.ITEM_COMPANY_COST, 0) + NVL(C.ITEM_MCE_COST, 0), 0)
                            * (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0))
                        )
                    ),
                    0
                )
            END,
            3
        ) AS "MceShare",
        NVL(C.OFFER_START_DATE, TO_DATE('01/01/1900', 'DD/MM/YYYY')) AS "OfferStartDate",
        NVL(C.OFFER_END_DATE, TO_DATE('01/01/1900', 'DD/MM/YYYY')) AS "OfferEndDate",
        TRUNC(MIN(B.CREATED_DATE)) AS "FirstSaleDate",
        TRUNC(MAX(B.CREATED_DATE)) AS "LastSaleDate"
    FROM ALL_MCE.TBL_IN_POSRECEIPT@WAREHOUSE B
    INNER JOIN ALL_MCE.TBL_IN_POSRECEIPTDTL@WAREHOUSE A
        ON B.BRANCHNO = A.BRANCHNO
       AND B.CURYEAR = A.CURYEAR
       AND B.POSNO = A.POSNO
       AND B.RECEIPTNO = A.RECEIPTNO
    INNER JOIN ALL_MCE.TBL_OFFER@WAREHOUSE C
        ON A.OFFRESID = C.OFFER_NO
       AND A.ITEMNO = C.ITEM_CODE
       AND C.OFFER_YEAR = A.CURYEAR
       AND C.MARKET_NO = DECODE(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO)
       AND NVL(C.OFFER_TYPE, 0) <> 2
    WHERE B.POS_STATUS IN (1, 2)
      AND LENGTH(A.ITEMNO) >= 6
      AND NVL(A.OFFRESID, 0) <> 0
      AND NVL(C.OFFER_TYPE, 1) = 1
      AND (
          NVL(TRIM(P_BRANCH), '0') = '0'
          OR DECODE(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO) IN (
              SELECT branch_no FROM branch_filter
          )
      )
      AND B.CREATED_DATE >= P_FROM_DATE
      AND B.CREATED_DATE < P_TO_DATE + 1
      AND (
          NVL(TRIM(P_OFFER_ID), '0') = '0'
          OR A.OFFRESID IN (
              SELECT offer_id FROM offer_filter
          )
      )
    GROUP BY
        DECODE(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO),
        COMMDIV.fun_GetMarketDesc(B.BRANCHNO),
        C.OFFER_COMPANY,
        C.ITEM_CURR_PRICE,
        A.ITEMPRICE,
        A.OFFRESID,
        C.OFFER_DESC,
        C.OFFER_START_DATE,
        C.OFFER_END_DATE,
        C.OFFER_YEAR,
        C.ITEM_MCE_COST,
        C.ITEM_COMPANY_COST,
        A.ITEMNO,
        A.ITEMSHORTNAME;
END GET_OFFER_SALES_ANALYSIS;
/
