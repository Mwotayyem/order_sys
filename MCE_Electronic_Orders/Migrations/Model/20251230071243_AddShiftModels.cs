using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MCE_Electronic_Orders.Migrations.Model
{
    public partial class AddShiftModels : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "AGREEMENTS_HISTORY_SRL_NO_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "DTL_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "EL_DSTP_ORDER_DTL_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "ITEM_IMAGES_PK",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "ITEM_SRL_CODE_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "ITEM_TRANSACTION_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "ITEMS_TOTAL_TRANSACTION_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "MCEPOS_ITEMS_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "OFFERS_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "ORDER_NO_MARKET_BRANCH_HD",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "ORDERS_FIN_DETAILS_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "ORDERS_FIN_MASTER_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "ORDERS_STORE_DTL_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "ORDERS_STORE_DTL2_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "PRICE_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "SEQ_ID",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "SEQ_ID_STORE_CHAECK_CHECKITEMS",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "SEQ_ID_STORE_CHAECK_RECEIVED",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "SQ_AspNetRoleClaims",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "SQ_AspNetUserClaims",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "STORE_CHECK_ITEMS_CAPTURENO",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "STORE_CHECK_ITEMS_DTL_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateSequence(
                name: "STORE_CHECK_ITEMS_SEQ",
                schema: "COMMDIV");

            migrationBuilder.CreateTable(
                name: "EL_DSTP_ORDER_HD",
                schema: "COMMDIV",
                columns: table => new
                {
                    DSTP_SRL = table.Column<long>(type: "int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    DSTP_ITEMS_NO = table.Column<long>(type: "int", nullable: false),
                    DSTP_ITEM_BAR = table.Column<string>(type: "int(2000)", nullable: true),
                    DSTP_ITEM_DESC = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    DSTP_CREATE_USER = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    DSTP_CREATE_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    STATUS = table.Column<long>(type: "int", nullable: true),
                    BOOK_NO = table.Column<string>(type: "VARCHAR2(150)", unicode: false, maxLength: 150, nullable: false),
                    DSTP_STORE_NO = table.Column<long>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("EL_DSTP_ORDER_HD_PK", x => x.DSTP_SRL);
                });

            migrationBuilder.CreateTable(
                name: "ITEM_BARCODE",
                schema: "COMMDIV",
                columns: table => new
                {
                    ITEM_CODE = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: false),
                    BARCODE = table.Column<string>(type: "VARCHAR2(13)", unicode: false, maxLength: 13, nullable: false),
                    BARCODE_TYPE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ITEM_BARCODE_PK", x => new { x.ITEM_CODE, x.BARCODE });
                });

            migrationBuilder.CreateTable(
                name: "ITEM_BRAND_CODES",
                schema: "COMMDIV",
                columns: table => new
                {
                    C_CODE = table.Column<decimal>(type: "NUMBER", nullable: false),
                    C_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    C_VALUE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("SYS_C0013491", x => x.C_CODE);
                });

            migrationBuilder.CreateTable(
                name: "ITEM_CATS",
                schema: "COMMDIV",
                columns: table => new
                {
                    CAT_ID = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: true),
                    CAT_AR_DESC = table.Column<string>(type: "VARCHAR2(200)", unicode: false, maxLength: 200, nullable: true),
                    CAT_EN_DESC = table.Column<string>(type: "VARCHAR2(200)", unicode: false, maxLength: 200, nullable: true),
                    SUB_CAT_ID = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: true),
                    SUB_CAT_AR_DESC = table.Column<string>(type: "VARCHAR2(200)", unicode: false, maxLength: 200, nullable: true),
                    SUB_CAT_EN_DESC = table.Column<string>(type: "VARCHAR2(200)", unicode: false, maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                });

            migrationBuilder.CreateTable(
                name: "ITEM_COUNTRY_CODES",
                schema: "COMMDIV",
                columns: table => new
                {
                    C_CODE = table.Column<decimal>(type: "NUMBER", nullable: false),
                    C_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    C_VALUE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("COUNTRY_ITEM_CODES", x => x.C_CODE);
                });

            migrationBuilder.CreateTable(
                name: "ITEM_FLAVOR_CODES",
                schema: "COMMDIV",
                columns: table => new
                {
                    C_CODE = table.Column<decimal>(type: "NUMBER", nullable: false),
                    C_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    C_VALUE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("SYS_C0013493", x => x.C_CODE);
                });

            migrationBuilder.CreateTable(
                name: "ITEM_GROUP_1",
                schema: "COMMDIV",
                columns: table => new
                {
                    GROUP_1 = table.Column<decimal>(type: "NUMBER", nullable: false),
                    GROUP_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ITEM_GROUP_1_PK", x => x.GROUP_1);
                });

            migrationBuilder.CreateTable(
                name: "ITEM_GROUP_2",
                schema: "COMMDIV",
                columns: table => new
                {
                    GROUP_1 = table.Column<decimal>(type: "NUMBER", nullable: false),
                    GROUP_2 = table.Column<decimal>(type: "NUMBER", nullable: false),
                    GROUP_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ITEM_GROUP_2_PK", x => new { x.GROUP_1, x.GROUP_2 });
                });

            migrationBuilder.CreateTable(
                name: "ITEM_GROUP_3",
                schema: "COMMDIV",
                columns: table => new
                {
                    GROUP_2 = table.Column<decimal>(type: "NUMBER", nullable: false),
                    GROUP_3 = table.Column<decimal>(type: "NUMBER", nullable: false),
                    GROUP_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ITEM_GROUP_3_PK", x => new { x.GROUP_2, x.GROUP_3 });
                });

            migrationBuilder.CreateTable(
                name: "ITEM_IMAGES",
                schema: "COMMDIV",
                columns: table => new
                {
                    ID = table.Column<decimal>(type: "INT", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    BARCODE = table.Column<string>(type: "VARCHAR2(13)", unicode: false, maxLength: 13, nullable: true),
                    ITEM_CODE = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: true),
                    IMAGE_FILE = table.Column<byte[]>(type: "BLOB", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ITEM_IMAGES", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "ITEM_MAIN_GROUP_CODES",
                schema: "COMMDIV",
                columns: table => new
                {
                    C_CODE = table.Column<decimal>(type: "NUMBER", nullable: false),
                    C_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    C_VALUE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("SYS_C0013487", x => x.C_CODE);
                });

            migrationBuilder.CreateTable(
                name: "ITEM_MEASUREMENT_CODES",
                schema: "COMMDIV",
                columns: table => new
                {
                    C_CODE = table.Column<decimal>(type: "NUMBER", nullable: false),
                    C_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    C_VALUE = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("SYS_C0013499", x => x.C_CODE);
                });

            migrationBuilder.CreateTable(
                name: "ITEM_PACK_CODES",
                schema: "COMMDIV",
                columns: table => new
                {
                    C_CODE = table.Column<decimal>(type: "NUMBER", nullable: false),
                    C_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    C_VALUE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("SYS_C0013497", x => x.C_CODE);
                });

            migrationBuilder.CreateTable(
                name: "ITEM_PIC",
                schema: "COMMDIV",
                columns: table => new
                {
                    ITM_CODE = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: true),
                    ITM_BARCODE = table.Column<string>(type: "VARCHAR2(20)", unicode: false, maxLength: 20, nullable: true),
                    ITM_SHORTNAME = table.Column<string>(type: "VARCHAR2(200)", unicode: false, maxLength: 200, nullable: true),
                    ITM_IMAGENAME = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                });

            migrationBuilder.CreateTable(
                name: "ITEM_SUB_GROUP_CODES",
                schema: "COMMDIV",
                columns: table => new
                {
                    C_CODE = table.Column<decimal>(type: "NUMBER", nullable: false),
                    C_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    C_VALUE = table.Column<string>(type: "VARCHAR2(5)", unicode: false, maxLength: 5, nullable: true),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true),
                    C_MAIN_GROUP = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("SYS_C0013489", x => x.C_CODE);
                });

            migrationBuilder.CreateTable(
                name: "ITEM_VOLUME_CODES",
                schema: "COMMDIV",
                columns: table => new
                {
                    C_CODE = table.Column<decimal>(type: "NUMBER", nullable: false),
                    C_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    C_VALUE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("SYS_C0013495", x => x.C_CODE);
                });

            migrationBuilder.CreateTable(
                name: "ITEMS",
                schema: "COMMDIV",
                columns: table => new
                {
                    ITEM_CODE = table.Column<string>(type: "VARCHAR2(40)", unicode: false, maxLength: 40, nullable: false),
                    MAIN_GROUP = table.Column<decimal>(type: "NUMBER", nullable: true),
                    SUB_GROUP = table.Column<decimal>(type: "NUMBER", nullable: true),
                    GROUP_1 = table.Column<decimal>(type: "NUMBER", nullable: true),
                    GROUP_2 = table.Column<decimal>(type: "NUMBER", nullable: true),
                    GROUP_3 = table.Column<decimal>(type: "NUMBER", nullable: true),
                    BRAND_CODE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    FALVOR_CODE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    VOLUME_CODE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    VOLUME_CAPICITY = table.Column<decimal>(type: "NUMBER", nullable: true),
                    PACK_CODE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    FULL_NAME = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    SHORT_NAME = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    PURCHASE_UNIT = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ISSUE_UNIT = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ITEM_DESCE = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ITEM_SRL_CODE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    COUNTRY_CODE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    OFFER_CHECK = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ITEM_MAX_SALE = table.Column<decimal>(type: "NUMBER", nullable: true, defaultValueSql: "0"),
                    CHECK_INVEST = table.Column<decimal>(type: "NUMBER", nullable: true),
                    APP_ITEM = table.Column<decimal>(type: "NUMBER", nullable: true, defaultValueSql: "0"),
                    NEW_APP_ITEM = table.Column<decimal>(type: "NUMBER", nullable: true, defaultValueSql: "0"),
                    RELATED_BARCODES = table.Column<string>(type: "VARCHAR2(1500)", unicode: false, maxLength: 1500, nullable: true),
                    IMG = table.Column<byte[]>(type: "BLOB", nullable: true),
                    ITEMSSTATUS = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("SYS_C0013551", x => x.ITEM_CODE);
                });

            migrationBuilder.CreateTable(
                name: "ITEMS_MARKET",
                schema: "COMMDIV",
                columns: table => new
                {
                    MARKET_ID = table.Column<decimal>(type: "NUMBER", nullable: false),
                    AGR_NO = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ITEMS_MARKET_PK", x => new { x.AGR_NO, x.MARKET_ID });
                });

            migrationBuilder.CreateTable(
                name: "ITEMS_TOTAL_TRANSACTION",
                schema: "COMMDIV",
                columns: table => new
                {
                    ITEM_NO = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: false),
                    ORIGINAL_QTY = table.Column<decimal>(type: "NUMBER(38)", nullable: true),
                    DAMAGED_QTY = table.Column<decimal>(type: "NUMBER(38)", nullable: true),
                    NET_QTY = table.Column<decimal>(type: "NUMBER(38)", nullable: true),
                    LIMIT_QTY = table.Column<decimal>(type: "NUMBER(38)", nullable: true),
                    STOREID = table.Column<decimal>(type: "NUMBER(38)", nullable: true),
                    TRANS_ID = table.Column<decimal>(type: "NUMBER(38)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ITEMS_TOTAL_TRANSACTION_PK", x => x.ITEM_NO);
                });

            migrationBuilder.CreateTable(
                name: "MARKET_BRANCH_HD",
                schema: "COMMDIV",
                columns: table => new
                {
                    ORDER_NO = table.Column<long>(type: "int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    COMP_NO = table.Column<long>(type: "int", nullable: true),
                    COMP_NAME = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    AGG_NO = table.Column<long>(type: "int", nullable: true),
                    REQUSET_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    RECEIPT_SER = table.Column<long>(type: "int", nullable: true),
                    STATUS = table.Column<long>(type: "INT", nullable: true),
                    CREATED_USER = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    MODIFIED_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    MODIFIED_USER = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    FLAG = table.Column<long>(type: "int", nullable: false, defaultValueSql: "0 "),
                    BRANCH_NO = table.Column<long>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("MARKET_BRANCH_HD_PK", x => x.ORDER_NO);
                });

            migrationBuilder.CreateTable(
                name: "MARKET_CODES",
                schema: "COMMDIV",
                columns: table => new
                {
                    C_CODE = table.Column<decimal>(type: "NUMBER", nullable: false),
                    C_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    C_VALUE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true),
                    C_MARKET_IN_STORE = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("SYS_C0013509", x => x.C_CODE);
                });

            migrationBuilder.CreateTable(
                name: "MCE_STORE",
                schema: "COMMDIV",
                columns: table => new
                {
                    STORE_NO = table.Column<long>(type: "int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    STORE_DESC = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    STORE_STATUS = table.Column<long>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("TRANS_ITEM_NO_PK", x => x.STORE_NO);
                });

            migrationBuilder.CreateTable(
                name: "MCECARDSWAP",
                schema: "COMMDIV",
                columns: table => new
                {
                    ID = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    CARDSEQUENCE = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MCECARDSWAP", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "MEPS_DETAILS",
                schema: "COMMDIV",
                columns: table => new
                {
                    ID = table.Column<decimal>(type: "NUMBER", nullable: true),
                    PHONE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    NEW_MARKET2 = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    FULL_PERSO = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    DELIVERED_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    NAT_NO = table.Column<decimal>(type: "NUMBER", nullable: true),
                    PATCH_DATE = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: true),
                    USER_NAME = table.Column<string>(type: "VARCHAR2(50)", unicode: false, maxLength: 50, nullable: true),
                    DELIVERED_MARKET = table.Column<string>(type: "VARCHAR2(50)", unicode: false, maxLength: 50, nullable: true),
                    FLAG = table.Column<decimal>(type: "NUMBER", nullable: true),
                    MARKET_ID = table.Column<decimal>(type: "NUMBER", nullable: true),
                    REFUND_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    NEW_SERIAL = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                });

            migrationBuilder.CreateTable(
                name: "MEPS_MASTER",
                schema: "COMMDIV",
                columns: table => new
                {
                    ID = table.Column<decimal>(type: "NUMBER", nullable: false),
                    NAT_NO = table.Column<decimal>(type: "NUMBER", nullable: true),
                    FULL_NAME = table.Column<string>(type: "NVARCHAR2(90)", maxLength: 90, nullable: true)
                },
                constraints: table =>
                {
                });

            migrationBuilder.CreateTable(
                name: "OFFERS",
                schema: "COMMDIV",
                columns: table => new
                {
                    OFFER_NO = table.Column<decimal>(type: "NUMBER", nullable: false),
                    OFFER_YEAR = table.Column<decimal>(type: "NUMBER", nullable: false, defaultValueSql: "TO_NUMBER(TO_CHAR(SYSDATE,'YYYY'))"),
                    OFFER_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    OFFER_CODE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    OFFER_START_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    OFFER_END_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    EXTEND_REASON = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    CANCEL_REASON = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true),
                    PRINT_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    OFFER_COMPANY = table.Column<decimal>(type: "NUMBER", nullable: true),
                    OFFER_SPECIAL_NOTE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    END_NOW = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("OFFERS_PK", x => new { x.OFFER_NO, x.OFFER_YEAR });
                });

            migrationBuilder.CreateTable(
                name: "ORDERS_LOOKUP_TABLE",
                schema: "COMMDIV",
                columns: table => new
                {
                    TYPE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    CODE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    DESCERTION = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                });

            migrationBuilder.CreateTable(
                name: "ORDERS_STORS_HD",
                schema: "COMMDIV",
                columns: table => new
                {
                    ORDERS_REQ_NO = table.Column<decimal>(type: "NUMBER", nullable: false),
                    ORDERS_LINK_NO = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ORDERS_START_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    ORDERS_EXDATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    ORDERS_STORE_NO = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ORDERS_STATUS = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ORDERS_STATUS_DESC = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    ORDERS_UNIT = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ORDERS_UNIT_DESC = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    ORDERS_REQUSET_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    ORDERS_RECEIPT_SER = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ORDERS_CREATEDUSER = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    ORDERS_CREATEDDATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    ORDERS_MODIFIEDUSER = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    ORDERS_MARKETID = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ORDERS_FLAG = table.Column<decimal>(type: "NUMBER", nullable: false),
                    ORDER_MARKET_NAME = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    ORDERS_MODIFIEDDATE = table.Column<DateTime>(type: "DATE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ORDERS_STORS_HD_PK", x => x.ORDERS_REQ_NO);
                });

            migrationBuilder.CreateTable(
                name: "ORDERS_VOUCHER_MASTER",
                schema: "COMMDIV",
                columns: table => new
                {
                    VOUCHER_NO = table.Column<string>(type: "VARCHAR2(9)", unicode: false, maxLength: 9, nullable: false),
                    MASTER_SEQ = table.Column<int>(type: "int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MARKET_NO = table.Column<int>(type: "int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    MARKET_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    SUPPLIER_NO = table.Column<int>(type: "int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    SUPPLIER_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    TOTAL_VAL = table.Column<decimal>(type: "NUMBER(20,3)", nullable: true),
                    DATE_TRN = table.Column<DateTime>(type: "DATE", nullable: false),
                    USER_MAN = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: false),
                    SUM_COST_VAL = table.Column<decimal>(type: "NUMBER(20,3)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    SUM_PRICE_VAL = table.Column<decimal>(type: "NUMBER(20,3)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    VOUCHER_NOTE = table.Column<string>(type: "VARCHAR2(300)", unicode: false, maxLength: 300, nullable: true),
                    VOUCHER_STATUS = table.Column<int>(type: "NUMBER(2)", precision: 2, nullable: true)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    VOUCHER_TYPE = table.Column<int>(type: "NUMBER(2)", precision: 2, nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    TO_FINC_USER = table.Column<string>(type: "VARCHAR2(255)", unicode: false, maxLength: 255, nullable: true),
                    TO_FINC_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    UPDATE_FLAG = table.Column<int>(type: "NUMBER(2)", precision: 2, nullable: true)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    SUPPLIER_NAT_ID = table.Column<int>(type: "int", nullable: true)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    COMP_VOUNO = table.Column<int>(type: "int", nullable: true)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    USERNAME_DELETED = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    DATE_DELETED = table.Column<DateTime>(type: "DATE", nullable: true),
                    DELETE_NOTE = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: false),
                    BATCH_NO = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: false),
                    FLAG = table.Column<int>(type: "int", nullable: true)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1")
                },
                constraints: table =>
                {
                    table.PrimaryKey("ORDERS_VOCHER_MASTER_PK", x => x.VOUCHER_NO);
                });

            migrationBuilder.CreateTable(
                name: "Persons",
                schema: "COMMDIV",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Persons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "STORE_CHECK_ITEMS_CHECK_DTL",
                schema: "COMMDIV",
                columns: table => new
                {
                    SEQ = table.Column<long>(type: "int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    CAPTURE_NO = table.Column<long>(type: "INT", nullable: true)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    SEQ_DTL = table.Column<long>(type: "int", nullable: true)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    BATCH_NO = table.Column<string>(type: "VARCHAR2(150)", unicode: false, maxLength: 150, nullable: true),
                    CHECK_QTY = table.Column<long>(type: "INT", nullable: true)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    START_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    END_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    RESULT_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    CREATED_USER = table.Column<string>(type: "VARCHAR2(150)", unicode: false, maxLength: 150, nullable: true),
                    CARETED_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    PROVENANCE_COUNTRY = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    CHECK_NOTES = table.Column<string>(type: "VARCHAR2(1000)", unicode: false, maxLength: 1000, nullable: true),
                    ENTER_DATE = table.Column<DateTime>(type: "DATE", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("STORE_CHECK_ITEMS_CHECK__PK", x => x.SEQ);
                });

            migrationBuilder.CreateTable(
                name: "STORE_CHECK_ITEMS_HD",
                schema: "COMMDIV",
                columns: table => new
                {
                    CAPTURENO = table.Column<long>(type: "int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    DESCRIPTION = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    COMPNO = table.Column<long>(type: "int", nullable: true),
                    COMPNAME = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    AGGNO = table.Column<long>(type: "int", nullable: true),
                    ENTERDATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    STATUS = table.Column<long>(type: "int", nullable: true),
                    CREATEDUSER = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    STRDATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    ENDDATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    BOOKNO = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    BOOKDATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    FLAG = table.Column<long>(type: "int", nullable: false, defaultValueSql: "0"),
                    SUPPLY_SUBJECT = table.Column<string>(type: "int(2000)", nullable: true),
                    QTY_P = table.Column<string>(type: "VARCHAR2(255)", unicode: false, maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("STORE_CHECK_ITEMS_HD_PK", x => x.CAPTURENO);
                });

            migrationBuilder.CreateTable(
                name: "STORE_RECYCLING",
                schema: "COMMDIV",
                columns: table => new
                {
                    ITEM_CODE = table.Column<decimal>(type: "NUMBER", nullable: false),
                    STORED_FROM = table.Column<decimal>(type: "NUMBER", nullable: false),
                    TRANS_DATE = table.Column<DateTime>(type: "DATE", nullable: false, defaultValueSql: "sysdate\n"),
                    ITEM_PARCODE = table.Column<string>(type: "VARCHAR2(200)", unicode: false, maxLength: 200, nullable: true),
                    STORED_TO = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ITEM_QTY = table.Column<decimal>(type: "NUMBER", nullable: true),
                    TRANS_STATUES = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("STORE_RECYCLING_PK", x => new { x.ITEM_CODE, x.STORED_FROM, x.TRANS_DATE });
                });

            migrationBuilder.CreateTable(
                name: "EL_DSTP_ORDER_DTL",
                schema: "COMMDIV",
                columns: table => new
                {
                    DSTP_SEQ = table.Column<long>(type: "int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    DSTP_DTL_SER = table.Column<long>(type: "int", nullable: true),
                    DSTP_DTL_ITEM_NAME = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    DSTP_DTL_MARKET_ID = table.Column<long>(type: "int", nullable: true),
                    DSTP_DTL_MARKET_NAME = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    DSTP_ITEM_QTY = table.Column<long>(type: "int", nullable: true),
                    DSTPITENNUM = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: true),
                    FLAG = table.Column<long>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("EL_DSTP_ORDER_DTL_PK", x => x.DSTP_SEQ);
                    table.ForeignKey(
                        name: "EL_DSTP_ORDER_DTL_FK",
                        column: x => x.DSTP_DTL_SER,
                        principalSchema: "COMMDIV",
                        principalTable: "EL_DSTP_ORDER_HD",
                        principalColumn: "DSTP_SRL",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ITEM_PRICE",
                schema: "COMMDIV",
                columns: table => new
                {
                    ITEM_CODE = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: false),
                    ITEM_BARCODE = table.Column<string>(type: "VARCHAR2(13)", unicode: false, maxLength: 13, nullable: false),
                    ITEM_PRICE_TYPE = table.Column<decimal>(type: "INT", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    ITEM_PURCAHSE_TAX = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ITEM_SALE_TAX = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ITEM_PROFIT_PRCNT = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ITEM_SALE_PRICE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    STATUS = table.Column<decimal>(type: "INT", nullable: true),
                    ITEM_NEW_PRICE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ITEM_PRICE_STATUS = table.Column<decimal>(type: "INT", nullable: true),
                    MCE_PROFIT_METHOD = table.Column<string>(type: "CHAR(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: true),
                    ItemCode1 = table.Column<string>(type: "VARCHAR2(40)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ITEM_PRICE_PK01", x => new { x.ITEM_CODE, x.ITEM_BARCODE, x.ITEM_PRICE_TYPE });
                    table.ForeignKey(
                        name: "FK_ITEM_PRICE_ITEMS_ItemCode1",
                        column: x => x.ItemCode1,
                        principalSchema: "COMMDIV",
                        principalTable: "ITEMS",
                        principalColumn: "ITEM_CODE",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ItemsTotalTransactionItemsTotalTransaction",
                schema: "COMMDIV",
                columns: table => new
                {
                    ItemsTotalItemNo = table.Column<string>(type: "VARCHAR2(500)", nullable: false),
                    ItemsTotal_CollectionsItemNo = table.Column<string>(type: "VARCHAR2(500)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemsTotalTransactionItemsTotalTransaction", x => new { x.ItemsTotalItemNo, x.ItemsTotal_CollectionsItemNo });
                    table.ForeignKey(
                        name: "FK_ItemsTotalTransactionItemsTotalTransaction_ITEMS_TOTAL_TRANSACTION_ItemsTotal_CollectionsItemNo",
                        column: x => x.ItemsTotal_CollectionsItemNo,
                        principalSchema: "COMMDIV",
                        principalTable: "ITEMS_TOTAL_TRANSACTION",
                        principalColumn: "ITEM_NO",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ItemsTotalTransactionItemsTotalTransaction_ITEMS_TOTAL_TRANSACTION_ItemsTotalItemNo",
                        column: x => x.ItemsTotalItemNo,
                        principalSchema: "COMMDIV",
                        principalTable: "ITEMS_TOTAL_TRANSACTION",
                        principalColumn: "ITEM_NO",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MARKET_BRANCH_DTL",
                schema: "COMMDIV",
                columns: table => new
                {
                    ORDER_NO = table.Column<long>(type: "INT", nullable: false),
                    ITEM_NO = table.Column<long>(type: "Int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    ITEM_NAME = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    ITEM_QTY = table.Column<long>(type: "int", nullable: true)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    ITEM_STATUS = table.Column<long>(type: "int", nullable: true)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    CREATED_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    CREATED_USER = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    BARCODE = table.Column<string>(type: "VARCHAR2(13)", unicode: false, maxLength: 13, nullable: true),
                    MODIFIED_USER = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    MODIFIED_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    ITEM_PRICE = table.Column<decimal>(type: "FLOAT", nullable: true),
                    ITEM_TOTAL_PRICE = table.Column<decimal>(type: "FLOAT", nullable: true),
                    BRANCH_ID_NO = table.Column<long>(type: "int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    STORE_ID = table.Column<long>(type: "Int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1")
                },
                constraints: table =>
                {
                    table.PrimaryKey("MARKET_BRANCH_DTL_PK", x => new { x.ORDER_NO, x.ITEM_NO });
                    table.ForeignKey(
                        name: "MARKET_BRANCH_DTL_FK",
                        column: x => x.ORDER_NO,
                        principalSchema: "COMMDIV",
                        principalTable: "MARKET_BRANCH_HD",
                        principalColumn: "ORDER_NO",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OFFER_ITEMS",
                schema: "COMMDIV",
                columns: table => new
                {
                    AGRMNT_NO = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: false),
                    ITEM_CODE = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: false),
                    ITEM_BARCODE = table.Column<string>(type: "VARCHAR2(13)", unicode: false, maxLength: 13, nullable: false),
                    OFFER_NO = table.Column<decimal>(type: "NUMBER", nullable: false),
                    OFFER_YEAR = table.Column<decimal>(type: "NUMBER", nullable: false, defaultValueSql: "TO_NUMBER(TO_CHAR(SYSDATE,'YYYY'))"),
                    ITEM_OFFER_PRICE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ITEM_CURR_PRICE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ITEM_MCE_COST = table.Column<decimal>(type: "NUMBER", nullable: true),
                    ITEM_COMPANY_COST = table.Column<decimal>(type: "NUMBER", nullable: true),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true),
                    OFFER_QTY = table.Column<decimal>(type: "NUMBER", nullable: true),
                    OFFER_TYPE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    OFFER_FREE_QTY = table.Column<decimal>(type: "NUMBER", nullable: true),
                    OFFER_FREE_PRICE = table.Column<decimal>(type: "NUMBER", nullable: true),
                    OFFER_FREE_ITEMS = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("OFFER_ITEMS_NEW_PK", x => new { x.AGRMNT_NO, x.ITEM_CODE, x.ITEM_BARCODE, x.OFFER_NO, x.OFFER_YEAR });
                    table.ForeignKey(
                        name: "OFFER_ITEMS_R01",
                        columns: x => new { x.OFFER_NO, x.OFFER_YEAR },
                        principalSchema: "COMMDIV",
                        principalTable: "OFFERS",
                        principalColumns: new[] { "OFFER_NO", "OFFER_YEAR" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OFFER_MARKETS",
                schema: "COMMDIV",
                columns: table => new
                {
                    OFFER_NO = table.Column<decimal>(type: "NUMBER", nullable: false),
                    MARKET_NO = table.Column<decimal>(type: "NUMBER", nullable: false),
                    OFFER_YEAR = table.Column<decimal>(type: "NUMBER", nullable: false, defaultValueSql: "TO_NUMBER(TO_CHAR(SYSDATE,'YYYY'))"),
                    STATUS = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("OFFER_MARKETS_PK", x => new { x.OFFER_NO, x.MARKET_NO, x.OFFER_YEAR });
                    table.ForeignKey(
                        name: "OFFER_MARKETS_R01",
                        columns: x => new { x.OFFER_NO, x.OFFER_YEAR },
                        principalSchema: "COMMDIV",
                        principalTable: "OFFERS",
                        principalColumns: new[] { "OFFER_NO", "OFFER_YEAR" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ORDERS_STORE_DTL",
                schema: "COMMDIV",
                columns: table => new
                {
                    ORDER_DTL_NO = table.Column<decimal>(type: "NUMBER", nullable: false),
                    DTL_ITEMNO = table.Column<decimal>(type: "NUMBER", nullable: false),
                    DTL_STORE_SEQ = table.Column<decimal>(type: "NUMBER", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    DTL_ITEMBAR = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    DTL_FLAG = table.Column<decimal>(type: "NUMBER", nullable: false),
                    DTL_ITEM_DESC = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    DTL_ITEM_QTY = table.Column<decimal>(type: "NUMBER", nullable: true),
                    DTL_STORE_NO = table.Column<decimal>(type: "NUMBER", nullable: true),
                    CREATED_USER = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    DTL_MARKET_ID = table.Column<decimal>(type: "NUMBER", nullable: true),
                    DTL_MODIFIED_USER = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    DTL_MODIFIED_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    DTL_CQTY = table.Column<decimal>(type: "NUMBER", nullable: true),
                    DTL_ITEMSTATUS = table.Column<decimal>(type: "NUMBER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ORDERS_STORE_DTL_PK", x => new { x.ORDER_DTL_NO, x.DTL_ITEMNO, x.DTL_STORE_SEQ });
                    table.ForeignKey(
                        name: "SYS_C0016343",
                        column: x => x.ORDER_DTL_NO,
                        principalSchema: "COMMDIV",
                        principalTable: "ORDERS_STORS_HD",
                        principalColumn: "ORDERS_REQ_NO",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ORDERS_VOUCHER_DETAILS",
                schema: "COMMDIV",
                columns: table => new
                {
                    ITEM_NO = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: false),
                    DTLS_SEQ = table.Column<int>(type: "int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    AGG_NO = table.Column<int>(type: "int", nullable: true),
                    ITEM_DESC = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    COST_VAL = table.Column<decimal>(type: "NUMBER(20,3)", nullable: false),
                    PRICE_VAL = table.Column<decimal>(type: "NUMBER(20,3)", nullable: false),
                    QTY = table.Column<int>(type: "int", nullable: false),
                    TOTAL_VAL = table.Column<decimal>(type: "NUMBER(20,3)", nullable: false),
                    COST_DIFF = table.Column<decimal>(type: "NUMBER(20,3)", nullable: false),
                    PRICE_DIFF = table.Column<decimal>(type: "NUMBER(20,3)", nullable: false),
                    DTLS_VOUCHER_NO = table.Column<string>(type: "VARCHAR2(9)", unicode: false, maxLength: 9, nullable: true),
                    RETURN_REASON = table.Column<int>(type: "NUMBER(3)", precision: 3, nullable: false),
                    BARCODE = table.Column<string>(type: "VARCHAR2(13)", unicode: false, maxLength: 13, nullable: false),
                    NOTES = table.Column<string>(type: "VARCHAR2(500)", unicode: false, maxLength: 500, nullable: true),
                    UPDATE_QTY_FLAG = table.Column<int>(type: "int", nullable: true, defaultValueSql: "0\n")
                },
                constraints: table =>
                {
                    table.PrimaryKey("ORDERS_VOUCHER_DETAILS_PK", x => new { x.ITEM_NO, x.DTLS_SEQ });
                    table.ForeignKey(
                        name: "VOUCHER_DETAILS_VOUCHER_NO_FK",
                        column: x => x.DTLS_VOUCHER_NO,
                        principalSchema: "COMMDIV",
                        principalTable: "ORDERS_VOUCHER_MASTER",
                        principalColumn: "VOUCHER_NO",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ShiftAssignments",
                schema: "COMMDIV",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    PersonId = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ShiftDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    Month = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Year = table.Column<int>(type: "NUMBER(10)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShiftAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShiftAssignments_Persons_PersonId",
                        column: x => x.PersonId,
                        principalSchema: "COMMDIV",
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "STORE_CHECK_ITEMS_DTL",
                schema: "COMMDIV",
                columns: table => new
                {
                    SEQ = table.Column<long>(type: "int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    ITEMNO = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: false),
                    ITEMQTY = table.Column<long>(type: "int", nullable: true),
                    RESULT = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: false),
                    NOTE = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    BOOKNO = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    CAPTURENO = table.Column<long>(type: "int", nullable: true),
                    BARCODE = table.Column<string>(type: "VARCHAR2(15)", unicode: false, maxLength: 15, nullable: true),
                    COST_PRICE = table.Column<decimal>(type: "NUMBER(20,3)", nullable: true),
                    RESULT_NOTE = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    RESULT_BOOKNO = table.Column<string>(type: "VARCHAR2(250)", unicode: false, maxLength: 250, nullable: true),
                    RESULT_BOOKDATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    TEST_RESULT = table.Column<long>(type: "NUMBER(19)", unicode: false, maxLength: 30, nullable: true),
                    STORE_ID = table.Column<long>(type: "int", nullable: true),
                    BATCH_NO = table.Column<string>(type: "VARCHAR2(150)", unicode: false, maxLength: 150, nullable: true),
                    LAP_RESULT = table.Column<long>(type: "int", nullable: true),
                    LAP_BOOKNO = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: false),
                    LAP_NOTS = table.Column<string>(type: "VARCHAR2(30)", unicode: false, maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("STORE_CHECK_ITEMS_DTL_PK", x => x.SEQ);
                    table.ForeignKey(
                        name: "FK_STORE_CHECK_ITEMS_DTL",
                        column: x => x.CAPTURENO,
                        principalSchema: "COMMDIV",
                        principalTable: "STORE_CHECK_ITEMS_HD",
                        principalColumn: "CAPTURENO",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "STORE_CHECK_ITEMS_RECEIVED_DTL",
                schema: "COMMDIV",
                columns: table => new
                {
                    SEQ = table.Column<long>(type: "int", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    CAPTURE_NO = table.Column<long>(type: "int", nullable: true),
                    SEQ_DTL = table.Column<long>(type: "int", nullable: true),
                    BATCH_NO = table.Column<string>(type: "VARCHAR2(150)", unicode: false, maxLength: 150, nullable: true),
                    RECEIVED_QTY = table.Column<long>(type: "int", nullable: true),
                    START_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    END_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    RESULT_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    RESULT = table.Column<string>(type: "VARCHAR2(150)", unicode: false, maxLength: 150, nullable: true),
                    STORE_ID = table.Column<long>(type: "int", nullable: true),
                    CREATED_USER = table.Column<string>(type: "VARCHAR2(150)", unicode: false, maxLength: 150, nullable: true),
                    CARETED_DATE = table.Column<DateTime>(type: "DATE", nullable: true),
                    UPDATE_QTY_FLAG = table.Column<decimal>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("STORE_CHECK_ITEMS_RECEIVED__PK", x => x.SEQ);
                    table.ForeignKey(
                        name: "CAPTURE_NO_HD",
                        column: x => x.CAPTURE_NO,
                        principalSchema: "COMMDIV",
                        principalTable: "STORE_CHECK_ITEMS_HD",
                        principalColumn: "CAPTURENO",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "SEQ_DTL",
                        column: x => x.SEQ_DTL,
                        principalSchema: "COMMDIV",
                        principalTable: "STORE_CHECK_ITEMS_DTL",
                        principalColumn: "SEQ",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EL_DSTP_ORDER_DTL_DSTP_DTL_SER",
                schema: "COMMDIV",
                table: "EL_DSTP_ORDER_DTL",
                column: "DSTP_DTL_SER");

            migrationBuilder.CreateIndex(
                name: "ITEM_BARCODE_UNIQUE",
                schema: "COMMDIV",
                table: "ITEM_BARCODE",
                column: "BARCODE",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ITEM_CODE_UNIQUE",
                schema: "COMMDIV",
                table: "ITEM_BARCODE",
                column: "ITEM_CODE",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ITEM_PRICE_IDX01",
                schema: "COMMDIV",
                table: "ITEM_PRICE",
                columns: new[] { "ITEM_PRICE_TYPE", "ITEM_BARCODE" });

            migrationBuilder.CreateIndex(
                name: "IX_ITEM_PRICE_ItemCode1",
                schema: "COMMDIV",
                table: "ITEM_PRICE",
                column: "ItemCode1");

            migrationBuilder.CreateIndex(
                name: "IDX_0005",
                schema: "COMMDIV",
                table: "ITEMS",
                column: "SHORT_NAME");

            migrationBuilder.CreateIndex(
                name: "IX_ItemsTotalTransactionItemsTotalTransaction_ItemsTotal_CollectionsItemNo",
                schema: "COMMDIV",
                table: "ItemsTotalTransactionItemsTotalTransaction",
                column: "ItemsTotal_CollectionsItemNo");

            migrationBuilder.CreateIndex(
                name: "IDX_03",
                schema: "COMMDIV",
                table: "OFFER_ITEMS",
                column: "ITEM_CODE");

            migrationBuilder.CreateIndex(
                name: "IDX_COMP",
                schema: "COMMDIV",
                table: "OFFER_ITEMS",
                column: "ITEM_COMPANY_COST");

            migrationBuilder.CreateIndex(
                name: "IDX_MCE",
                schema: "COMMDIV",
                table: "OFFER_ITEMS",
                column: "ITEM_MCE_COST");

            migrationBuilder.CreateIndex(
                name: "IDX_YEAR",
                schema: "COMMDIV",
                table: "OFFER_ITEMS",
                column: "OFFER_YEAR");

            migrationBuilder.CreateIndex(
                name: "IDX01",
                schema: "COMMDIV",
                table: "OFFER_ITEMS",
                columns: new[] { "ITEM_CODE", "STATUS" });

            migrationBuilder.CreateIndex(
                name: "IDX02",
                schema: "COMMDIV",
                table: "OFFER_ITEMS",
                columns: new[] { "STATUS", "ITEM_CODE", "OFFER_NO", "OFFER_YEAR" });

            migrationBuilder.CreateIndex(
                name: "IX_OFFER_ITEMS_OFFER_NO_OFFER_YEAR",
                schema: "COMMDIV",
                table: "OFFER_ITEMS",
                columns: new[] { "OFFER_NO", "OFFER_YEAR" });

            migrationBuilder.CreateIndex(
                name: "OFFER_ITEMS_NEW_PK",
                schema: "COMMDIV",
                table: "OFFER_ITEMS",
                columns: new[] { "AGRMNT_NO", "ITEM_CODE", "ITEM_BARCODE", "OFFER_NO", "OFFER_YEAR" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IDX_MARKET",
                schema: "COMMDIV",
                table: "OFFER_MARKETS",
                column: "MARKET_NO");

            migrationBuilder.CreateIndex(
                name: "IDX_OFF_YEAR",
                schema: "COMMDIV",
                table: "OFFER_MARKETS",
                column: "OFFER_YEAR");

            migrationBuilder.CreateIndex(
                name: "IDX_OFFER",
                schema: "COMMDIV",
                table: "OFFER_MARKETS",
                column: "OFFER_NO");

            migrationBuilder.CreateIndex(
                name: "IDX03",
                schema: "COMMDIV",
                table: "OFFER_MARKETS",
                columns: new[] { "STATUS", "MARKET_NO", "OFFER_NO", "OFFER_YEAR" });

            migrationBuilder.CreateIndex(
                name: "IX_OFFER_MARKETS_OFFER_NO_OFFER_YEAR",
                schema: "COMMDIV",
                table: "OFFER_MARKETS",
                columns: new[] { "OFFER_NO", "OFFER_YEAR" });

            migrationBuilder.CreateIndex(
                name: "OFFER_MARKETS_PK",
                schema: "COMMDIV",
                table: "OFFER_MARKETS",
                columns: new[] { "OFFER_NO", "MARKET_NO", "OFFER_YEAR" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "OFFER_CODE_IDX",
                schema: "COMMDIV",
                table: "OFFERS",
                column: "OFFER_CODE");

            migrationBuilder.CreateIndex(
                name: "OFFER_YEAR_IDX",
                schema: "COMMDIV",
                table: "OFFERS",
                column: "OFFER_YEAR");

            migrationBuilder.CreateIndex(
                name: "OFFERS_PK",
                schema: "COMMDIV",
                table: "OFFERS",
                columns: new[] { "OFFER_NO", "OFFER_YEAR" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ORDERS_VOUCHER_DETAILS_DTLS_VOUCHER_NO",
                schema: "COMMDIV",
                table: "ORDERS_VOUCHER_DETAILS",
                column: "DTLS_VOUCHER_NO");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftAssignments_PersonId",
                schema: "COMMDIV",
                table: "ShiftAssignments",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_STORE_CHECK_ITEMS_DTL_CAPTURENO",
                schema: "COMMDIV",
                table: "STORE_CHECK_ITEMS_DTL",
                column: "CAPTURENO");

            migrationBuilder.CreateIndex(
                name: "IX_STORE_CHECK_ITEMS_RECEIVED_DTL_CAPTURE_NO",
                schema: "COMMDIV",
                table: "STORE_CHECK_ITEMS_RECEIVED_DTL",
                column: "CAPTURE_NO");

            migrationBuilder.CreateIndex(
                name: "IX_STORE_CHECK_ITEMS_RECEIVED_DTL_SEQ_DTL",
                schema: "COMMDIV",
                table: "STORE_CHECK_ITEMS_RECEIVED_DTL",
                column: "SEQ_DTL");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EL_DSTP_ORDER_DTL",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_BARCODE",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_BRAND_CODES",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_CATS",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_COUNTRY_CODES",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_FLAVOR_CODES",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_GROUP_1",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_GROUP_2",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_GROUP_3",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_IMAGES",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_MAIN_GROUP_CODES",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_MEASUREMENT_CODES",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_PACK_CODES",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_PIC",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_PRICE",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_SUB_GROUP_CODES",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEM_VOLUME_CODES",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEMS_MARKET",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ItemsTotalTransactionItemsTotalTransaction",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "MARKET_BRANCH_DTL",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "MARKET_CODES",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "MCE_STORE",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "MCECARDSWAP",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "MEPS_DETAILS",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "MEPS_MASTER",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "OFFER_ITEMS",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "OFFER_MARKETS",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ORDERS_LOOKUP_TABLE",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ORDERS_STORE_DTL",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ORDERS_VOUCHER_DETAILS",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ShiftAssignments",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "STORE_CHECK_ITEMS_CHECK_DTL",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "STORE_CHECK_ITEMS_RECEIVED_DTL",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "STORE_RECYCLING",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "EL_DSTP_ORDER_HD",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEMS",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ITEMS_TOTAL_TRANSACTION",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "MARKET_BRANCH_HD",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "OFFERS",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ORDERS_STORS_HD",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "ORDERS_VOUCHER_MASTER",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "Persons",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "STORE_CHECK_ITEMS_DTL",
                schema: "COMMDIV");

            migrationBuilder.DropTable(
                name: "STORE_CHECK_ITEMS_HD",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "AGREEMENTS_HISTORY_SRL_NO_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "DTL_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "EL_DSTP_ORDER_DTL_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "ITEM_IMAGES_PK",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "ITEM_SRL_CODE_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "ITEM_TRANSACTION_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "ITEMS_TOTAL_TRANSACTION_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "MCEPOS_ITEMS_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "OFFERS_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "ORDER_NO_MARKET_BRANCH_HD",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "ORDERS_FIN_DETAILS_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "ORDERS_FIN_MASTER_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "ORDERS_STORE_DTL_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "ORDERS_STORE_DTL2_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "PRICE_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "SEQ_ID",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "SEQ_ID_STORE_CHAECK_CHECKITEMS",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "SEQ_ID_STORE_CHAECK_RECEIVED",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "SQ_AspNetRoleClaims",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "SQ_AspNetUserClaims",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "STORE_CHECK_ITEMS_CAPTURENO",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "STORE_CHECK_ITEMS_DTL_SEQ",
                schema: "COMMDIV");

            migrationBuilder.DropSequence(
                name: "STORE_CHECK_ITEMS_SEQ",
                schema: "COMMDIV");
        }
    }
}
