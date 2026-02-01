Imports CrystalDecisions.CrystalReports.Engine
Imports Oracle.ManagedDataAccess.Client

Public Class InputCardAuto
    Dim _BookNo As String

    Private Sub InputCard_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load
        Try
            'Dim screenHeight As Integer = My.Computer.Screen.Bounds.Height
            'Dim screenWidth As Integer = My.Computer.Screen.Bounds.Width
            'Me.Height = screenHeight
            'Me.Width = screenWidth
            If LocalCon Is Nothing Then
                LocalCon = New OracleConnection(LocalPath)
            End If
            OraConnString(LocalPath)
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Sub BtnExit_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnExit.Click
        Me.Close()
    End Sub
    Private Sub BtnPrintReport_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnPrintReport.Click
        Dim Str1, Str2 As String
        Try
            ' الحصول على رقم الدفتر
            '_BookNo = "ش م ن 1/ 28/ شهر5" 
            Dim BookYear As String = Format(DTP1.Value, "yyyy") ' أخذ السنة فقط من التاريخ المختار

            ' الاستعلام الأول حسب السوق
            Str1 = "SELECT CA_MARKET_ID, MARKETSDATA.GetMarketDesc(CA_MARKET_ID) MarketName, Count(CA_SERIAL) CNT, Sum(to_number(CA_AMOUNT)) Total " _
            & "FROM MCECARD.CARDS_MANUAL_CHECK " _
            & "WHERE CA_BOOK_NO LIKE '" & Trim(_BookNo) & "' " _
            & "AND TO_CHAR(CA_BOOK_DATE, 'YYYY') = '" & BookYear & "' " _
            & "GROUP BY CA_MARKET_ID " _
            & "ORDER BY 4 DESC"

            ' الاستعلام الثاني حسب الشركة
            Str2 = "SELECT B.CH_COMPANY, MCECARD.GetComDesc(B.CH_COMPANY) CoName, B.CH_BATCH_NO, Count(A.CA_SERIAL) CNT, Sum(to_number(A.CA_AMOUNT)) Total " _
            & "FROM MCECARD.CARDS_MANUAL_CHECK A " _
            & "INNER JOIN MCECARD.CHARITY_CARDS B ON B.CH_BARCODE = A.CA_BARCODE " _
            & "WHERE A.CA_BOOK_NO LIKE '" & Trim(_BookNo) & "' " _
            & "AND TO_CHAR(A.CA_BOOK_DATE, 'YYYY') = '" & BookYear & "' " _
            & "GROUP BY B.CH_BATCH_NO, B.CH_COMPANY " _
            & "ORDER BY 1, 3"

            ' تحميل التقرير الأول
            Dim CR As New ReportDocument
            CR.Load(My.Application.Info.DirectoryPath & "\Reports\RepMceInputCard\AutoReciveByMarket.rpt")
            CR.SetDataSource(GetOrclDt(Str1, "Ash"))
            CR.SetParameterValue(0, Format(DTP3.Value, "dd/MM/yyyy"))
            CR.SetParameterValue(1, Format(DTP4.Value, "dd/MM/yyyy"))
            CR.SetParameterValue(2, _BookNo)
            CR.SetParameterValue(3, Format(DTP1.Value, "dd/MM/yyyy"))
            RepViewerCardAuto.CRV1.ReportSource = CR

            ' تحميل التقرير الثاني
            Dim CR1 As New ReportDocument
            CR1.Load(My.Application.Info.DirectoryPath & "\Reports\RepMceInputCard\AutoReciveByCompany.rpt")
            CR1.SetDataSource(GetOrclDt(Str2, "Ash"))
            CR1.SetParameterValue(0, Format(DTP3.Value, "dd/MM/yyyy"))
            CR1.SetParameterValue(1, Format(DTP4.Value, "dd/MM/yyyy"))
            CR1.SetParameterValue(2, _BookNo)
            CR1.SetParameterValue(3, Format(DTP1.Value, "dd/MM/yyyy"))
            RepViewerCardAuto.CRV2.ReportSource = CR1

            ' عرض التقرير
            RepViewerCardAuto.Show()

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Sub BtnCheckData_Click(sender As Object, e As EventArgs) Handles BtnCheckData.Click
        Dim Str As String
        Try
            _BookNo = Trim(lblBookNo.Text & txtBookNo.Text)
            FrmWait.Show()
            FrmWait.Refresh()

            Do_OrclSQL(" TRUNCATE TABLE MCECARD.AUTOINSERTCARD ")
            Do_OrclSQL(" Commit; ")

            ' عملية السحب وادخال البيانات - يدعم النوع 1 والنوع 2
            Str = "
