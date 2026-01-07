CREATE OR REPLACE PROCEDURE GET_OFFER_SALES_ANALYSIS (
    P_YEAR      IN NUMBER,
    P_BRANCH    IN NUMBER,
    P_FROM_DATE IN VARCHAR2, 
    P_TO_DATE   IN VARCHAR2,
    P_OFFER_ID  IN NUMBER DEFAULT NULL,
    P_CURSOR    OUT SYS_REFCURSOR
) AS
BEGIN
    OPEN P_CURSOR FOR
    SELECT DECODE(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO) AS "Branchno", 
           mrkt.MARKET_NAME AS "MarketName", 
           A.OFFRESID as "OfferId", 
           NVL(C.OFFER_DESC,'-') AS "OfferDesc",
           A.ITEMNO "ItemNo",
           A.ITEMSHORTNAME "ItemName",
           NVL(C.ITEM_CURR_PRICE, 0) "OriginalPrice",
           NVL(A.ITEMPRICE,0) "OfferPrice",
           CASE 
               WHEN C.OFFER_COMPANY IS NULL OR C.OFFER_COMPANY = 0 THEN 0
               WHEN NOT REGEXP_LIKE(TO_CHAR(C.OFFER_COMPANY), '^[0-9]+$') THEN 0
               ELSE NVL(C.OFFER_COMPANY, 0) 
           END as "CompanyNo",
           CASE 
               WHEN com.COMP_NAME IS NULL OR TRIM(com.COMP_NAME) = '' THEN 'شركة غير معروفة' 
               ELSE NVL(TRIM(com.COMP_NAME), 'شركة غير معروفة')
           END as "CompanyName",
           SUM((CASE B.RECEIPTTYPE when 1 then 1 when 2 then -1 end) * (NVL(A.ITEMQTY, 0))) AS "Quantity",
           (SUM(((CASE B.RECEIPTTYPE when 1 then 1 when 2 then -1 end) * NVL(A.ITEMQTY, 0))) * (NVL(C.ITEM_CURR_PRICE,0) - A.ITEMPRICE)) AS "ReturnValue",
           CASE 
               WHEN SUM((CASE B.RECEIPTTYPE when 1 then 1 when 2 then -1 end) * NVL(A.ITEMQTY, 0) * 
                   ((NVL(C.ITEM_COMPANY_COST, 0)/(NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0)))*
                   (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0)))) IS NULL THEN 0
               WHEN (NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0)) = 0 THEN 0
               ELSE NVL(SUM((CASE B.RECEIPTTYPE when 1 then 1 when 2 then -1 end) * NVL(A.ITEMQTY, 0) * 
                   ((NVL(C.ITEM_COMPANY_COST, 0)/(NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0)))*
                   (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0)))), 0)
           END as "CompanyShare",
           CASE 
               WHEN SUM((CASE B.RECEIPTTYPE when 1 then 1 when 2 then -1 end) * NVL(A.ITEMQTY, 0) * 
                   ((NVL(C.ITEM_MCE_COST, 0)/(NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0)))*
                   (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0)))) IS NULL THEN 0
               WHEN (NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0)) = 0 THEN 0
               ELSE NVL(SUM((CASE B.RECEIPTTYPE when 1 then 1 when 2 then -1 end) * NVL(A.ITEMQTY, 0) * 
                   ((NVL(C.ITEM_MCE_COST, 0)/(NVL(C.ITEM_COMPANY_COST, 0)+NVL(C.ITEM_MCE_COST, 0)))*
                   (NVL(C.ITEM_CURR_PRICE, 0) - NVL(A.ITEMPRICE, 0)))), 0)
           END AS "MceShare",
           NVL(C.OFFER_START_DATE,TO_DATE('01/01/1900','DD/MM/YYYY')) as "OfferStartDate", 
           NVL(C.OFFER_END_DATE, TO_DATE('01/01/1900','DD/MM/YYYY')) as "OfferEndDate", 
           TRUNC(MIN(B.CREATED_DATE)) AS "FirstSaleDate", 
           TRUNC(MAX(B.CREATED_DATE)) AS "LastSaleDate"
    FROM ALL_MCE.TBL_IN_POSRECEIPT@WAREHOUSE B 
        INNER JOIN ALL_MCE.TBL_IN_POSRECEIPTDTL@WAREHOUSE A 
            on (B.BRANCHNO = A.BRANCHNO and B.CURYEAR = A.CURYEAR 
            and B.POSNO = A.POSNO and B.RECEIPTNO = A.RECEIPTNO)
        INNER JOIN ALL_MCE.TBL_OFFER@WAREHOUSE C 
            on (A.OFFRESID = C.OFFER_NO 
            and A.ITEMNO = C.ITEM_CODE 
            and C.OFFER_YEAR = A.CURYEAR 
            and C.MARKET_NO = DECODE(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO)
            and (C.OFFER_TYPE <> 2 OR C.OFFER_TYPE IS NULL))
        INNER JOIN ALL_MCE.TBL_MARKETS@WAREHOUSE mrkt
            on (mrkt.MARKET_ID = B.BRANCHNO)
        LEFT JOIN COMMDIV.COMPANIES com
            on (com.COMP_CODE = C.OFFER_COMPANY)    
    WHERE B.POS_STATUS IN (1, 2)
        AND LENGTH(A.ITEMNO) >= 6
        AND (A.OFFRESID is not null and A.OFFRESID <> 0)
        AND B.CURYEAR = P_YEAR
        AND DECODE(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO) = P_BRANCH
        AND TRUNC(B.CREATED_DATE) BETWEEN TO_DATE(P_FROM_DATE, 'DD/MM/YYYY')
                                      AND TO_DATE(P_TO_DATE, 'DD/MM/YYYY')
        AND (P_OFFER_ID IS NULL OR P_OFFER_ID = 0 OR A.OFFRESID = P_OFFER_ID)
    GROUP BY DECODE(B.BRANCHNO, 2, 216, 3, 202, 4, 100, 7, 225, 8, 132, B.BRANCHNO),
             B.BRANCHNO, 
             C.ITEM_CURR_PRICE, 
             A.ITEMPRICE,
             mrkt.MARKET_NAME, 
             A.OFFRESID, 
             C.OFFER_DESC, 
             C.OFFER_START_DATE, 
             C.OFFER_END_DATE,
             C.OFFER_YEAR,
             C.ITEM_MCE_COST,
             C.ITEM_COMPANY_COST,
             C.OFFER_COMPANY, 
             com.COMP_NAME,
             A.ITEMNO,
             A.ITEMSHORTNAME
    ORDER BY B.BRANCHNO, A.OFFRESID;
END;
