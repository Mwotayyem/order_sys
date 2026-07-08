-- =============================================================================
-- رفع المواد بالجملة من ملف Excel (شاشة ContractUpload) — نسخة dev
-- =============================================================================
-- المدخلات تأتي كـ JSON (CLOB) من التطبيق، ويُحلَّل داخل البروسيجر عبر JSON_TABLE
-- (Oracle 19c). هذا يتجنّب تعقيد ربط UDT/Collection في الـ managed driver.
--
-- يتكوّن الملف من:
--   1) نوع كائن  COMMDIV.ITEM_ERR_ROW   (صفّ خطأ تحقق واحد)
--   2) نوع جدول  COMMDIV.ITEM_ERR_TAB   (مجموعة أخطاء التحقق — تُعاد عبر cursor)
--   3) بروسيجر   COMMDIV.SP_SAVE_ITEMS_BULK_DEV
--
-- مبدأ العمل (all-or-nothing):
--   * المرور الأول: يتحقق من كل صف ويجمع الأخطاء (بدون أي كتابة).
--   * إن وُجد أي خطأ => لا يُكتب شيء، p_result = 0، وتُعاد الأخطاء عبر p_err_cursor.
--   * إن لم يوجد أي خطأ => المرور الثاني يُدخل/يُحدّث كل المواد ثم COMMIT واحد فقط.
--   * أي استثناء غير متوقع => ROLLBACK كامل.
--
-- شكل الـ JSON المتوقَّع (مصفوفة كائنات):
-- [
--   { "rowNo":2, "itemCode":null, "fullName":"...", "shortName":"...",
--     "barcode":"...", "price":1.25, "mainGroup":10, "subGroup":20,
--     "group1":1,"group2":2,"group3":3,"brandCode":5,"falvorCode":7,
--     "countryCode":9,"volumeCode":4,"volumeCapicity":500,"packCode":6,
--     "purchaseUnit":1,"issueUnit":1,"itemDesce":"12" },
--   ...
-- ]
-- مطابقة لبروسيجر الإدخال المفردة SP_SAVE_ITEM_FROM_FORM_DEV في كل قواعد التحقق.
-- =============================================================================

-- 1) نوع صفّ الخطأ ------------------------------------------------------------
CREATE OR REPLACE TYPE COMMDIV.ITEM_ERR_ROW AS OBJECT (
    ROW_NO    NUMBER,
    ITEM_CODE VARCHAR2(40),
    FULL_NAME VARCHAR2(500),
    ERR_MSG   VARCHAR2(1000)
);
/

-- 2) نوع جدول الأخطاء ---------------------------------------------------------
CREATE OR REPLACE TYPE COMMDIV.ITEM_ERR_TAB AS TABLE OF COMMDIV.ITEM_ERR_ROW;
/

-- 3) البروسيجر الجماعية -------------------------------------------------------
CREATE OR REPLACE PROCEDURE COMMDIV.SP_SAVE_ITEMS_BULK_DEV (
    p_items_json IN  CLOB,            -- مصفوفة JSON بالمواد
    p_agrmnt_no  IN  VARCHAR2,
    p_tran_user  IN  NUMBER,
    p_err_cursor OUT SYS_REFCURSOR,   -- صفوف الأخطاء: ROW_NO, ITEM_CODE, FULL_NAME, ERR_MSG
    p_saved_cnt  OUT NUMBER,          -- عدد المواد التي حُفظت (عند النجاح)
    p_result     OUT NUMBER,          -- 1 نجاح | 0 يوجد أخطاء (لم يُحفظ شيء) | -1 خطأ نظام
    p_msg        OUT VARCHAR2
)
AS
    v_errs   COMMDIV.ITEM_ERR_TAB := COMMDIV.ITEM_ERR_TAB();

    v_agr_exists NUMBER;
    v_cnt        NUMBER;
    v_exists     NUMBER;
    v_code       VARCHAR2(40);
    v_total      NUMBER := 0;

    PROCEDURE add_err(p_row NUMBER, p_code VARCHAR2, p_name VARCHAR2, p_message VARCHAR2) IS
    BEGIN
        v_errs.EXTEND;
        v_errs(v_errs.COUNT) := COMMDIV.ITEM_ERR_ROW(p_row, p_code, p_name, p_message);
    END;

    FUNCTION lookup_ok(p_table VARCHAR2, p_column VARCHAR2, p_value NUMBER) RETURN BOOLEAN IS
        v_sql VARCHAR2(1000);
        v_c   NUMBER;
    BEGIN
        IF p_value IS NULL THEN
            RETURN TRUE;
        END IF;
        v_sql := 'SELECT COUNT(1) FROM COMMDIV.' || p_table || ' WHERE ' || p_column || ' = :v';
        EXECUTE IMMEDIATE v_sql INTO v_c USING p_value;
        RETURN (v_c > 0);
    END;
