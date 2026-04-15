Imports CrystalDecisions.CrystalReports.Engine
Imports Oracle.ManagedDataAccess.Client

Public Class InputCard1
    Public Card_Fond As Boolean = False
    Public Book_NO As String
    Public Market_No As String
    Public CodeId As String
    Private Sub txtMarketId_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles txtMarketId.KeyDown
        Try
            If e.KeyCode = Keys.F12 Then
                _BtnTag = 1
                _FrmName = Me
                ListView.Show()
            End If
            If e.KeyCode = Keys.Enter Then
                txtMarketDesc.Text = GetDescr("Select MARKETDESC From MCEPOS.MARKETS Where MARKETID = " & Trim(txtMarketId.Text) & " ")
                Do_KeyTab(e)
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Sub txtCardNo_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles txtCardNo.TextChanged
        'Dim Card_Date As Date
        'Dim Card_Serial As String
        'Dim Card_Amount As Integer
        'Dim Card_Company As String
        'Dim C_Date As String
        'Try
        '    txtMarketId.TabStop = False
        '    txtBookNo.TabStop = False

        '    If IS_Found(txtCardNo.Text.Length) = True Then
        '        MsgBox(" هذا الكوبون مدخل مسبقاً على سوق رقم " & Market_No & "بكتاب رقم " & Book_NO)
        '        txtCardNo.Focus()
        '        txtCardNo.SelectAll()
        '        Exit Sub
        '    End If
        '    If txtCardNo.Text.Length <> 0 Then
        '        C_Date = txtCardNo.Text.Substring(6, 2) & "/" & txtCardNo.Text.Substring(4, 2) & "/" & txtCardNo.Text.Substring(0, 4)
        '        Card_Date = C_Date
        '        Card_Serial = Mid(txtCardNo.Text, 9, 6)
        '        Card_Amount = Mid(txtCardNo.Text, 15, 3)
        '        Card_Company = Mid(txtCardNo.Text, 18, 3)
        '        AddToDg(Card_Date, Card_Serial, Card_Amount, Card_Company)
        '    End If
        'Catch ex As Exception
        '    MessageBox.Show(ex.Message)
        'End Try
    End Sub
    Private Function IS_Found(ByVal C_Code As String) As Boolean
        Dim Str As String
        Dim Dtx As DataTable

        Try
            Str = "Select CA_BARCODE,CA_MARKET_ID,CA_BOOK_NO From MCECARD.CARDS_MANUAL_CHECK Where CA_BARCODE = '" & CodeId & "' And CA_COMPANY = " & txtCompany.Text & ""
            Dtx = GetOrclDt(Str, "Tx")
            If Dtx.Rows.Count <> 0 Then
                Market_No = Dtx.Rows(0).Item(1).ToString
                Book_NO = Dtx.Rows(0).Item(2).ToString
                Return True
            Else
                Return False
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Function
    Private Sub AddToDg(ByVal c_Date, ByVal c_No, ByVal c_Val, ByVal c_Com)
        Try
            'If txtItemID.Text.Length = 0 Then Exit Sub
            'If txtItemDesc.Text.Length = 0 Then Exit Sub
            'If txtTotal.Text.Length = 0 Then Exit Sub

            ChkCard(Trim(CodeId))

            If Card_Fond = True Then
                Card_Fond = False
                MsgBox("رقم هذا الكوبون مكرر وقد تم إدخالة")
                txtCardNo.Focus()
                txtCardNo.SelectAll()
                Exit Sub
            End If

            DG1.Rows.Add()
            '  DG1.Item("CA_ID", DG1.RowCount - 1).Value = get_max("Select Max(CA_ID) From MCECARD.CARDS_MANUAL_CHECK")
            DG1.Item("CA_RECID", DG1.RowCount - 1).Value = DG1.RowCount
            DG1.Item("CA_SERIAL", DG1.RowCount - 1).Value = c_No
            DG1.Item("CA_AMOUNT", DG1.RowCount - 1).Value = c_Val
            DG1.Item("CA_COMPANY", DG1.RowCount - 1).Value = c_Com
            DG1.Item("CA_VALID_DT", DG1.RowCount - 1).Value = c_Date
            DG1.Item("CA_BARCODE", DG1.RowCount - 1).Value = CodeId

            DG1.Item("CA_MARKET_ID", DG1.RowCount - 1).Value = Trim(txtMarketId.Text)
            DG1.Item("CA_ENTER_DATE", DG1.RowCount - 1).Value = Format(DTP1.Value, "dd/MM/yyyy")

            DG1.Item("CA_BOOK_NO", DG1.RowCount - 1).Value = Trim(txtBookNo.Text)
            DG1.Item("CA_BOOK_DATE", DG1.RowCount - 1).Value = Format(DTP2.Value, "dd/MM/yyyy")
            DG1.Item("CA_POST", DG1.RowCount - 1).Value = 0

            ReCalc()
            txtCardNo.Focus()
            txtCardNo.SelectAll()

            If DG1.RowCount > 1 Then
                DG1.FirstDisplayedScrollingRowIndex = DG1.RowCount - 1
                DG1.ClearSelection()
                DG1.Rows(DG1.RowCount - 1).Selected = True
            End If

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Sub ReCalc()
        Dim x As DataGridViewRow
        Dim SumCard As Double = 0
        For Each x In DG1.Rows
            SumCard = SumCard + CDbl(x.Cells(2).Value)
        Next
        Me.txtCardSum.Text = Format(SumCard, "0.000")
    End Sub
    Private Sub ChkCard(ByVal CardNo As String)
        Try
            For i = 0 To DG1.RowCount - 1
                If CardNo = DG1.Rows(i).Cells("CA_BARCODE").Value Then
                    Card_Fond = True
                End If
            Next
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Sub Button3_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Button3.Click
        Me.Close()
    End Sub

    Private Sub Button2_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Button2.Click
        Dim Str As String
        Dim TmpDG As New DataGridView

        Try
            'When Get Data From Excel Change G1 to G2
            If DG2.Rows.Count <> 0 Then
                TmpDG = DG2
            ElseIf DG1.Rows.Count Then
                TmpDG = DG1
            Else
                MsgBox("لم يم ادخال او اختيار أي معلومات , يرجى إدخال المعلومات")
            End If
            If TmpDG.Rows.Count <> 0 Then
                For i = 0 To TmpDG.Rows.Count - 1
                    Dim RecId As Integer = get_max("Select Max(CA_ID) From MCECARD.CARDS_MANUAL_CHECK")
                    With TmpDG.Rows(i)
                        Str = "INSERT INTO MCECARD.CARDS_MANUAL_CHECK (CA_ID,CA_RECID,CA_SERIAL,CA_AMOUNT,CA_COMPANY,CA_VALID_DT,CA_BARCODE,CA_MARKET_ID,CA_ENTER_DATE,CA_BOOK_NO,CA_BOOK_DATE,CA_POST) " _
                       & " Values (" & RecId & "," & .Cells("CA_RECID").Value & ",'" & .Cells("CA_SERIAL").Value & "','" & .Cells("CA_AMOUNT").Value & "','" & .Cells("CA_COMPANY").Value & "',to_date('" & .Cells("CA_VALID_DT").Value & "','dd/MM/yyyy'), " _
                       & " '" & .Cells("CA_BARCODE").Value & "' , " & .Cells("CA_MARKET_ID").Value & ", to_date('" & .Cells("CA_ENTER_DATE").Value & "','dd/MM/yyyy'),'" & .Cells("CA_BOOK_NO").Value & "', " _
                       & " to_date('" & .Cells("CA_BOOK_DATE").Value & "','dd/MM/yyyy'),0)"
                        Do_OrclSQL(Str)

                        Str = "Update MARKETSPOS.ARMYCOUPON_INFO Set AC_ISACTIVE = 0 Where AC_ID = '" & .Cells("CA_BARCODE").Value & "' "
                        Do_OrclSQL(Str)
                    End With
                Next

                MsgBox("تم التخزين بنجاح")
            End If
            'Str = "INSERT INTO MCECARD.CARDS_MANUAL_CHECK (CA_ID, CA_SERIAL,CA_AMOUNT,CA_COMPANY,CA_VALID_DT,CA_BARCODE,CA_MARKET_ID,CA_ENTER_DATE, CA_POST) " _
            '& " Values ( )"
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Sub InputCard_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load
        Try
            Dim screenHeight As Integer = My.Computer.Screen.Bounds.Height
            Dim screenWidth As Integer = My.Computer.Screen.Bounds.Width
            Me.Height = screenHeight
            Me.Width = screenWidth
            If LocalCon Is Nothing Then
                LocalCon = New OracleConnection(LocalPath)
            End If
            OraConnString(LocalPath)

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Sub ClrControl()
        Try
            txtMarketId.Text = ""
            txtBookNo.Text = ""
            DTP2.Value = Date.Now
            txtCardNo.Text = ""
            txtCardSum.Text = 0
            DG1.DataSource = Nothing
            DG1.Rows.Clear()
            DG1.Refresh()
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Sub Button4_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Button4.Click
        Try
            Dim msg As String
            Dim RepName As String = "Card1"
            Dim CR As New ReportDocument

            'msg = "Select CA_MARKET_ID,MARKETDESC,CA_AMOUNT,count(CA_AMOUNT),(CA_AMOUNT * count(CA_AMOUNT)) As Tot,CA_BOOK_NO ,CA_BOOK_DATE,CA_COMPANY," _
            '& " MCECARD.GetComDesc(CA_COMPANY),CH_BATCH_NO  From MCECARD.CARDS_MANUAL_CHECK inner join MCEPOS.MARKETS ON MCEPOS.MARKETS.MARKETID = MCECARD.CARDS_MANUAL_CHECK.CA_MARKET_ID" _
            '& " WHERE CA_MARKET_ID = " & Trim(txtMarketId.Text) & "" _
            '& " And CA_ENTER_DATE  =  to_Date('" & Format(DTP1.Value.Date, "dd/MM/yyyy") & "','dd/mm/yyyy') " _
            '& " And CA_BOOK_NO = '" & Trim(txtBookNo.Text) & "'  And  CA_BOOK_DATE = to_Date('" & Format(DTP2.Value.Date, "dd/MM/yyyy") & "','dd/mm/yyyy')  " _
            '& " group by CA_MARKET_ID,MARKETDESC,CA_AMOUNT,CA_BOOK_NO ,CA_BOOK_DATE,CA_COMPANY Order BY CA_COMPANY,CA_AMOUNT,CH_BATCH_NO"

            '        msg = "Select CA_MARKET_ID,MARKETDESC,CA_AMOUNT,count(CA_AMOUNT),(CA_AMOUNT * count(CA_AMOUNT)) As Tot,CA_BOOK_NO ,CA_BOOK_DATE,CA_COMPANY," _
            '& " MCECARD.GetComDesc(CA_COMPANY),CH_BATCH_NO  From MCECARD.CARDS_MANUAL_CHECK inner join MCEPOS.MARKETS ON MCEPOS.MARKETS.MARKETID = MCECARD.CARDS_MANUAL_CHECK.CA_MARKET_ID" _
            '& "  inner join MCECARD.CHARITY_CARDS on MCECARD.CHARITY_CARDS.CH_BARCODE = MCECARD.CARDS_MANUAL_CHECK.CA_BARCODE" _
            '& " WHERE CA_MARKET_ID = " & Trim(txtMarketId.Text) & "" _
            '& " And CA_ENTER_DATE  =  to_Date('" & Format(DTP1.Value.Date, "dd/MM/yyyy") & "','dd/mm/yyyy') " _
            '& " And CA_BOOK_NO = '" & Trim(txtBookNo.Text) & "'  And  CA_BOOK_DATE = to_Date('" & Format(DTP2.Value.Date, "dd/MM/yyyy") & "','dd/mm/yyyy')  " _
            '& " group by CA_MARKET_ID,MARKETDESC,CA_AMOUNT,CA_BOOK_NO ,CA_BOOK_DATE,CA_COMPANY,CH_BATCH_NO Order BY CA_COMPANY,CH_BATCH_NO,CA_AMOUNT"


            '        msg = "Select CA_MARKET_ID,MARKETDESC,CA_AMOUNT,count(CA_AMOUNT),(CA_AMOUNT * count(CA_AMOUNT)) As Tot,CA_BOOK_NO ,CA_BOOK_DATE,CA_COMPANY," _
            '& " MCECARD.GetComDesc(CA_COMPANY),CH_BATCH_NO  From MCECARD.CARDS_MANUAL_CHECK inner join MCEPOS.MARKETS ON MCEPOS.MARKETS.MARKETID = MCECARD.CARDS_MANUAL_CHECK.CA_MARKET_ID" _
            '& "  inner join MCECARD.CHARITY_CARDS on MCECARD.CHARITY_CARDS.CH_BARCODE = MCECARD.CARDS_MANUAL_CHECK.CA_BARCODE" _
            '& " WHERE  CA_ENTER_DATE  =  to_Date('" & Format(DTP1.Value.Date, "dd/MM/yyyy") & "','dd/mm/yyyy')  " _
            '& " And CA_BOOK_NO = '" & Trim(txtBookNo.Text) & "'  And  CA_BOOK_DATE = to_Date('" & Format(DTP2.Value.Date, "dd/MM/yyyy") & "','dd/mm/yyyy')  " _
            '& " group by CA_MARKET_ID,MARKETDESC,CA_AMOUNT,CA_BOOK_NO ,CA_BOOK_DATE,CA_COMPANY,CH_BATCH_NO Order BY CA_COMPANY,CH_BATCH_NO,CA_AMOUNT"

            msg = "Select CA_MARKET_ID,MARKETDESC,CA_AMOUNT,count(CA_AMOUNT),(CA_AMOUNT * count(CA_AMOUNT)) As Tot,CA_BOOK_NO ,CA_BOOK_DATE,CA_COMPANY," _
    & " MCECARD.GetComDesc(CA_COMPANY),CH_BATCH_NO  From MCECARD.CARDS_MANUAL_CHECK inner join MCEPOS.MARKETS ON MCEPOS.MARKETS.MARKETID = MCECARD.CARDS_MANUAL_CHECK.CA_MARKET_ID" _
    & "  inner join MCECARD.CHARITY_CARDS on MCECARD.CHARITY_CARDS.CH_BARCODE = MCECARD.CARDS_MANUAL_CHECK.CA_BARCODE" _
    & " WHERE CA_BOOK_NO = '" & Trim(txtBookNo.Text) & "'  " _
     & " group by CA_MARKET_ID,MARKETDESC,CA_AMOUNT,CA_BOOK_NO ,CA_BOOK_DATE,CA_COMPANY,CH_BATCH_NO Order BY CA_COMPANY,CH_BATCH_NO,CA_AMOUNT"



            '  Ds = GetDS(msg, "Ash")
            If Trim(txtMarketId.Text) = 997 Then
                CR.Load(My.Application.Info.DirectoryPath & "\Reports\RepMceInputCard\Card11.rpt")
            Else
                CR.Load(My.Application.Info.DirectoryPath & "\Reports\RepMceInputCard\Card12.rpt")
            End If
            'CR.Load(My.Application.Info.DirectoryPath & "\Rep" & RepName & ".RPT")
            'CR.Load("D:\InputCard\InputCard\REP\" & RepName & ".RPT")
            CR.SetDatabaseLogon("MCECARD", "MCE")
            CR.SetDataSource(GetOrclDt(msg, "Ash"))
            CR.SetParameterValue(0, Format(DTP1.Value, "dd/MM/yyyy"))
            RepViewer.CRV1.ReportSource = CR
            RepViewer.Show()
            ClrControl()
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub

    Private Sub Button1_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Button1.Click
        Dim Str As String
        Try
            Str = "Select * From MCECARD.CARDS_MANUAL_CHECK " _
                    & " WHERE CA_MARKET_ID = " & Trim(txtMarketId.Text) & "" _
                    & " And CA_ENTER_DATE  =  to_Date('" & Format(DTP1.Value.Date, "dd/MM/yyyy") & "','dd/mm/yyyy') "

            DG1.DataSource = GetOrclDt(Str, "Tm")
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub

    Private Sub txtBookNo_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles txtBookNo.KeyDown
        Try

            If e.KeyCode = Keys.Enter Then
                Do_KeyTab(e)
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Sub BtnGetDataByBatchNo_Click(sender As Object, e As EventArgs) Handles BtnGetDataByBatchNo.Click
        Dim BatchCopData As DataTable
        Dim Str As String
        Try
            Str = "SELECT Substr(CH_BARCODE,9,6) As CH_BARCODE FROM MCECARD.CHARITY_CARDS Where CH_COMPANY = " & txtCompany.Text & " " _
             & " And CH_BATCH_NO = " & txtBatchNo.Text & " Order by CH_SERIAL"
            BatchCopData = GetOrclDt(Str, "X")
            If BatchCopData.Rows.Count <> 0 Then
                For i As Integer = 0 To BatchCopData.Rows.Count - 1
                    With BatchCopData.Rows(i)
                        CouponData(.Item("CH_BARCODE"))
                    End With
                Next
                MessageBox.Show("تم الانتهاء من تحميل المعلومات")
            End If
        Catch ex As Exception

        End Try
    End Sub
    Private Sub txtCardNo_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles txtCardNo.KeyDown
        Try
            If e.KeyCode = Keys.Enter Then
                CouponData(txtCardNo.Text)
            End If
        Catch ex As Exception

        End Try
    End Sub
    Private Sub CouponData(ByVal CCode As String)
        Dim Card_Date As Date
        Dim Card_Serial As String
        Dim Card_Amount As Integer
        Dim Card_Company As String
        Dim C_Date As String
        Try
            txtMarketId.TabStop = False
            txtBookNo.TabStop = False
            If GetCard_Code(CCode) = True Then
                'If IS_Active(CodeId) = True Then
                '    MsgBox(" هذا الكوبون منتهي الصلاحية وتم إيقافه  ")
                '    txtCardNo.Focus()
                '    txtCardNo.SelectAll()
                '    Exit Sub
                'End If

                If IS_Found(CodeId) = True Then
                    If Market_No = 997 Then
                        MsgBox(" هذا الكوبون تم إستبداله وأصدار بدل فاقد له بكتاب رقم  " & Book_NO)
                        txtCardNo.Focus()
                        txtCardNo.SelectAll()
                        Exit Sub
                    End If
                    Dim MarkName As String = GetDescr("Select MARKETDESC From MCEPOS.MARKETS Where MARKETID = " & Trim(Market_No) & " ")
                    MsgBox(" هذا الكوبون مدخل مسبقاً على سوق رقم " & Market_No & " " & MarkName & " " & "بكتاب رقم " & Book_NO)

                    txtCardNo.Focus()
                    txtCardNo.SelectAll()
                    Exit Sub
                    'Else
                    '    MsgBox(" يوجد خطأ في رقم الكوبون الرجاء مراجعة شعبة تكنولوجيا الملعومات ")
                End If

                C_Date = CodeId.ToString.Substring(6, 2) & "/" & CodeId.ToString.Substring(4, 2) & "/" & CodeId.ToString.Substring(0, 4)
                Card_Date = C_Date
                Card_Serial = Mid(CodeId.ToString, 9, 6)
                Card_Amount = Mid(CodeId.ToString, 15, 3)
                Card_Company = Mid(CodeId.ToString, 18, 3)
                AddToDg(Card_Date, Card_Serial, Card_Amount, Card_Company)
                CCode = ""
                txtCardNo.Focus()
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Function IS_Found1(ByVal C_Code As String) As Boolean
        Dim Str As String
        Dim Dtx As DataTable

        Try
            Str = "Select CH_BARCODE From MCECARD.CHARITY_CARDS Where CH_BARCODE = '" & Trim(txtCardNo.Text) & "' "
            Dtx = GetOrclDt(Str, "Tx")
            If Dtx.Rows.Count <> 0 Then
                Return True
            Else
                Return False
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Function
    Private Function IS_Active(ByVal C_Code As String) As Boolean
        Dim Str As String
        Dim Dtx As DataTable

        Try
            Str = "Select CH_BARCODE From MCECARD.CHARITY_CARDS Where CH_BARCODE = '" & Trim(C_Code) & "' And CH_ACTIVE = 0 "
            Dtx = GetOrclDt(Str, "Tx")
            If Dtx.Rows.Count <> 0 Then
                Return True
            Else
                Return False
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Function
    Private Sub txtCompany_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles txtCompany.KeyDown
        Try
            If e.KeyCode = Keys.F12 Then
                _BtnTag = 2
                _FrmName = Me
                ListView.Show()
            End If
            If e.KeyCode = Keys.Enter Then
                txtCoDesc.Text = GetDescr("Select CH_COM_DESC From MCECARD.CHARITY_COMPANY  Where CH_COM_ID  = " & Trim(txtCompany.Text) & " ")
                txtCardNo.Focus()
                txtCardNo.SelectAll()

            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Function GetCard_Code(ByVal C_Code As String) As Boolean
        Dim Str As String
        Dim Dtx As DataTable

        Try
            Str = "Select CH_BARCODE  From MCECARD.CHARITY_CARDS Where CH_SERIAL = '" & Trim(C_Code) & "' And CH_COMPANY  = " & txtCompany.Text & ""
            Dtx = GetOrclDt(Str, "Tx")
            If Dtx.Rows.Count <> 0 Then
                CodeId = Dtx.Rows(0).Item("CH_BARCODE").ToString
                Return True
            Else
                MsgBox(" يوجد خطأ في رقم الكوبون الرجاء مراجعة شعبة تكنولوجيا الملعومات ")
                Return False
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Function

    Private Sub Button6_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Button6.Click
        Dim _FileNmae As String
        Dim ExcelDt As DataTable
        Try
            OpenFD.ShowDialog()
            _FileNmae = OpenFD.FileName
            ExcelDt = LoadExcelFile(_FileNmae)
            DG2.DataSource = ExcelDt
        Catch ex As Exception

        End Try
    End Sub

    Private Sub BtnLoadBySerial_Click(sender As Object, e As EventArgs) Handles BtnLoadBySerial.Click
        Dim BatchCopData As DataTable
        Dim Str As String
        Try
            Str = "SELECT Substr(CH_BARCODE,9,6) As CH_BARCODE FROM MCECARD.CHARITY_CARDS Where CH_COMPANY = " & txtCompany.Text & " " _
             & " And CH_SERIAL Between " & txtMinSerial.Text & " and " & txtMaxSerial.Text & "  Order by CH_SERIAL"
            BatchCopData = GetOrclDt(Str, "X")
            If BatchCopData.Rows.Count <> 0 Then
                For i As Integer = 0 To BatchCopData.Rows.Count - 1
                    With BatchCopData.Rows(i)
                        CouponData(.Item("CH_BARCODE"))
                    End With
                Next
                MessageBox.Show("تم الانتهاء من تحميل المعلومات")
            End If
        Catch ex As Exception

        End Try
    End Sub
End Class