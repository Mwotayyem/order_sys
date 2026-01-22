-- Oracle Function to check if user is an active employee
CREATE OR REPLACE FUNCTION COMMDIV.FN_CHECK_ACTIVE_EMPLOYEE(
    p_username IN VARCHAR2
) RETURN NUMBER
AS
    v_count NUMBER;
BEGIN
    -- Check if user exists in PAY_PERSONNEL_INFO and is active
    SELECT COUNT(*)
    INTO v_count
    FROM EISPAY.PAY_PERSONNEL_INFO
    WHERE PPI_SCC_NO = CASE
                           WHEN REGEXP_LIKE(p_username, '^[0-9]+$')
                           THEN TO_NUMBER(p_username)
                       END
      AND PPI_HRPPI_STATUS = 1;
    
    RETURN v_count;
EXCEPTION
    WHEN OTHERS THEN
        -- Return 0 in case of any error
        RETURN 0;
END FN_CHECK_ACTIVE_EMPLOYEE;
/
