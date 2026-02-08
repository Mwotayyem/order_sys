-- يتم إنشاء هذه الإجراءات على كل قاعدة بيانات (سيرفر) تابعة للسوق في سكيما ORION
-- These procedures should be created on each market remote database in the ORION schema

-- إجراء لتعديل الكمية القصوى (تحديث دائم)
-- Procedure to update the maximum sale quantity (permanent update)
CREATE OR REPLACE PROCEDURE ORION.SP_SET_ITEM_MAX_QTY (
    p_item_no IN VARCHAR2,
    p_branch_no IN NUMBER,
    p_qty IN NUMBER
) AS
BEGIN
    UPDATE ORION.IN_BRANCH_ITEMS
    SET IB_ITEM_MAXQTYSALE = p_qty
    WHERE IB_ITEM = p_item_no
    AND IB_BRANCHNO = p_branch_no;
    
    COMMIT;
EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK;
        RAISE;
END SP_SET_ITEM_MAX_QTY;
/