INSERT INTO MCECARD.AUTOINSERTCARD
(
    CA_ID,
    CA_RECID,
    CA_SERIAL,
    CA_AMOUNT,
    CA_COMPANY,
    CA_VALID_DT,
    CA_BARCODE,
    CA_MARKET_ID,
    CA_ENTER_DATE,
    CA_BOOK_NO,
    CA_BOOK_DATE,
    CA_POST
)
SELECT
    0 AS CA_ID,
    ROW_NUMBER() OVER (ORDER BY Q.CA_BARCODE) AS CA_RECID,
    SUBSTR(Q.CA_BARCODE, 9, 6) AS CA_SERIAL,
    Q.CA_AMOUNT,
    SUBSTR(Q.CA_BARCODE, 18, 5) AS CA_COMPANY,
    TO_DATE(
        SUBSTR(Q.CA_BARCODE, 7, 2) ||
        SUBSTR(Q.CA_BARCODE, 5, 2) ||
        SUBSTR(Q.CA_BARCODE, 1, 4),
        'DDMMYYYY'
    ) AS CA_VALID_DT,
    Q.CA_BARCODE,
    DECODE(Q.BRANCHNO,
        2, 216,
        3, 202,
        4, 100,
        7, 225,
        8, 132,
        Q.BRANCHNO
    ) AS CA_MARKET_ID,
    TO_DATE('" & Format(CDate(DTP2.Value.Date), "dd/MM/yyyy") & "', 'DD/MM/YYYY') AS CA_ENTER_DATE,
    '" & Trim(_BookNo) & "' AS CA_BOOK_NO,
    TO_DATE('" & Format(CDate(DTP1.Value.Date), "dd/MM/yyyy") & "', 'DD/MM/YYYY') AS CA_BOOK_DATE,
    0 AS CA_POST
