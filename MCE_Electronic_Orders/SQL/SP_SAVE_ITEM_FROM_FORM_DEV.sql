CREATE OR REPLACE PROCEDURE COMMDIV.SP_SAVE_ITEM_FROM_FORM_DEV (
    p_item_code       IN OUT VARCHAR2,
    p_user_name       IN     VARCHAR2,
    p_tran_user       IN     NUMBER,
    p_barcodes        IN     VARCHAR2,
    p_main_group      IN     NUMBER,
    p_sub_group       IN     NUMBER,
    p_group_1         IN     NUMBER,
    p_group_2         IN     NUMBER,
    p_group_3         IN     NUMBER,
    p_brand_code      IN     NUMBER,
    p_falvor_code     IN     NUMBER,
    p_country_code    IN     NUMBER,
    p_volume_code     IN     NUMBER,
    p_volume_capicity IN     NUMBER,
    p_pack_code       IN     NUMBER,
    p_purchase_unit   IN     NUMBER,
    p_issue_unit      IN     NUMBER,
    p_item_desce      IN     VARCHAR2,
    p_full_name       IN     VARCHAR2,
    p_short_name      IN     VARCHAR2,
    p_status          IN     NUMBER,
    p_offer_check     IN     NUMBER,
    p_check_invest    IN     NUMBER,
    p_app_item        IN     NUMBER,
    p_item_max_sale   IN     NUMBER,
    p_group_4         IN     NUMBER,
    p_flav_code       IN     VARCHAR2,
    p_flav_desc       IN     VARCHAR2,
    p_img_blob        IN     BLOB,
    p_result          OUT    NUMBER,
    p_msg             OUT    VARCHAR2
) AS
    v_user        COMMDIV.APP_USERS.U_USER_NAME%TYPE;
    v_exists      NUMBER;
    v_operation   VARCHAR2(1);
    v_barcodes    VARCHAR2(1500);
    v_barcode     VARCHAR2(100);
    v_idx         PLS_INTEGER := 1;

    PROCEDURE require_value(p_ok BOOLEAN, p_message VARCHAR2) IS
    BEGIN
        IF NOT p_ok THEN
            RAISE_APPLICATION_ERROR(-20000, p_message);
        END IF;
    END;

    PROCEDURE validate_lookup(p_table VARCHAR2, p_column VARCHAR2, p_value NUMBER, p_message VARCHAR2) IS
        v_sql VARCHAR2(1000);
        v_cnt NUMBER;
    BEGIN
        IF p_value IS NULL THEN
            RETURN;
        END IF;

        v_sql := 'SELECT COUNT(1) FROM COMMDIV.' || p_table ||
                 ' WHERE ' || p_column || ' = :value';

        EXECUTE IMMEDIATE v_sql INTO v_cnt USING p_value;

        IF v_cnt = 0 THEN
            RAISE_APPLICATION_ERROR(-20001, p_message);
        END IF;
    END;

    PROCEDURE write_log(p_tran_id VARCHAR2) IS
    BEGIN
        INSERT INTO COMMDIV.ITEMS_LOG (
            TRAN_ID, TRAN_USER, TRAN_DATE,
            ITEM_CODE, MAIN_GROUP, SUB_GROUP,
            GROUP_1, GROUP_2, GROUP_3,
            BRAND_CODE, FALVOR_CODE, VOLUME_CODE,
            VOLUME_CAPICITY, PACK_CODE, FULL_NAME,
            SHORT_NAME, PURCHASE_UNIT, ISSUE_UNIT,
            ITEM_DESCE, STATUS)
        VALUES (
            p_tran_id, NVL(p_tran_user, 1), SYSDATE,
            p_item_code, p_main_group, p_sub_group,
            p_group_1, p_group_2, p_group_3,
            p_brand_code, p_falvor_code, p_volume_code,
            p_volume_capicity, p_pack_code, p_full_name,
            p_short_name, p_purchase_unit, p_issue_unit,
            p_item_desce, p_status);
    END;
