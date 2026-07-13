-- ============================================================================
-- ARMYINV.SP_INSERT_DOC_ITEM
-- إدخال سجل في DOC_ITEMS مع تخزين قيمة الصافي لكل مادة في TOT_PRICE_PER_ITEM0.
-- البارامتر P_TOT_PRICE_PER_ITEM0 يُمرَّر من الكونترولر (SaveDocument) = NetValue.
-- يجب أن يكون هذا البارامتر آخر بارامتر (الربط في الكود موضعي/بالترتيب).
-- ============================================================================
CREATE OR REPLACE PROCEDURE ARMYINV.SP_INSERT_DOC_ITEM (
    P_DOC_NUM1              IN NUMBER,
    P_ITEM_NUM             IN NUMBER,
    P_CUNT_NUM             IN VARCHAR2,
    P_QUNT                 IN NUMBER,
    P_PRICE                IN FLOAT, 
    P_GR_NUM              IN NUMBER,
    P_TOT_PRICE_PER_ITEM0  IN NUMBER  -- قيمة الصافي لكل مادة
) AS
BEGIN
    INSERT INTO ARMYINV.DOC_ITEMS
        (DOC_NUM1, ITEM_NUM, CUNT_NUM, QUNT, PRICE, GR_NUM, TOT_PRICE_PER_ITEM0)
    VALUES
        (P_DOC_NUM1, P_ITEM_NUM, P_CUNT_NUM, P_QUNT, P_PRICE, P_GR_NUM, P_TOT_PRICE_PER_ITEM0);
END;
/