BEGIN
    p_result    := 0;
    p_saved_cnt := 0;
    p_msg       := NULL;

    -- (أ) تحقق من المدخلات العامة --------------------------------------------
    IF p_items_json IS NULL OR DBMS_LOB.GETLENGTH(p_items_json) = 0 THEN
        p_result := 0;
        p_msg    := 'لا توجد مواد للرفع';
        OPEN p_err_cursor FOR SELECT * FROM TABLE(v_errs);
        RETURN;
    END IF;

    IF p_agrmnt_no IS NULL OR TRIM(p_agrmnt_no) IS NULL THEN
        p_result := 0;
        p_msg    := 'يجب اختيار الاتفاقية أولاً';
        OPEN p_err_cursor FOR SELECT * FROM TABLE(v_errs);
        RETURN;
    END IF;

    SELECT COUNT(1) INTO v_agr_exists
      FROM COMMDIV.AGREEMENTS
     WHERE TO_CHAR(AGRMNT_NO) = TO_CHAR(p_agrmnt_no);

    IF v_agr_exists = 0 THEN
        p_result := 0;
        p_msg    := 'رقم الاتفاقية المختار غير موجود: ' || p_agrmnt_no;
        OPEN p_err_cursor FOR SELECT * FROM TABLE(v_errs);
        RETURN;
    END IF;

    -- ========================================================================
    -- المرور الأول: تحقق من كل صف (بدون أي كتابة) وجمع الأخطاء
    -- ========================================================================
    FOR r IN (
        SELECT *
          FROM JSON_TABLE(
                 p_items_json, '$[*]'
                 COLUMNS (
                     ROW_NO          NUMBER          PATH '$.rowNo',
                     ITEM_CODE       VARCHAR2(40)    PATH '$.itemCode',
                     FULL_NAME       VARCHAR2(500)   PATH '$.fullName',
                     SHORT_NAME      VARCHAR2(500)   PATH '$.shortName',
                     BARCODE         VARCHAR2(100)   PATH '$.barcode',
                     PRICE           NUMBER          PATH '$.price',
                     MAIN_GROUP      NUMBER          PATH '$.mainGroup',
                     SUB_GROUP       NUMBER          PATH '$.subGroup',
                     GROUP_1         NUMBER          PATH '$.group1',
                     GROUP_2         NUMBER          PATH '$.group2',
                     GROUP_3         NUMBER          PATH '$.group3',
                     BRAND_CODE      NUMBER          PATH '$.brandCode',
                     FALVOR_CODE     NUMBER          PATH '$.falvorCode',
                     COUNTRY_CODE    NUMBER          PATH '$.countryCode',
                     VOLUME_CODE     NUMBER          PATH '$.volumeCode',
                     VOLUME_CAPICITY NUMBER          PATH '$.volumeCapicity',
                     PACK_CODE       NUMBER          PATH '$.packCode',
                     PURCHASE_UNIT   NUMBER          PATH '$.purchaseUnit',
                     ISSUE_UNIT      NUMBER          PATH '$.issueUnit',
                     ITEM_DESCE      VARCHAR2(500)   PATH '$.itemDesce'
                 )
               )
    ) LOOP
        v_total := v_total + 1;

        IF r.FULL_NAME IS NULL OR TRIM(r.FULL_NAME) IS NULL THEN
            add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'الاسم الكامل مطلوب');
        END IF;

        IF r.SHORT_NAME IS NULL OR TRIM(r.SHORT_NAME) IS NULL THEN
            add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'الاسم المختصر مطلوب');
        ELSIF REGEXP_COUNT(TRIM(r.SHORT_NAME), ' ') < 2 THEN
            add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'الاسم المختصر يجب أن يحتوي على ثلاث كلمات على الأقل');
        END IF;

        IF r.PRICE IS NULL OR r.PRICE <= 0 THEN
            add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'السعر غير صالح (يجب أن يكون أكبر من 0)');
        END IF;

        IF r.MAIN_GROUP      IS NULL THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'التصنيف التجاري الرئيسي مطلوب'); END IF;
        IF r.SUB_GROUP       IS NULL THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'التصنيف التجاري الفرعي مطلوب'); END IF;
        IF r.GROUP_1         IS NULL THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'المستوى الأول مطلوب'); END IF;
        IF r.GROUP_2         IS NULL THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'المستوى الثاني مطلوب'); END IF;
        IF r.GROUP_3         IS NULL THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'المستوى الثالث مطلوب'); END IF;
        IF r.BRAND_CODE      IS NULL THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'الماركة مطلوبة'); END IF;
        IF r.FALVOR_CODE     IS NULL THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'النكهة مطلوبة'); END IF;
        IF r.COUNTRY_CODE    IS NULL THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'بلد المنشأ مطلوب'); END IF;
        IF r.VOLUME_CODE     IS NULL THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'وحدة الحجم مطلوبة'); END IF;
        IF r.VOLUME_CAPICITY IS NULL THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'الحجم مطلوب'); END IF;
        IF r.PACK_CODE       IS NULL THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'نوع التعبئة مطلوب'); END IF;
        IF r.PURCHASE_UNIT   IS NULL THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'وحدة الشراء مطلوبة'); END IF;
        IF r.ISSUE_UNIT      IS NULL THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'وحدة الصرف مطلوبة'); END IF;

        IF NOT lookup_ok('ITEM_MAIN_GROUP_CODES', 'C_CODE',  r.MAIN_GROUP)   THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'التصنيف التجاري الرئيسي غير موجود ('||r.MAIN_GROUP||')'); END IF;
        IF NOT lookup_ok('ITEM_SUB_GROUP_CODES',  'C_CODE',  r.SUB_GROUP)    THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'التصنيف التجاري الفرعي غير موجود ('||r.SUB_GROUP||')'); END IF;
        IF NOT lookup_ok('ITEM_GROUP_1',          'GROUP_1', r.GROUP_1)      THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'المستوى الأول غير موجود ('||r.GROUP_1||')'); END IF;
        IF NOT lookup_ok('ITEM_GROUP_2',          'GROUP_2', r.GROUP_2)      THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'المستوى الثاني غير موجود ('||r.GROUP_2||')'); END IF;
        IF NOT lookup_ok('ITEM_GROUP_3',          'GROUP_3', r.GROUP_3)      THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'المستوى الثالث غير موجود ('||r.GROUP_3||')'); END IF;
        IF NOT lookup_ok('ITEM_BRAND_CODES',      'C_CODE',  r.BRAND_CODE)   THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'الماركة غير موجودة ('||r.BRAND_CODE||')'); END IF;
        IF NOT lookup_ok('ITEM_FLAVOR_CODES',     'C_CODE',  r.FALVOR_CODE)  THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'النكهة غير موجودة ('||r.FALVOR_CODE||')'); END IF;
        IF NOT lookup_ok('ITEM_COUNTRY_CODES',    'C_CODE',  r.COUNTRY_CODE) THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'بلد المنشأ غير موجود ('||r.COUNTRY_CODE||')'); END IF;
        IF NOT lookup_ok('ITEM_VOLUME_CODES',     'C_CODE',  r.VOLUME_CODE)  THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'وحدة الحجم غير موجودة ('||r.VOLUME_CODE||')'); END IF;
        IF NOT lookup_ok('ITEM_PACK_CODES',       'C_CODE',  r.PACK_CODE)    THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'نوع التعبئة غير موجود ('||r.PACK_CODE||')'); END IF;
        IF NOT lookup_ok('ITEM_MEASUREMENT_CODES','C_CODE',  r.PURCHASE_UNIT)THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'وحدة الشراء غير موجودة ('||r.PURCHASE_UNIT||')'); END IF;
        IF NOT lookup_ok('ITEM_MEASUREMENT_CODES','C_CODE',  r.ISSUE_UNIT)   THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'وحدة الصرف غير موجودة ('||r.ISSUE_UNIT||')'); END IF;

        IF r.MAIN_GROUP IS NOT NULL AND r.SUB_GROUP IS NOT NULL THEN
            SELECT COUNT(1) INTO v_cnt FROM COMMDIV.ITEM_SUB_GROUP_CODES
             WHERE C_CODE = r.SUB_GROUP AND C_MAIN_GROUP = r.MAIN_GROUP;
            IF v_cnt = 0 THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'التصنيف الفرعي لا يتبع التصنيف الرئيسي'); END IF;
        END IF;

        IF r.GROUP_1 IS NOT NULL AND r.GROUP_2 IS NOT NULL THEN
            SELECT COUNT(1) INTO v_cnt FROM COMMDIV.ITEM_GROUP_2
             WHERE GROUP_1 = r.GROUP_1 AND GROUP_2 = r.GROUP_2;
            IF v_cnt = 0 THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'المستوى الثاني لا يتبع المستوى الأول'); END IF;
        END IF;

        IF r.GROUP_2 IS NOT NULL AND r.GROUP_3 IS NOT NULL THEN
            SELECT COUNT(1) INTO v_cnt FROM COMMDIV.ITEM_GROUP_3
             WHERE GROUP_2 = r.GROUP_2 AND GROUP_3 = r.GROUP_3;
            IF v_cnt = 0 THEN add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'المستوى الثالث لا يتبع المستوى الثاني'); END IF;
        END IF;

        IF r.ITEM_CODE IS NOT NULL AND LENGTH(TRIM(r.ITEM_CODE)) < 5 THEN
            add_err(r.ROW_NO, r.ITEM_CODE, r.FULL_NAME, 'رقم المادة يجب أن لا يقل عن 5 خانات');
        END IF;
    END LOOP;

    IF v_total = 0 THEN
        p_result := 0;
        p_msg    := 'لا توجد مواد صالحة في الملف';
        OPEN p_err_cursor FOR SELECT * FROM TABLE(v_errs);
        RETURN;
    END IF;

    -- ========================================================================
    -- إن وُجد أي خطأ => لا نكتب أي شيء ونُعيد جدول الأخطاء
    -- ========================================================================
    IF v_errs.COUNT > 0 THEN
        p_result := 0;
        p_msg    := 'يوجد ' || v_errs.COUNT || ' خطأ في الملف — لم يتم حفظ أي مادة';
        OPEN p_err_cursor FOR
            SELECT ROW_NO, ITEM_CODE, FULL_NAME, ERR_MSG
              FROM TABLE(v_errs)
             ORDER BY ROW_NO;
        RETURN;
    END IF;

    -- ========================================================================
    -- المرور الثاني: لا أخطاء => إدخال/تحديث كل المواد في نفس الـ transaction
    -- ========================================================================
    FOR r IN (
        SELECT *
          FROM JSON_TABLE(
                 p_items_json, '$[*]'
                 COLUMNS (
                     ROW_NO          NUMBER          PATH '$.rowNo',
                     ITEM_CODE       VARCHAR2(40)    PATH '$.itemCode',
                     FULL_NAME       VARCHAR2(500)   PATH '$.fullName',
                     SHORT_NAME      VARCHAR2(500)   PATH '$.shortName',
                     BARCODE         VARCHAR2(100)   PATH '$.barcode',
                     PRICE           NUMBER          PATH '$.price',
                     MAIN_GROUP      NUMBER          PATH '$.mainGroup',
                     SUB_GROUP       NUMBER          PATH '$.subGroup',
                     GROUP_1         NUMBER          PATH '$.group1',
                     GROUP_2         NUMBER          PATH '$.group2',
                     GROUP_3         NUMBER          PATH '$.group3',
                     BRAND_CODE      NUMBER          PATH '$.brandCode',
                     FALVOR_CODE     NUMBER          PATH '$.falvorCode',
                     COUNTRY_CODE    NUMBER          PATH '$.countryCode',
                     VOLUME_CODE     NUMBER          PATH '$.volumeCode',
                     VOLUME_CAPICITY NUMBER          PATH '$.volumeCapicity',
                     PACK_CODE       NUMBER          PATH '$.packCode',
                     PURCHASE_UNIT   NUMBER          PATH '$.purchaseUnit',
                     ISSUE_UNIT      NUMBER          PATH '$.issueUnit',
                     ITEM_DESCE      VARCHAR2(500)   PATH '$.itemDesce'
                 )
               )
    ) LOOP
        v_code := r.ITEM_CODE;
        IF v_code IS NULL THEN
            SELECT COMMDIV.ITEMS_SEQ_1.NEXTVAL INTO v_code FROM DUAL;
        END IF;
        v_code := TRIM(v_code);

        SELECT COUNT(1) INTO v_exists FROM COMMDIV.ITEMS WHERE ITEM_CODE = v_code;

        IF v_exists > 0 THEN
            UPDATE COMMDIV.ITEMS
               SET MAIN_GROUP = r.MAIN_GROUP, SUB_GROUP = r.SUB_GROUP,
                   GROUP_1 = r.GROUP_1, GROUP_2 = r.GROUP_2, GROUP_3 = r.GROUP_3,
                   BRAND_CODE = r.BRAND_CODE, FALVOR_CODE = r.FALVOR_CODE,
                   COUNTRY_CODE = r.COUNTRY_CODE, VOLUME_CODE = r.VOLUME_CODE,
                   VOLUME_CAPICITY = r.VOLUME_CAPICITY, PACK_CODE = r.PACK_CODE,
                   FULL_NAME = r.FULL_NAME, SHORT_NAME = r.SHORT_NAME,
                   PURCHASE_UNIT = r.PURCHASE_UNIT, ISSUE_UNIT = r.ISSUE_UNIT,
                   ITEM_DESCE = r.ITEM_DESCE, STATUS = 1,
                   OFFER_CHECK = 2, CHECK_INVEST = 0, APP_ITEM = 0
             WHERE ITEM_CODE = v_code;
        ELSE
            INSERT INTO COMMDIV.ITEMS (
                ITEM_CODE, MAIN_GROUP, SUB_GROUP, GROUP_1, GROUP_2, GROUP_3,
                BRAND_CODE, FALVOR_CODE, COUNTRY_CODE, VOLUME_CODE, VOLUME_CAPICITY,
                PACK_CODE, FULL_NAME, SHORT_NAME, PURCHASE_UNIT, ISSUE_UNIT,
                ITEM_DESCE, STATUS, OFFER_CHECK, CHECK_INVEST, APP_ITEM,
                ITEM_MAX_SALE, ITEMSSTATUS)
            VALUES (
                v_code, r.MAIN_GROUP, r.SUB_GROUP, r.GROUP_1, r.GROUP_2, r.GROUP_3,
                r.BRAND_CODE, r.FALVOR_CODE, r.COUNTRY_CODE, r.VOLUME_CODE, r.VOLUME_CAPICITY,
                r.PACK_CODE, r.FULL_NAME, r.SHORT_NAME, r.PURCHASE_UNIT, r.ISSUE_UNIT,
                r.ITEM_DESCE, 1, 2, 0, 0, 0, 0);
        END IF;

        -- باركود المادة (إن وُجد) — يُضاف إن لم يكن موجوداً مسبقاً لنفس المادة
        IF r.BARCODE IS NOT NULL AND TRIM(r.BARCODE) IS NOT NULL THEN
            MERGE INTO COMMDIV.ITEM_PRICE p
            USING (SELECT v_code AS ic FROM DUAL) s
               ON (p.ITEM_CODE = s.ic AND p.ITEM_BARCODE = r.BARCODE)
             WHEN NOT MATCHED THEN
               INSERT (ITEM_CODE, ITEM_BARCODE, ITEM_SALE_PRICE)
               VALUES (v_code, r.BARCODE, r.PRICE);
        END IF;

        -- سجل العملية (TRAN_ID = 'B' للرفع الجماعي، ورقم الاتفاقية في ITEM_DESCE للسجل)
        INSERT INTO COMMDIV.ITEMS_LOG (
            TRAN_ID, TRAN_USER, TRAN_DATE, ITEM_CODE, MAIN_GROUP, SUB_GROUP,
            GROUP_1, GROUP_2, GROUP_3, BRAND_CODE, FALVOR_CODE, VOLUME_CODE,
            VOLUME_CAPICITY, PACK_CODE, FULL_NAME, SHORT_NAME,
            PURCHASE_UNIT, ISSUE_UNIT, ITEM_DESCE, STATUS)
        VALUES (
            'B', NVL(p_tran_user, 1), SYSDATE, v_code, r.MAIN_GROUP, r.SUB_GROUP,
            r.GROUP_1, r.GROUP_2, r.GROUP_3, r.BRAND_CODE, r.FALVOR_CODE, r.VOLUME_CODE,
            r.VOLUME_CAPICITY, r.PACK_CODE, r.FULL_NAME, r.SHORT_NAME,
            r.PURCHASE_UNIT, r.ISSUE_UNIT,
            'اتفاقية:' || p_agrmnt_no, 1);

        p_saved_cnt := p_saved_cnt + 1;
    END LOOP;

    COMMIT;
    p_result := 1;
    p_msg    := 'تم حفظ ' || p_saved_cnt || ' مادة بنجاح وربطها بالاتفاقية ' || p_agrmnt_no;

    OPEN p_err_cursor FOR SELECT * FROM TABLE(v_errs);

EXCEPTION
    WHEN OTHERS THEN
        ROLLBACK;
        p_result    := -1;
        p_saved_cnt := 0;
        p_msg       := SQLERRM;
        OPEN p_err_cursor FOR
            SELECT NULL AS ROW_NO, NULL AS ITEM_CODE, NULL AS FULL_NAME, NULL AS ERR_MSG FROM DUAL WHERE 1 = 0;
END SP_SAVE_ITEMS_BULK_DEV;
/