BEGIN
    p_result := 0;
    p_msg := NULL;

    SELECT U_USER_NAME
      INTO v_user
      FROM COMMDIV.APP_USERS
     WHERE U_USER_NAME = UPPER(NVL(p_user_name, 'COMMDIV'));

    IF v_user IN ('USER67', 'USER96') AND NVL(p_check_invest, 0) <> 1 THEN
        RAISE_APPLICATION_ERROR(-20002, 'يرجى تفعيلها كمادة استثمار');
    END IF;

    IF p_item_code IS NULL THEN
        SELECT COMMDIV.ITEMS_SEQ_1.NEXTVAL
          INTO p_item_code
          FROM DUAL;
    END IF;

    p_item_code := TRIM(p_item_code);

    require_value(LENGTH(p_item_code) >= 5, 'رقم المادة يجب أن لا يقل عن 5 خانات');
    require_value(p_main_group IS NOT NULL, 'التصنيف التجاري الرئيسي مطلوب');
    require_value(p_sub_group IS NOT NULL, 'التصنيف التجاري الفرعي مطلوب');
    require_value(p_group_1 IS NOT NULL, 'المستوى الأول مطلوب');
    require_value(p_group_2 IS NOT NULL, 'المستوى الثاني مطلوب');
    require_value(p_group_3 IS NOT NULL, 'المستوى الثالث مطلوب');
    require_value(p_brand_code IS NOT NULL, 'الماركة مطلوبة');
    require_value(p_falvor_code IS NOT NULL, 'النكهة مطلوبة');
    require_value(p_country_code IS NOT NULL, 'بلد المنشأ مطلوب');
    require_value(p_volume_code IS NOT NULL, 'وحدة الحجم مطلوبة');
    require_value(p_volume_capicity IS NOT NULL, 'الحجم مطلوب');
    require_value(p_pack_code IS NOT NULL, 'نوع التعبئة مطلوب');
    require_value(p_purchase_unit IS NOT NULL, 'وحدة الشراء مطلوبة');
    require_value(p_issue_unit IS NOT NULL, 'وحدة الصرف مطلوبة');
    require_value(TRIM(p_full_name) IS NOT NULL, 'الاسم الكامل مطلوب');
    require_value(TRIM(p_short_name) IS NOT NULL, 'الاسم المختصر مطلوب');
    require_value(p_img_blob IS NOT NULL, 'صورة المادة مطلوبة');
    require_value(REGEXP_COUNT(TRIM(p_short_name), ' ') >= 2, 'الاسم المختصر يجب أن يحتوي على ثلاث كلمات على الأقل');

    v_barcodes := REPLACE(REPLACE(REPLACE(NVL(p_barcodes, ''), CHR(13), ','), CHR(10), ','), '.', ',');
    IF NVL(p_group_4, 2) = 1 THEN
        require_value(TRIM(v_barcodes) IS NOT NULL, 'الباركود مطلوب في كبسة كاش');
    END IF;

    validate_lookup('ITEM_MAIN_GROUP_CODES', 'C_CODE', p_main_group, 'التصنيف التجاري الرئيسي غير موجود');
    validate_lookup('ITEM_SUB_GROUP_CODES', 'C_CODE', p_sub_group, 'التصنيف التجاري الفرعي غير موجود');
    validate_lookup('ITEM_GROUP_1', 'GROUP_1', p_group_1, 'المستوى الأول غير موجود');
    validate_lookup('ITEM_GROUP_2', 'GROUP_2', p_group_2, 'المستوى الثاني غير موجود');
    validate_lookup('ITEM_GROUP_3', 'GROUP_3', p_group_3, 'المستوى الثالث غير موجود');
    validate_lookup('ITEM_BRAND_CODES', 'C_CODE', p_brand_code, 'الماركة غير موجودة');
    validate_lookup('ITEM_FLAVOR_CODES', 'C_CODE', p_falvor_code, 'النكهة غير موجودة');
    validate_lookup('ITEM_COUNTRY_CODES', 'C_CODE', p_country_code, 'بلد المنشأ غير موجود');
    validate_lookup('ITEM_VOLUME_CODES', 'C_CODE', p_volume_code, 'وحدة الحجم غير موجودة');
    validate_lookup('ITEM_PACK_CODES', 'C_CODE', p_pack_code, 'نوع التعبئة غير موجود');
    validate_lookup('ITEM_MEASUREMENT_CODES', 'C_CODE', p_purchase_unit, 'وحدة الشراء غير موجودة');
    validate_lookup('ITEM_MEASUREMENT_CODES', 'C_CODE', p_issue_unit, 'وحدة الصرف غير موجودة');

    SELECT COUNT(1)
      INTO v_exists
      FROM COMMDIV.ITEM_SUB_GROUP_CODES
     WHERE C_CODE = p_sub_group
       AND C_MAIN_GROUP = p_main_group;

    IF v_exists = 0 THEN
        RAISE_APPLICATION_ERROR(-20004, 'التصنيف الفرعي لا يتبع التصنيف الرئيسي المختار');
    END IF;

    SELECT COUNT(1)
      INTO v_exists
      FROM COMMDIV.ITEM_GROUP_2
     WHERE GROUP_1 = p_group_1
       AND GROUP_2 = p_group_2;

    IF v_exists = 0 THEN
        RAISE_APPLICATION_ERROR(-20005, 'المستوى الثاني لا يتبع المستوى الأول المختار');
    END IF;

    SELECT COUNT(1)
      INTO v_exists
      FROM COMMDIV.ITEM_GROUP_3
     WHERE GROUP_2 = p_group_2
       AND GROUP_3 = p_group_3;

    IF v_exists = 0 THEN
        RAISE_APPLICATION_ERROR(-20006, 'المستوى الثالث لا يتبع المستوى الثاني المختار');
    END IF;

    SELECT COUNT(1)
      INTO v_exists
      FROM COMMDIV.ITEMS
     WHERE ITEM_CODE = p_item_code;

    IF v_exists > 0 THEN
        v_operation := 'U';

        UPDATE COMMDIV.ITEMS
           SET MAIN_GROUP = p_main_group,
               SUB_GROUP = p_sub_group,
               GROUP_1 = p_group_1,
               GROUP_2 = p_group_2,
               GROUP_3 = p_group_3,
               BRAND_CODE = p_brand_code,
               FALVOR_CODE = p_falvor_code,
               COUNTRY_CODE = p_country_code,
               VOLUME_CODE = p_volume_code,
               VOLUME_CAPICITY = p_volume_capicity,
               PACK_CODE = p_pack_code,
               FULL_NAME = p_full_name,
               SHORT_NAME = p_short_name,
               PURCHASE_UNIT = p_purchase_unit,
               ISSUE_UNIT = p_issue_unit,
               ITEM_DESCE = p_item_desce,
               STATUS = NVL(p_status, 1),
               OFFER_CHECK = NVL(p_offer_check, 2),
               CHECK_INVEST = NVL(p_check_invest, 0),
               APP_ITEM = NVL(p_app_item, 0),
               ITEM_MAX_SALE = NVL(p_item_max_sale, 0),
               IMG = p_img_blob
         WHERE ITEM_CODE = p_item_code;
    ELSE
        v_operation := 'I';

        INSERT INTO COMMDIV.ITEMS (
            ITEM_CODE, MAIN_GROUP, SUB_GROUP,
            GROUP_1, GROUP_2, GROUP_3,
            BRAND_CODE, FALVOR_CODE, COUNTRY_CODE,
            VOLUME_CODE, VOLUME_CAPICITY, PACK_CODE,
            FULL_NAME, SHORT_NAME, PURCHASE_UNIT,
            ISSUE_UNIT, ITEM_DESCE, STATUS,
            OFFER_CHECK, CHECK_INVEST, APP_ITEM,
            ITEM_MAX_SALE, ITEMSSTATUS, IMG)
        VALUES (
            p_item_code, p_main_group, p_sub_group,
            p_group_1, p_group_2, p_group_3,
            p_brand_code, p_falvor_code, p_country_code,
            p_volume_code, p_volume_capicity, p_pack_code,
            p_full_name, p_short_name, p_purchase_unit,
            p_issue_unit, p_item_desce, NVL(p_status, 1),
            NVL(p_offer_check, 2), NVL(p_check_invest, 0), NVL(p_app_item, 0),
            NVL(p_item_max_sale, 0), 0, p_img_blob);
    END IF;

    LOOP
        v_barcode := TRIM(REGEXP_SUBSTR(v_barcodes, '[^,;]+', 1, v_idx));
        EXIT WHEN v_barcode IS NULL;

        BEGIN
            INSERT INTO COMMDIV.ITEM_BARCODE (ITEM_CODE, BARCODE, BARCODE_TYPE, STATUS)
            VALUES (p_item_code, v_barcode, 2, 1);
        EXCEPTION
            WHEN DUP_VAL_ON_INDEX THEN
                SELECT COUNT(1)
                  INTO v_exists
                  FROM COMMDIV.ITEM_BARCODE
                 WHERE ITEM_CODE = p_item_code
                   AND BARCODE = v_barcode;

                IF v_exists = 0 THEN
                    RAISE_APPLICATION_ERROR(-20003, 'الباركود ' || v_barcode || ' مربوط بمادة أخرى');
                END IF;
        END;

        v_idx := v_idx + 1;
    END LOOP;

    IF p_flav_code IS NOT NULL THEN
        SELECT COUNT(1)
          INTO v_exists
          FROM COMMDIV.ITEM_MASTER
         WHERE ITEM_CODE = p_item_code;

        IF v_exists > 0 THEN
            UPDATE COMMDIV.ITEM_MASTER
               SET ITEM_MASTER_CODE = p_flav_code,
                   ITEM_DESC = p_flav_desc
             WHERE ITEM_CODE = p_item_code;
        ELSE
            INSERT INTO COMMDIV.ITEM_MASTER (ITEM_MASTER_CODE, ITEM_CODE, ITEM_DESC)
            VALUES (p_flav_code, p_item_code, p_flav_desc);
        END IF;
    END IF;

    write_log(v_operation);

    COMMIT;
    p_result := 1;
    p_msg := CASE v_operation
        WHEN 'I' THEN 'تم حفظ المادة الجديدة بنجاح - رقم المادة: ' || p_item_code || ' - الاسم: ' || p_short_name
        ELSE 'تم تعديل المادة بنجاح - رقم المادة: ' || p_item_code || ' - الاسم: ' || p_short_name
    END;
EXCEPTION
    WHEN NO_DATA_FOUND THEN
        ROLLBACK;
        p_result := 0;
        p_msg := 'المستخدم غير موجود في COMMDIV.APP_USERS';
    WHEN OTHERS THEN
        ROLLBACK;
        p_result := 0;
        p_msg := SQLERRM;
END SP_SAVE_ITEM_FROM_FORM_DEV;
/