FROM
(
    -- النوع 1: كوبونات الاستخدام الواحد
    SELECT
        POS.PAYVALUECHECKNUMBER AS CA_BARCODE,
        TO_NUMBER(SUBSTR(POS.PAYVALUECHECKNUMBER, 15, 3)) AS CA_AMOUNT,
        POS.BRANCHNO
    FROM MARKETSPOS.ARMYCOUPON_POSRECEIPT POS
    INNER JOIN MARKETSPOS.ARMYCOUPON_INFO INFO
        ON INFO.AC_ID = POS.PAYVALUECHECKNUMBER
    WHERE
        INFO.AC_TYPE = 1
        AND INFO.AC_CHKINMCEHQ = 1
        AND POS.RECEIPTTYPE = 1
        AND POS.CURDATETIME BETWEEN
            TO_DATE('" & Format(CDate(DTP3.Value.Date), "dd/MM/yyyy") & " 00:00:00', 'DD/MM/YYYY HH24:MI:SS')
        AND TO_DATE('" & Format(CDate(DTP4.Value.Date), "dd/MM/yyyy") & " 23:59:59', 'DD/MM/YYYY HH24:MI:SS')
        AND POS.PAYVALUECHECKNUMBER NOT IN
        (
            SELECT CA_BARCODE FROM MCECARD.CARDS_MANUAL_CHECK
        )

    UNION ALL

    -- النوع 2: كوبونات متعددة الاستخدام (محدث)
    SELECT
        U.CA_BARCODE,
        U.CURRENT_PERIOD_SALES AS CA_AMOUNT,
        U.BRANCHNO
    FROM
    (
        SELECT
            POS.PAYVALUECHECKNUMBER AS CA_BARCODE,
            POS.BRANCHNO,
            SUM(POS.PAYVALUECHECK) AS CURRENT_PERIOD_SALES
        FROM MARKETSPOS.ARMYCOUPON_POSRECEIPT POS
        INNER JOIN MARKETSPOS.ARMYCOUPON_INFO INFO
            ON INFO.AC_ID = POS.PAYVALUECHECKNUMBER
        WHERE
            INFO.AC_TYPE = 2
            AND INFO.AC_CHKINMCEHQ = 1
            AND POS.RECEIPTTYPE = 1
            AND POS.CURDATETIME BETWEEN
                TO_DATE('" & Format(CDate(DTP3.Value.Date), "dd/MM/yyyy") & " 00:00:00', 'DD/MM/YYYY HH24:MI:SS')
            AND TO_DATE('" & Format(CDate(DTP4.Value.Date), "dd/MM/yyyy") & " 23:59:59', 'DD/MM/YYYY HH24:MI:SS')
        GROUP BY
            POS.PAYVALUECHECKNUMBER,
            POS.BRANCHNO
    ) U
    WHERE U.CURRENT_PERIOD_SALES > 0
    AND NOT EXISTS (
        SELECT 1 
        FROM MCECARD.CARDS_MANUAL_CHECK CHK
        WHERE CHK.CA_BARCODE = U.CA_BARCODE
        AND CHK.CA_MARKET_ID = DECODE(U.BRANCHNO,
                                        2, 216,
                                        3, 202,
                                        4, 100,
                                        7, 225,
                                        8, 132,
                                        U.BRANCHNO)
        AND CHK.CA_ENTER_DATE BETWEEN 
            TO_DATE('" & Format(CDate(DTP3.Value.Date), "dd/MM/yyyy") & "', 'DD/MM/YYYY')
        AND TO_DATE('" & Format(CDate(DTP4.Value.Date), "dd/MM/yyyy") & "', 'DD/MM/YYYY')
    )
) Q
ORDER BY Q.CA_BARCODE
"


            Do_OrclSQL(Str)

            Dim CntDt As DataTable
            Dim Cnt As Integer
            CntDt = GetOrclDt("Select Count(CA_RECID) Cnt From  MCECARD.AUTOINSERTCARD ", "T")
            If CntDt.Rows.Count > 0 Then
                Cnt = CntDt.Rows(0).Item("Cnt")
            End If

            ' تسجيل عدد السجلات المؤقتة
            Debug.WriteLine("Records in AUTOINSERTCARD: " & Cnt)

            If Cnt = 0 Then
                FrmWait.Dispose()
                MessageBox.Show("لا توجد بيانات جديدة للترحيل في الفترة المحددة", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Exit Sub
            End If

            ' الحصول على أكبر CA_ID حالياً
            Dim MaxIdDt As DataTable = GetOrclDt("SELECT NVL(MAX(CA_ID), 0) AS MAX_ID FROM MCECARD.CARDS_MANUAL_CHECK", "T")
            Dim MaxId As Long = 0
            If MaxIdDt.Rows.Count > 0 Then
                MaxId = CLng(MaxIdDt.Rows(0).Item("MAX_ID"))
            End If
            Debug.WriteLine("Current MAX CA_ID: " & MaxId)

            Dim Str1 As String
            Str1 = " INSERT INTO MCECARD.CARDS_MANUAL_CHECK (CA_ID, CA_RECID, CA_SERIAL, CA_AMOUNT, CA_COMPANY, CA_VALID_DT, CA_BARCODE, CA_MARKET_ID, CA_ENTER_DATE, CA_BOOK_NO, CA_BOOK_DATE, CA_POST) "
            Str1 = Str1 & " SELECT " & MaxId & " + CA_RECID AS CA_ID, "
            Str1 = Str1 & " CA_RECID, CA_SERIAL, CA_AMOUNT, CA_COMPANY, CA_VALID_DT, CA_BARCODE, CA_MARKET_ID, CA_ENTER_DATE, CA_BOOK_NO, CA_BOOK_DATE, CA_POST "
            Str1 = Str1 & " FROM MCECARD.AUTOINSERTCARD "
            Str1 = Str1 & " ORDER BY CA_RECID "

            ' تسجيل الاستعلام للتشخيص
            Debug.WriteLine("INSERT Query: " & Str1)

            Do_OrclSQL(Str1)
            Do_OrclSQL(" Commit; ")

            ' التحقق من عدد السجلات المدرجة بعد الـ Commit مباشرة
            Dim InsertedCount As DataTable = GetOrclDt("SELECT COUNT(*) AS CNT FROM MCECARD.CARDS_MANUAL_CHECK WHERE CA_BOOK_NO = '" & Trim(_BookNo) & "'", "T")
            Dim ActualInserted As Integer = 0
            If InsertedCount.Rows.Count > 0 Then
                ActualInserted = CInt(InsertedCount.Rows(0).Item("CNT"))
                Debug.WriteLine("Records inserted into CARDS_MANUAL_CHECK for this book: " & ActualInserted)
            End If

            ' إذا لم تدخل السجلات، نعرض رسالة خطأ تفصيلية
            If ActualInserted = 0 Then
                Dim ErrMsg As String = "تحذير: تم تحضير " & Cnt & " سجل في الجدول المؤقت، لكن لم يتم ترحيلها إلى الجدول الرئيسي!" & vbCrLf
                ErrMsg = ErrMsg & "يرجى التحقق من:" & vbCrLf
                ErrMsg = ErrMsg & "1. وجود قيود Constraints على الجدول" & vbCrLf
                ErrMsg = ErrMsg & "2. صلاحيات المستخدم" & vbCrLf
                ErrMsg = ErrMsg & "3. سجلات الـ Debug Window"
                MessageBox.Show(ErrMsg, "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If

            ' تحديث AC_CHKINMCEHQ - فقط للكوبونات المرحلة في هذه الدفعة (الحل الأمثل)
            Do_OrclSQL("
                UPDATE MARKETSPOS.ARMYCOUPON_INFO INFO
                SET AC_CHKINMCEHQ = 0
                WHERE AC_CHKINMCEHQ = 1
                AND EXISTS (
                    SELECT 1 
                    FROM MCECARD.AUTOINSERTCARD AUTO
                    WHERE AUTO.CA_BARCODE = INFO.AC_ID
                )
                AND (
                    (INFO.AC_TYPE = 1)
                    OR (INFO.AC_TYPE = 2 AND INFO.AC_BALANCE = 0)
                )
            ")

            Do_OrclSQL(" Commit; ")

            FrmWait.Dispose()

            MessageBox.Show("تم معالجة البيانات بنجاح" & vbCrLf & "عدد السجلات المرحلة: " & Cnt, "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information)

        Catch ex As Exception
            FrmWait.Dispose()
            MessageBox.Show("حدث خطأ أثناء معالجة البيانات:" & vbCrLf & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Debug.WriteLine("Exception in BtnCheckData_Click: " & ex.ToString())
        End Try
    End Sub
End Class