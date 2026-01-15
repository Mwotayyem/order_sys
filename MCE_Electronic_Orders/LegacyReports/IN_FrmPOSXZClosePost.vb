Imports System.Globalization
Imports System.Text
Imports System.Threading
Imports MCEPOS.Inventory
Public Class IN_FrmPOSXZClosePost
    Public TblHead As DataTable
    Dim MYColumn(10, 2) As String
    Dim TblSequence As DataTable
    Dim MyVal As Boolean
    Dim rep As New Receipt2Copy
    Dim SalesDll As SalesXZ
    Dim AshDll As New MceCls

    Private Structure MyCMD
        Dim CMDQuery As Boolean
        Dim CMDDelete As Boolean
        Dim CMDPrint As Boolean

    End Structure
    Dim CMD As MyCMD

    Private Sub GetTblSequence()
        TblSequence = New DataTable("TblSequence")
        Dim Col As DataColumn
        Col = New DataColumn("Seq")
        Col.DataType = System.Type.GetType("System.String")
        TblSequence.Columns.Add(Col)
        Dim RR As DataRow
        RR = TblSequence.NewRow
        RR("Seq") = "[»·«]"
        TblSequence.Rows.Add(RR)

        RR = TblSequence.NewRow
        RR("Seq") = "1"
        TblSequence.Rows.Add(RR)

    End Sub
    Private Function AddNewSeq(ByVal Ind As Int16) As Boolean
        Dim RR As DataRow
        Dim I As Int32 = TblSequence.Rows.Count - 1
        RR = TblSequence.NewRow
        RR("Seq") = (I + 1).ToString()
        TblSequence.Rows.Add(RR)
        TblSequence.AcceptChanges()

        Return True
    End Function
    Private Function DelNewSeq() As Boolean
        Dim RR As DataRow
        Dim I As Int32 = TblSequence.Rows.Count - 1
        If I <= 1 Then
            Return False
        End If

        For J As Int32 = 1 To TblSequence.Rows.Count - 1
            RR = TblSequence.Rows(J)
            If I <> J Then
                RR("Seq") = J
            End If
        Next

        RR = TblSequence.Rows(I)
        RR.Delete()
        TblSequence.AcceptChanges()

        Return True
    End Function
    Private Sub RowAddedSeq(ByVal sender As Object, ByVal e As System.Data.DataRowChangeEventArgs)
        If e.Action = DataRowAction.Add Then
            'PopulateAllCMB()
        ElseIf e.Action = DataRowAction.Delete Then
            'PopulateAllCMB()
        End If
    End Sub
    Private Sub RowDeletedSeq(ByVal sender As Object, ByVal e As System.Data.DataRowChangeEventArgs)
        If e.Action = DataRowAction.Delete Then
            'PopulateAllCMB()
        End If
    End Sub
    Private Sub IN_FrmPOSReceiptList_FormClosing(ByVal sender As Object, ByVal e As System.Windows.Forms.FormClosingEventArgs)
        RemoveHandler TblSequence.RowChanged, AddressOf RowAddedSeq
        RemoveHandler TblSequence.RowDeleted, AddressOf RowDeletedSeq
    End Sub
    Private Sub IN_FrmPOSReceiptListXZ_Deactivate(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Deactivate
        CheckFormSecurity()
    End Sub
    Private Sub CheckFormSecurity()
        CMD.CMDQuery = CheckSecurity("1.2.4.5.1")

        CMD.CMDPrint = CheckSecurity("1.2.4.5.2")

        CMD.CMDDelete = CheckSecurity("1.2.4.5.3")
    End Sub
    Private Sub IN_FrmPOSReceiptList_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load
        Dim i As Integer
        Dim MyDll As New MainApplication()
        Dim Msg As String
        Dim MceIP As DataTable
        Try
            MceIP = MyDll.GetDataInventory(MyDll.UserName, "Select SER_IP From Orion.SYS_DBCON where SER_ID= 1 ", "Tmp")
            Dim IpStr As String = MceIP.Rows(0).Item("SER_IP").ToString
            If AshDll.IsConnect(IpStr) = True Then
                ConnStatus.ForeColor = Color.Green
                ConnStatus.Text = "On Line"
            Else
                ConnStatus.ForeColor = Color.Red
                ConnStatus.Text = "Off Line"
            End If

            DV1.EnableHeadersVisualStyles = False
            DV1.Columns(1).HeaderCell.Style.BackColor = Color.LightBlue
            DV1.Refresh()

            NewQuery()
            GetTblSequence()
            AddHandler TblSequence.RowChanged, AddressOf RowAddedSeq
            AddHandler TblSequence.RowDeleted, AddressOf RowDeletedSeq
            GetSecurity()
            CheckFormSecurity()
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Sub BtnClose_Click_1(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnClose.Click
        Me.Close()
    End Sub

    Private Sub BtnPreQuery_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
        NewQuery()
    End Sub

    Private Sub NewQuery()
        BtnNotCloseSales.Visible = True
        BtnCloseSales.Visible = True
    End Sub
    Private Sub DoQuery(Optional ByVal MyFilter As String = "", Optional ByVal OrderBy As String = "StoreNo,POSNO,RECEIPTno,CurDateTime")
        Dim Msg As New StringBuilder()
        Dim SaleZX As New SalesXZ

        Msg = Msg.Append(" SELECT XZ_BRANCHNO,XZ_POSNO,XZ_YEAR,XZ_SERIAL,XZ_DATE,XZ_FROMTIME,XZ_TOTIME,XZ_CASHEIR,XZ_USERNUMBER,XZ_COUNTBEGIN,XZ_COUNTCOUNTER,XZ_LEAVE,XZ_DEPOSIT, ")
        Msg = Msg.Append(" XZ_SALESAMOUNT,XZ_RETURNAMOUNT,XZ_SALESCOUNT,XZ_RETURNCOUNT,XZ_STORENO,XZ_PRINTED,XZ_CREATEDDATE,XZ_TYPE,(XZ_CASHSALES - XZ_RETURNAMOUNT) As XZ_CASHSALES, ")
        Msg = Msg.Append(" XZ_INCASHSALES,XZ_CREDITSALES,XZ_INCREDITSALES,XZ_COUPONSALES,XZ_INCOUPONSALES,XZ_DISCOUNTVALUE,XZ_VOUCHER,XZ_ISCLOSE,XZ_ISPOST, ")
        Msg = Msg.Append(" XZ_VISACOUNT,XZ_COUPONCOUNT,XZ_WALLETVALUE,XZ_WALLETCOUNT,XZ_RECEIVABLEVALUE,XZ_RECEIVABLECOUNT, ")
        Msg = Msg.Append(" (XZ_TALBATVALUE - XZ_TALBATRETURN) AS XZ_TALBATVALUE,XZ_TALBATCOUNT, ")
        Msg = Msg.Append(" XZ_TALBATRETURN,XZ_TALBATRETURNCOUNT,USR_NAME,BRA_DESCR,STORE_DESCR,0 As Different FROM ORION.V_POSXZ Where 1 = 1 ")

        If MyFilter <> "" Then
            Msg = Msg.Append(" And " & MyFilter)
        End If

        If OrderBy = "" Then
            Msg = Msg.Append(" Order By " & OrderBy)
        End If

        TblHead = SaleZX.SelectData(Msg.ToString())
        DV1.AutoGenerateColumns = False
        DV1.DataSource = TblHead
        UpdateSummaryRow()
    End Sub
    Private Sub SetColumnVisible()
        For j As Int16 = 0 To DV1.Columns.Count - 1
            For i As Int16 = 0 To UBound(MYColumn)
                If DV1.Columns(j).Name.ToUpper() = MYColumn(i, 0) Then
                    If MYColumn(i, 1) = "True" Then
                        DV1.Columns(j).Visible = True
                    Else
                        DV1.Columns(j).Visible = False
                    End If
                    DV1.Columns(j).DisplayIndex = j
                    'DV1.SelectedColumns(0).DisplayIndex = j
                    GoTo NextColumn
                Else
                    DV1.Columns(j).Visible = False
                End If
            Next i
NextColumn:
        Next j

    End Sub
    Private Sub GetColumnVisible()
        ReDim MYColumn(DV1.Columns.Count - 1, 2)
        For j As Int16 = 0 To DV1.Columns.Count - 1
            MYColumn(j, 0) = DV1.Columns(j).Name.ToUpper()
            MYColumn(j, 1) = DV1.Columns(j).Visible
        Next
    End Sub
    Private Sub BtnDoQuery_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnNotCloseSales.Click
        DoQuery(" XZ_ISCLOSE= 0 And XZ_TYPE = 'Z'")

        DV1.Columns("XZ_VOUCHER").DefaultCellStyle.BackColor = Color.LightPink
        DV1.Columns("XZ_DEPOSIT").DefaultCellStyle.BackColor = Color.LightBlue
        DV1.Columns("XZ_COUNTCOUNTER").DefaultCellStyle.BackColor = Color.LightYellow


        'DV1.Columns("XZ_INCASHSALES").DefaultCellStyle.BackColor = Color.LightYellow
        'DV1.Columns("XZ_INCREDITSALES").DefaultCellStyle.BackColor = Color.LightBlue
        'DV1.Columns("XZ_INCOUPONSALES").DefaultCellStyle.BackColor = Color.LightGreen
        DV1.Refresh()



        If DV1.Rows.Count > 0 Then
            DV1.CurrentCell = DV1.Rows(0).Cells("XZ_VOUCHER")
            DV1.BeginEdit(True)
        End If
    End Sub
    Private Sub DV1_CellEndEdit(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewCellEventArgs) Handles DV1.CellEndEdit
        Dim Row As Integer = e.RowIndex ' Get current row index

        ' Use BeginInvoke to delay setting CurrentCell to prevent reentrant call error
        Me.BeginInvoke(New Action(Sub()
                                      Select Case DV1.Columns(e.ColumnIndex).Name
                                          Case "XZ_VOUCHER"
                                              If DV1.Rows(Row).Cells("XZ_VOUCHER").Value = 0 Then
                                                  MessageBox.Show("·« Ì„ﬂ‰  —ﬂ —ﬁ„ «·Ê’· ›«—€ «Ê »—ﬁ„ ’›—")
                                                  DV1.CurrentCell = DV1.Rows(Row).Cells("XZ_VOUCHER")
                                              Else
                                                  DV1.CurrentCell = DV1.Rows(Row).Cells("XZ_DEPOSIT")
                                                  DV1.BeginEdit(True)
                                              End If
                                          Case "XZ_DEPOSIT"
                                              DV1.CurrentCell = DV1.Rows(Row).Cells("XZ_COUNTCOUNTER")
                                              DV1.BeginEdit(True)
                                          Case "XZ_COUNTCOUNTER"
                                              If e.ColumnIndex = DV1.Columns("XZ_COUNTCOUNTER").Index AndAlso e.RowIndex >= 0 Then
                                                  Dim row1 As DataGridViewRow = DV1.Rows(e.RowIndex)
                                                  Dim countCounter As Decimal = GetCellValueAsDecimal(row1.Cells("XZ_COUNTCOUNTER"))
                                                  Dim salesAmount As Decimal = GetCellValueAsDecimal(row1.Cells("XZ_SALESAMOUNT"))
                                                  Dim InCashDEPOSIT As Decimal = GetCellValueAsDecimal(row1.Cells("XZ_DEPOSIT"))
                                                  Dim InCashAmount As Decimal = GetCellValueAsDecimal(row1.Cells("XZ_INCASHSALES"))

                                                  row1.Cells("CashDifference").Value = InCashDEPOSIT - InCashAmount
                                                  row1.Cells("Different").Value = countCounter - salesAmount
                                              End If

                                              If Row < DV1.Rows.Count - 1 Then
                                                  DV1.CurrentCell = DV1.Rows(Row + 1).Cells("XZ_VOUCHER")
                                                  DV1.BeginEdit(True)
                                              End If
                                              'Case "XZ_INCOUPONSALES"
                                              '    ' Move to next row's "XZ_VOUCHER" if not the last row
                                              '    If Row < DV1.Rows.Count - 1 Then
                                              '        DV1.CurrentCell = DV1.Rows(Row + 1).Cells("XZ_VOUCHER")
                                              '        DV1.BeginEdit(True)
                                              '    End If
                                      End Select
                                  End Sub))
    End Sub
    ' Helper function to safely convert cell values to Decimal
    Private Function GetCellValueAsDecimal(cell As DataGridViewCell) As Decimal
        Dim value As Decimal
        If cell.Value IsNot Nothing AndAlso Decimal.TryParse(cell.Value.ToString(), value) Then
            Return value
        Else
            Return 0D ' Return 0 if parsing fails or cell is empty
        End If
    End Function
    Private Sub DV1_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs) Handles DV1.CellFormatting
        ' Apply font color only to the "Different" column
        If e.ColumnIndex = DV1.Columns("Different").Index Or e.RowIndex >= 0 Or e.ColumnIndex = DV1.Columns("CashDifference").Index AndAlso e.RowIndex >= 0 Then
            Dim cell As DataGridViewCell = DV1.Rows(e.RowIndex).Cells(e.ColumnIndex)
            Dim differentValue As Decimal = GetCellValueAsDecimal(cell)
            ' Set font color based on value
            If differentValue = 0 Then
                e.CellStyle.ForeColor = Color.Black
            ElseIf differentValue > 0 Then
                e.CellStyle.ForeColor = Color.Green
            Else
                e.CellStyle.ForeColor = Color.Red
            End If
        End If
    End Sub
    'Private Sub DV1_KeyDown(sender As Object, e As KeyEventArgs) Handles DV1.KeyDown
    '    If e.KeyCode = Keys.Enter Then
    '        e.SuppressKeyPress = True ' Block default Enter behavior

    '        Dim currentRow As Integer = DV1.CurrentCell.RowIndex
    '        Dim currentCol As DataGridViewColumn = DV1.CurrentCell.OwningColumn

    '        Select Case currentCol.Name
    '            Case "XZ_VOUCHER"
    '                ' Move to XZ_INCREDITSALES in the same row
    '                DV1.CurrentCell = DV1.Rows(currentRow).Cells("XZ_INCREDITSALES")

    '            Case "XZ_INCREDITSALES"
    '                ' Move to XZ_INCOUPONSALES in the same row
    '                DV1.CurrentCell = DV1.Rows(currentRow).Cells("XZ_INCOUPONSALES")

    '            Case "XZ_INCOUPONSALES"
    '                ' Move to next row's XZ_VOUCHER (optional)
    '                If currentRow < DV1.RowCount - 1 Then
    '                    DV1.CurrentCell = DV1.Rows(currentRow + 1).Cells("XZ_VOUCHER")
    '                End If
    '        End Select
    '    End If

    '    DV1.BeginEdit(True) ' Start editing the new cell
    'End Sub
    'Private Sub DV1_KeyDown(sender As Object, e As KeyEventArgs) Handles DV1.KeyDown
    '    If e.KeyCode = Keys.Enter Then
    '        e.SuppressKeyPress = True ' Prevents default Enter key behavior

    '        ' Get current row and column index
    '        Dim currentRow As Integer = DV1.CurrentCell.RowIndex
    '        Dim currentColumn As DataGridViewColumn = DV1.CurrentCell.OwningColumn

    '        ' Move within the same row
    '        If currentColumn.Name = "XZ_VOUCHER" Then
    '            DV1.CurrentCell = DV1.Rows(currentRow).Cells("XZ_INCREDITSALES")
    '            DV1.BeginEdit(True)

    '        ElseIf currentColumn.Name = "XZ_INCREDITSALES" Then
    '            DV1.CurrentCell = DV1.Rows(currentRow).Cells("XZ_INCOUPONSALES")
    '            DV1.BeginEdit(True)

    '            ' Move to the next row's "XZ_VOUCHER"
    '        ElseIf currentColumn.Name = "XZ_INCOUPONSALES" Then
    '            If currentRow < DV1.Rows.Count - 1 Then
    '                DV1.CurrentCell = DV1.Rows(currentRow + 1).Cells("XZ_VOUCHER")
    '                DV1.BeginEdit(True)
    '            End If
    '        End If
    '    End If
    'End Sub

    Private Sub BtnCloseSales_Click(sender As Object, e As EventArgs) Handles BtnCloseSales.Click
        Dim i As Integer
        Dim Msg As String
        Try
            If DV1.Rows.Count <> 0 Then
                For i = 0 To DV1.Rows.Count - 1
                    If Convert.ToBoolean(DV1.Rows(i).Cells("Chk").EditedFormattedValue) Then
                        With DV1.Rows(i)
                            Msg = "Update Orion.IN_POSXZ Set XZ_ISCLOSE=1, " &
                  "XZ_VOUCHER = '" & .Cells("XZ_VOUCHER").Value & "', " &
                  "XZ_INCREDITSALES = " & Convert.ToDecimal(.Cells("XZ_INCREDITSALES").Value) & ", " &
                  "XZ_INCOUPONSALES = " & Convert.ToDecimal(.Cells("XZ_INCOUPONSALES").Value) &
                  " Where XZ_YEAR=" & .Cells("XZ_YEAR").Value &
                  " And XZ_BranchNo=" & .Cells("XZ_BranchNo").Value &
                  " And XZ_SERIAL=" & .Cells("XZ_SERIAL").Value
                            MyDll.DoCommandInventory(MyDll.UserName, Msg)
                        End With
                    End If
                Next


                Threading.Thread.Sleep(5000)
                MessageBox.Show("·ﬁœ  „ «·≈‰ Â«¡ „‰ ≈€·«ﬁ «·ﬂ«‘« ")
                DoQuery(" XZ_ISCLOSE= 0 And XZ_TYPE = 'Z'")
            End If
            ' TransSales()
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Sub TransSales()
        Dim i As Integer
        ' Dim MyDll As New MainApplication()
        Dim Msg, Msg1 As String
        Dim MceIP As DataTable
        Dim NotTransSales As DataTable
        '  Dim cmd As Odbc.OdbcCommand
        Dim Str, Str1 As String
        Dim DailySales As DataTable
        Dim LastDate As Date
        Try
            Msg = "SELECT IN_POSXZ.*,Sys_Users.USR_NAME,SYS_BRANCH.Bra_Descr,Store_BRANCH.Bra_Descr Store_Descr FROM " _
            & " IN_POSXZ,SYS_BRANCH,SYS_BRANCH Store_BRANCH,Sys_Users Where IN_POSXZ.XZ_BranchNo=SYS_BRANCH.BRA_NUMBER " _
            & " And IN_POSXZ.XZ_StoreNo=Store_BRANCH.BRA_CODE And SYS_BRANCH.Bra_Level=1 And Sys_Users.USR_NUMBER=IN_POSXZ.XZ_CASHEIR " _
            & " And XZ_ISPOST = 0  And XZ_TYPE = 'Z' "
            LastDate = MyDll.GetDateInventory("Select TO_CHAR(Trunc(sysdate) - INTERVAL '1' SECOND,'dd/MM/yyyy  hh24:mi:ss') As Ldate from SYS.dual")

            MceIP = MyDll.GetDataInventory(MyDll.UserName, "Select SER_IP From SYS_DBCON where SER_ID= 1 ", "Tmp")
            Dim IpStr As String = MceIP.Rows(0).Item("SER_IP").ToString
            If AshDll.IsConnect(IpStr) = True Then
                NotTransSales = MyDll.GetDataInventory(MyDll.UserName, Msg, "TmpSales")
                If NotTransSales.Rows.Count <> 0 Then
                    AshDll.OpenConn()
                    For i = 0 To NotTransSales.Rows.Count - 1
                        With NotTransSales.Rows(i)
                            Msg1 = "INSERT INTO TESTDB.IN_POSXZ (XZ_BRANCHNO, XZ_POSNO, XZ_YEAR, XZ_SERIAL, XZ_DATE, XZ_FROMTIME, XZ_TOTIME, XZ_CASHEIR, XZ_SalesAmount,"
                            Msg1 = Msg1 & "XZ_ReturnAmount, XZ_CASHSALES, XZ_INCASHSALES, XZ_CREDITSALES, XZ_INCREDITSALES, XZ_COUPONSALES, XZ_INCOUPONSALES, XZ_DISCOUNTVALUE,"
                            Msg1 = Msg1 & "XZ_VOUCHER, XZ_SalesCount, XZ_ReturnCount, XZ_CreatedDate, XZ_TYPE) "
                            Msg1 = Msg1 & "VALUES(" & .Item("XZ_BRANCHNO") & "," & .Item("XZ_POSNO") & "," & .Item("XZ_YEAR") & "," & .Item("XZ_SERIAL") & ",To_date('" & Format(CDate(.Item("XZ_DATE")), "dd/MM/yyyy") & "','dd/mm/yyyy'),"
                            Msg1 = Msg1 & "To_date('" & Format(CDate(.Item("XZ_FROMTIME")), "dd/MM/yyyy HH:mm:ss") & "','dd/mm/yyyy HH24:mi:ss'),To_date('" & Format(CDate(.Item("XZ_TOTIME")), "dd/MM/yyyy HH:mm:ss") & "','dd/mm/yyyy HH24:mi:ss'),"
                            Msg1 = Msg1 & "" & .Item("XZ_CASHEIR") & "," & .Item("XZ_SALESAMOUNT") & "," & .Item("XZ_RETURNAMOUNT") & ", " & .Item("XZ_CASHSALES") & ", " & .Item("XZ_INCASHSALES") & ","
                            Msg1 = Msg1 & "" & .Item("XZ_CREDITSALES") & "," & .Item("XZ_INCREDITSALES") & "," & .Item("XZ_COUPONSALES") & "," & .Item("XZ_INCOUPONSALES") & "," & .Item("XZ_DISCOUNTVALUE") & ","
                            Msg1 = Msg1 & "'" & .Item("XZ_VOUCHER") & "'," & .Item("XZ_SALESCOUNT") & "," & .Item("XZ_RETURNCOUNT") & ","
                            Msg1 = Msg1 & "To_date('" & Format(CDate(.Item("XZ_CREATEDDATE")), "dd/MM/yyyy HH:mm:ss") & "','dd/mm/yyyy HH24:mi:ss'),'" & .Item("XZ_TYPE") & "')"

                            AshDll.Do_OleSQL(Msg1)

                            Msg = "Update IN_POSXZ Set XZ_ISPOST=1 " _
                          & " Where  XZ_YEAR=" & .Item("XZ_YEAR") & " And XZ_BranchNo=" & .Item("XZ_BranchNo") & " And XZ_SERIAL=" & .Item("XZ_SERIAL") & ""
                            MyDll.DoCommandInventory(MyDll.UserName, Msg)
                        End With
                    Next
                End If


                Str1 = " SELECT H.BRANCHNO,H.CURYEAR,TO_CHAR (H.CREATED_DATE, 'MM') AS Smonth,TO_CHAR (H.CREATED_DATE, 'dd/MM/yyyy') AS Sdate,D.ITEMNO AS ItemID, "
                Str1 = Str1 & " DECODE (SUBSTR(D.BARCODE, 1, 2),99, SUBSTR(D.BARCODE, 1, 7),D.BARCODE) AS Itemcode,D.ITEMSHORTNAME AS ItemDesc,"
                Str1 = Str1 & " D.ITEMPRICE AS Price,SUM (D.ITEMQTY) AS QTY,SUM (D.ITEMQTY * D.ITEMPRICE) AS Total "
                Str1 = Str1 & " FROM Orion.IN_POSRECEIPT H INNER JOIN Orion.IN_POSRECEIPTDTL D ON H.POSNO = D.POSNO AND H.RECEIPTNO = D.RECEIPTNO AND H.CURYEAR = D.CURYEAR "
                Str1 = Str1 & " WHERE (H.ISTRANS = 0 AND H.CREATED_DATE < To_date('" & Format(LastDate, "dd/MM/yyyy HH:mm:ss") & "','dd/mm/yyyy HH24:mi:ss') ) "
                Str1 = Str1 & " GROUP BY ITEMNO,BARCODE,ITEMSHORTNAME,ITEMPRICE,H.BRANCHNO,H.CURYEAR,TO_CHAR(H.CREATED_DATE,'MM'),TO_CHAR (H.CREATED_DATE,'dd/MM/yyyy') "
                DailySales = MyDll.GetDataInventory(MyDll.UserName, Str1, "TmpSales")
                ' BackgroundWorker1.RunWorkerAsync(150)
                If DailySales.Rows.Count <> 0 Then
                    PB1.Minimum = 1
                    PB1.Maximum = DailySales.Rows.Count - 1
                    PB1.Value = 1
                    PB1.Step = 1

                    For i = 0 To DailySales.Rows.Count - 1
                        With DailySales.Rows(i)
                            Str = "INSERT INTO TESTDB.DAILY_SALES (BRANCHNO,CURYEAR,SMONTH,SDATE,ITEMID,ITEMCODE,ITEMDESC,PRICE,QTY,TOTAL) "
                            Str = Str & " VALUES (" & .Item("BRANCHNO") & "," & .Item("CURYEAR") & "," & .Item("SMONTH") & ",To_date('" & Format(CDate(.Item("SDATE")), "dd/MM/yyyy") & "','dd/mm/yyyy'),"
                            Str = Str & " '" & .Item("ITEMID") & "','" & .Item("ITEMCODE") & "','" & .Item("ITEMDESC") & "'," & .Item("PRICE") & "," & .Item("QTY") & "," & .Item("TOTAL") & ") "
                            PB1.PerformStep()
                            AshDll.Do_OleSQL(Str)
                        End With
                    Next
                End If
                MyDll.DoCommandInventory(MyDll.UserName, "Update ORION.IN_POSRECEIPT Set ISTRANS = 1 Where ISTRANS = 0 AND H.CREATED_DATE < To_date('" & Format(LastDate, "dd/MM/yyyy HH:mm:ss") & "','dd/mm/yyyy HH24:mi:ss') ")
            End If
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub

    Private Sub BackgroundWorker1_DoWork(ByVal sender As System.Object, ByVal e As System.ComponentModel.DoWorkEventArgs) Handles BackgroundWorker1.DoWork
        Dim i As Integer
        For i = 1 To 100
            Thread.Sleep(20)      ' Slow the loop down to 200ms per step
            BackgroundWorker1.ReportProgress(i) ' Report loop count as a Percentage of completion
            If (BackgroundWorker1.CancellationPending) Then ' Test if user hit Cancel key
                e.Cancel = True
                Return
            End If
        Next
    End Sub
    Private Sub BackgroundWorker1_ProgressChanged(ByVal sender As System.Object, ByVal e As System.ComponentModel.ProgressChangedEventArgs) Handles BackgroundWorker1.ProgressChanged
        PB1.Value = e.ProgressPercentage
        PB1.Text = CStr(e.ProgressPercentage)
    End Sub
    Private Sub BackgroundWorker1_RunWorkerCompleted(ByVal sender As System.Object, ByVal e As System.ComponentModel.RunWorkerCompletedEventArgs) Handles BackgroundWorker1.RunWorkerCompleted
        If (e.Cancelled) Then
            MsgBox(" „ ≈·€«¡ «·⁄„·Ì…")
        Else
            MsgBox(" „ ≈‰Ã«“ «·⁄„·Ì… »‰Ã«Õ")
            PB1.Value = 0
        End If
    End Sub
    Private Sub UpdateSummaryRow()
        ' ﬁ«∆„… «·√⁄„œ… ›Ì DV1
        Dim baseColumnNames As String() = {
        "XZ_SALESAMOUNT", "XZ_CASHSALES", "XZ_INCASHSALES", "XZ_DEPOSIT", "CashDifference",
        "XZ_COUNTCOUNTER", "XZ_CREDITSALES", "XZ_COUPONSALES", "XZ_RECEIVABLEVALUE",
        "XZ_TALBATVALUE", "Different"
    }

        ' Õ–› «·’› «·”«»ﬁ ›Ì SumDV1 Ê≈÷«›… ’› ÃœÌœ Ê«Õœ
        SumDV1.Rows.Clear()
        SumDV1.Rows.Add()

        ' Õ”«» «·„Ã„Ê⁄ ·ﬂ· ⁄„Êœ „‰ «·√⁄„œ… Ê Œ“Ì‰Â ›Ì «·⁄„Êœ «·„ﬁ«»· ›Ì SumDV1
        For Each baseName As String In baseColumnNames
            Dim sum As Decimal = 0
            For Each row As DataGridViewRow In DV1.Rows
                If row.Cells(baseName).Value IsNot Nothing AndAlso IsNumeric(row.Cells(baseName).Value) Then
                    sum += Convert.ToDecimal(row.Cells(baseName).Value)
                End If
            Next

            Dim sumColumnName As String = baseName & "1"
            If SumDV1.Columns.Contains(sumColumnName) Then
                SumDV1.Rows(0).Cells(sumColumnName).Value = sum
            End If
        Next
    End Sub

    Private Sub ReSumValue_Click(sender As Object, e As EventArgs) Handles ReSumValue.Click
        UpdateSummaryRow()
    End Sub
End Class
