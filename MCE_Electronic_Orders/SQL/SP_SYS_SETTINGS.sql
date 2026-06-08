-- Create these procedures on each market database in the ORION schema.
-- The application calls these procedures instead of using inline SQL for ORION.SYS_SETTINGS.

CREATE OR REPLACE PROCEDURE ORION.SP_GET_SYS_SETTINGS (
    p_cursor OUT SYS_REFCURSOR
) AS
BEGIN
    OPEN p_cursor FOR
        SELECT
            XZ_TYPE,
            ARMYCRAD_DISCWAY,
            ARMYCRAD_RESENDACK,
            ARMYCRAD_START,
            ARMYCRAD_LENGTH,
            ARMYCOPON_WAY,
            CARD_ATHU,
            DISCOUNTREP_TYPE,
            ACTIVEXREPORT,
            CHKOFFERPRICE,
            CHKAGGREMANTENDATE,
            AGGREMANTGRACEPERIOD,
            CHKMINUSQTY,
            GLOBALPASSWORD,
            OLD_BRANCH,
            SLIPREPORTNAME,
            XZREPORTNAME,
            PAYMENTFORMNAME,
            LIMITE_TIME_BREAK,
            DISCOUNTCODETYPE,
            XML_FILE,
            ISREFUND,
            MAXQTY,
            REFUND_DURATION_DAYS,
            SPECIALOFFERSVALUE,
            SPECIALOFFERSTEXT,
            MOBAPP_SHOPPING,
            KEYBOARD,
            SIGNOUT,
            RF_FORM,
            VISAPAYTYPE,
            RF_POS,
            CUSTTYPEFORM,
            SCALEMODE,
            HAVESTORE,
            CONSTATUS,
            VENDOREOFFERS,
            DISCOUNTTYPE,
            DATETIMECMD,
            CONERSTATUS,
            MAXALLOWEDCOUPONS
        FROM ORION.SYS_SETTINGS
        WHERE ROWNUM = 1;
END SP_GET_SYS_SETTINGS;
/

CREATE OR REPLACE PROCEDURE ORION.SP_UPDATE_SYS_SETTINGS (
    p_maxqty IN NUMBER,
    p_specialoffersvalue IN NUMBER,
    p_specialofferstext IN VARCHAR2,
    p_rf_pos IN VARCHAR2,
    p_maxallowedcoupons IN NUMBER,
    p_discounttype IN NUMBER,
    p_vendoreoffers IN NUMBER,
    p_constatus IN NUMBER
) AS
BEGIN
    UPDATE ORION.SYS_SETTINGS
    SET MAXQTY = p_maxqty,
        SPECIALOFFERSVALUE = p_specialoffersvalue,
        SPECIALOFFERSTEXT = p_specialofferstext,
        RF_POS = p_rf_pos,
        MAXALLOWEDCOUPONS = p_maxallowedcoupons,
        DISCOUNTTYPE = p_discounttype,
        VENDOREOFFERS = p_vendoreoffers,
        CONSTATUS = p_constatus;

    COMMIT;
EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK;
        RAISE;
END SP_UPDATE_SYS_SETTINGS;
/
