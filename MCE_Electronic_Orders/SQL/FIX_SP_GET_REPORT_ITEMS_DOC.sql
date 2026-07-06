CREATE OR REPLACE PROCEDURE COMMDIV.SP_GET_REPORT_ITEMS_DOC (
    P_ITEM_NUM  IN  VARCHAR2,
    P_CURSOR    OUT SYS_REFCURSOR,
    P_DOC_NUM   IN  NUMBER DEFAULT NULL
) AS
    v_capture_no NUMBER;
    v_agg_no     NUMBER;
BEGIN
    IF P_DOC_NUM IS NOT NULL THEN
        BEGIN
            SELECT TO_NUMBER(GUR_NUM)
              INTO v_agg_no
              FROM ARMYINV.ENTRY_DOCUMENT
             WHERE DOC_NUM = P_DOC_NUM;
        EXCEPTION
            WHEN OTHERS THEN
                v_agg_no := NULL;
        END;

        SELECT MAX(H.CAPTURENO)
          INTO v_capture_no
          FROM COMMDIV.STORE_CHECK_ITEMS_HD H
          JOIN COMMDIV.STORE_CHECK_ITEMS_DTL D
            ON D.CAPTURENO = H.CAPTURENO
          LEFT JOIN COMMDIV.COMMDIV_VIEW V
            ON V.ITEM_CODE = D.ITEMNO
           AND V.AGRMNT_COMP_CODE = H.COMPNO
         WHERE D.ITEMNO = P_ITEM_NUM
           AND (
                v_agg_no IS NULL
                OR TO_CHAR(H.AGGNO) = TO_CHAR(v_agg_no)
                OR TO_CHAR(V.AGRMNT_NO) = TO_CHAR(v_agg_no)
           )
           AND H.CREATEDUSER <> 'Admin_Transfer';
    END IF;

    IF v_capture_no IS NULL THEN
        SELECT MAX(D.CAPTURENO)
          INTO v_capture_no
          FROM COMMDIV.STORE_CHECK_ITEMS_DTL D
          JOIN COMMDIV.STORE_CHECK_ITEMS_HD H
            ON H.CAPTURENO = D.CAPTURENO
         WHERE D.ITEMNO = P_ITEM_NUM
           AND H.CREATEDUSER <> 'Admin_Transfer';
    END IF;

    OPEN P_CURSOR FOR
        WITH CD_ONE AS (
            SELECT *
              FROM (
                    SELECT CD.*,
                           ROW_NUMBER() OVER (
                               PARTITION BY CD.CAPTURE_NO, CD.SEQ_DTL
                               ORDER BY
                                   CASE WHEN CD.START_DATE IS NOT NULL OR CD.END_DATE IS NOT NULL
                                        THEN 0 ELSE 1 END,
                                   NVL(CD.CARETED_DATE, CD.ENTER_DATE) DESC NULLS LAST,
                                   CD.SEQ DESC
                           ) AS RN
                      FROM COMMDIV.STORE_CHECK_ITEMS_CHECK_DTL CD
                   )
             WHERE RN = 1
        ),
        RD_ONE AS (
            SELECT *
              FROM (
                    SELECT RD.*,
                           ROW_NUMBER() OVER (
                               PARTITION BY RD.CAPTURE_NO, RD.SEQ_DTL
                               ORDER BY
                                   CASE WHEN RD.START_DATE IS NOT NULL OR RD.END_DATE IS NOT NULL
                                        THEN 0 ELSE 1 END,
                                   RD.CARETED_DATE DESC NULLS LAST,
                                   RD.SEQ DESC
                           ) AS RN
                      FROM COMMDIV.STORE_CHECK_ITEMS_RECEIVED_DTL RD
                   )
             WHERE RN = 1
        )
        SELECT H.CAPTURENO AS CAPTURENO_H,
               H.DESCRIPTION,
               H.COMPNO,
               H.COMPNAME,
               H.AGGNO,
               H.ENTERDATE,
               H.STATUS,
               H.CREATEDUSER,
               H.STRDATE,
               H.ENDDATE,
               H.BOOKNO AS BOOKNO_H,
               H.BOOKDATE,
               H.FLAG,
               D.SEQ AS SEQ_D,
               D.ITEMNO,
               D.ITEMQTY,
               D.RESULT AS RESULT_D,
               D.NOTE,
               D.BOOKNO AS BOOKNO_D,
               D.CAPTURENO AS CAPTURENO_D,
               D.BARCODE,
               D.COST_PRICE,
               D.TEST_RESULT,
               D.RESULT_BOOKNO,
               D.RESULT_NOTE,
               D.BATCH_NO AS BATCH_NO_H,
               RD.SEQ AS SEQ_RD,
               RD.CAPTURE_NO AS CAPTURE_NO_RD,
               RD.SEQ_DTL AS SEQ_DTL_RD,
               RD.BATCH_NO AS BATCH_NO_D,
               RD.RECEIVED_QTY,
               RD.START_DATE AS START_DATE_RD,
               RD.END_DATE AS END_DATE_RD,
               RD.RESULT_DATE AS RESULT_DATERD,
               RD.RESULT AS RESULT_RD,
               D.STORE_ID,
               RD.CREATED_USER AS CREATED_USER_RD,
               RD.CARETED_DATE AS CARETED_DATE_RD,
               RD.UPDATE_QTY_FLAG,
               CD.SEQ AS SEQ_CD,
               CD.CAPTURE_NO AS CAPTURE_NO_CD,
               CD.SEQ_DTL AS SEQ_DTL_CD,
               CD.BATCH_NO AS BATCH_NO_CD,
               CD.CHECK_QTY,
               CD.START_DATE AS START_DATE_CD,
               CD.END_DATE AS END_DATE_CD,
               CD.RESULT_DATE AS RESULT_DATE_CD,
               CD.CREATED_USER AS CREATED_USER_CD,
               CD.CARETED_DATE AS CARETED_DATE_CD,
               CD.PROVENANCE_COUNTRY,
               CD.CHECK_NOTES,
               V.AGRMNT_NO,
               V.AGG_SBSTR,
               V.AGRMNT_COMP_CODE,
               V.AGRMNT_TYPE_CODE,
               V.AGRMNT_START_DATE,
               V.AGRMNT_END_DATE,
               V.AGRMNT_RECIVE_TYPE,
               V.AGRMNT_NOTE,
               V.AGG_STATUS,
               V.AGRMNT_TARGET,
               V.AGRMNT_PROFIT_RATIO,
               V.ITMES_STATUS,
               V.ITEM_PURCAHSE_PRICE,
               V.ITEM_SALES_PRICE,
               V.COMP_NAME,
               V.COMP_STATUS,
               V.COMP_START_DATE,
               V.BARCODE AS BARCODE_V,
               V.ITEM_CODE,
               V.FULL_NAME,
               V.COST_PRICE AS COST_PRICE_V,
               V.BRAND_NAME,
               V.VOLUME_CAPICITY,
               V.VOLUME_UNIT,
               V.COUNTRY,
               D.RESULT_BOOKDATE
          FROM COMMDIV.STORE_CHECK_ITEMS_HD H
          JOIN COMMDIV.STORE_CHECK_ITEMS_DTL D
            ON D.CAPTURENO = H.CAPTURENO
          LEFT JOIN RD_ONE RD
            ON RD.CAPTURE_NO = D.CAPTURENO
           AND RD.SEQ_DTL = D.SEQ
          LEFT JOIN CD_ONE CD
            ON CD.CAPTURE_NO = D.CAPTURENO
           AND CD.SEQ_DTL = D.SEQ
          JOIN COMMDIV.COMMDIV_VIEW V
            ON V.ITEM_CODE = D.ITEMNO
           AND V.AGRMNT_COMP_CODE = H.COMPNO
         WHERE H.CAPTURENO = v_capture_no
           AND D.ITEMNO = P_ITEM_NUM
           AND H.CREATEDUSER <> 'Admin_Transfer'
           AND (
                P_DOC_NUM IS NULL
                OR v_agg_no IS NULL
                OR TO_CHAR(H.AGGNO) = TO_CHAR(v_agg_no)
                OR TO_CHAR(V.AGRMNT_NO) = TO_CHAR(v_agg_no)
           )
         ORDER BY D.SEQ;
END;
/
