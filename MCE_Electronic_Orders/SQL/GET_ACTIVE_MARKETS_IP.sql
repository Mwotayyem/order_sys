-- يتم إنشاء هذا الإجراء على قاعدة البيانات المركزية في سكيما COMMDIV
-- This procedure should be created on the central database in the COMMDIV schema

CREATE OR REPLACE PROCEDURE COMMDIV.GET_ACTIVE_MARKETS_IP (
    p_cursor OUT SYS_REFCURSOR
) AS
BEGIN
    OPEN p_cursor FOR
        SELECT MARKET_ID, MARKET_NAME, IP_ADDRESS 
        FROM MARKETS 
        WHERE ACTIVE_FLAG = 1 
        ORDER BY MARKET_NAME;
END GET_ACTIVE_MARKETS_IP;
/
