Imports System.Text
Imports MCEPos.MceCls
Public Class IN_FrmVouchers_TransferSection_LIST_LOCAL
    Public TblHead As DataTable
    Dim AshDll As New MceCls
    Dim MYColumn(,) As String
    Dim TblSequence As DataTable
    Dim VCHT_TYPE As String = "007"
    Dim MsgFilterStores As StringBuilder
    Dim MyBranchDll As New SystemInfo.Branches()
    Public MyInvoice As New Inventory.VouchersTransfer
    Dim dateTimePicker As New DateTimePicker()
    Dim _HaveStore As Integer

    'Dim MyDll As Inventory.Transactions
    Private Sub BtnClose_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnClose.Click
        Me.Close()
    End Sub
    Private Sub GetTblSequence()
        TblSequence = New DataTable("TblSequence")
        Dim Col As DataColumn
        Col = New DataColumn("Seq")
        Col.DataType = System.Type.GetType("System.String")
        TblSequence.Columns.Add(Col)
        Dim RR As DataRow
        RR = TblSequence.NewRow
        RR("Seq") = "[بلا]"
        TblSequence.Rows.Add(RR)

        RR = TblSequence.NewRow
        RR("Seq") = "1"
        TblSequence.Rows.Add(RR)

    End Sub
    Private Sub GetColumnVisible()
        If Not (MYColumn Is Nothing) Then Exit Sub
        'If UBound(MYColumn) > 0 Then Exit Sub
        ReDim MYColumn(DV1.Columns.Count - 1, 2)
        For j As Int16 = 0 To DV1.Columns.Count - 1
            MYColumn(j, 0) = DV1.Columns(j).Name.ToUpper()
            MYColumn(j, 1) = DV1.Columns(j).Visible
        Next
    End Sub
    Private Sub GetColumnVisible1111()
        ReDim MYColumn(DV1.Columns.Count - 1, 2)
        For j As Int16 = 0 To DV1.Columns.Count - 1
            MYColumn(j, 0) = DV1.Columns(j).Name.ToUpper()
            MYColumn(j, 1) = DV1.Columns(j).Visible
        Next
    End Sub

    Private Sub IN_FrmVouchers_TransferSection_LIST_Activated(ByVal sender As Object, ByVal e As System.EventArgs) Handles MyBase.Activated
        Dim CurRow As Int32
        Dim _HaveStore As Integer = MyDll.GetDataInventory(MyDll.UserName, "Select HAVESTORE From ORION.SYS_SETTINGS ", "T").Rows(0).Item(0)
        If _HaveStore = 1 Then
            BtnPrintStoreInvoice.Visible = True
        End If


        If TabControl2.SelectedTab.Name.ToUpper() = TabItemsList.Name.ToUpper() Then
            If Not (DV1.CurrentCell Is Nothing) Then
                CurRow = DV1.CurrentCell.RowIndex
            End If
        End If
        GetQuery()
        If TabControl2.SelectedTab.Name.ToUpper() = TabItemsList.Name.ToUpper() Then
            For i As Integer = CurRow To 0 Step -1
                If i >= DV1.Rows.Count Then
                Else
                    DV1.CurrentCell = DV1.Item("Bra_Descr", i)
                    Exit For
                End If
            Next i

        End If

    End Sub

    Private Sub IN_FrmVouchers_IN_LIST_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load
        Dim NSize As New Size(TabControl2.ItemSize.Width, ToolStripHead.Size.Height - 5)
        TabControl2.ItemSize = NSize


        DateTimePicker.Format = DateTimePickerFormat.Short ' Example: set the format
        dateTimePicker.Width = 100
        Dim toolStripControlHost As New ToolStripControlHost(dateTimePicker)
        ToolStrip1.Items.Add(toolStripControlHost)

        NSize = New Size(TabControl2.ItemSize.Width, ToolStripHead.Size.Height - 5)
        TabControl2.ItemSize = NSize
        TabControl2.Dock = DockStyle.Fill

        _HaveStore = MyDll.GetDataInventory(MyDll.UserName, "Select HAVESTORE From ORION.SYS_SETTINGS ", "T").Rows(0).Item(0)
        If _HaveStore = 1 Then
            BtnPrintStoreInvoice.Visible = True
            BtnPrintDirectInvoice.Visible = True
        End If

        GetColumnVisible()
        GetQuery()

        GetTblSequence()


    End Sub
    Private Sub GetQuery()
        Dim MyDate1 As String
        Dim MyDate2 As String
        Dim SysDate As DateTime = MyDll.GetDate()
        Dim DayCount As Int32 = Date.DaysInMonth(SysDate.Year, SysDate.Month)
        MyDate1 = "01/" & SysDate.Month & "/" & SysDate.Year
        MyDate2 = DayCount.ToString() & "/" & SysDate.Month & "/" & SysDate.Year
        DoQuery("VCHT_YEAR=" & SysDate.Year.ToString()) '& " AND VCHT_CURRENTDATE between to_date('" & MyDate1 & "','dd/mm/yyyy') AND to_date('" & MyDate2 & "','dd/mm/yyyy')")
        '        DoQuery("VCHT_YEAR=" & SysDate.Year.ToString() & " AND VCHT_BranchNo=" & MyDll.BranchNumber.ToString() & " AND VCHT_CURRENTDATE between to_date('" & MyDate1 & "','dd/mm/yyyy') AND to_date('" & MyDate2 & "','dd/mm/yyyy')")
    End Sub
    Private Sub DoQuery(Optional ByVal MyFilter As String = "", Optional ByVal OrderBy As String = "StoreNo,POSNO,RECEIPTno,CurDateTime")
        Dim Msg As New StringBuilder()

        BtnPreQuery.Visible = True
        BtnDoQuery.Visible = False
        'Msg = Msg.Append("SELECT IN_POSRECEIPT.RECEIPTTYPE,IN_RECEIPTTYPE.CODEDESC, IN_POSRECEIPT.ISTRANS, IN_POSRECEIPT.CURYEAR, IN_POSRECEIPT.BRANCHNO , SYS_BRANCH.Bra_Descr, IN_POSRECEIPT.STORENO , Store_BRANCH.Bra_Descr Store_Descr, IN_POSRECEIPT.POSNO, IN_POSRECEIPT.CASHIERNO, IN_POSRECEIPT.CASHIERNAME, IN_POSRECEIPT.RECEIPTNO, IN_POSRECEIPT.CURDATETIME, IN_POSRECEIPT.NETVALUE, IN_POSRECEIPT.TOTALQTY, IN_POSRECEIPT.POS_STATUS, IN_POSRECEIPT.POS_PRINTED , Sys_VCHSTATUS.SVS_Descr FROM IN_POSRECEIPT, IN_RECEIPTTYPE, SYS_BRANCH,SYS_BRANCH Store_BRANCH,Sys_VCHSTATUS Where IN_POSRECEIPT.RECEIPTTYPE = IN_RECEIPTTYPE.CODE0 AND IN_POSRECEIPT.BRANCHNO = SYS_BRANCH.BRA_NUMBER AND IN_POSRECEIPT.STORENO = Store_BRANCH.BRA_CODE AND SYS_BRANCH.Bra_Level=1 AND IN_POSRECEIPT.POS_Status=Sys_VCHSTATUS.SVS_Number")

        Msg = Msg.Append("SELECT IN_VCHHDR_Trans.*, SYS_BRANCH.Bra_Descr,SYS_BRANCH_TO.Bra_Descr Bra_DescrTo, Sys_VCHSTATUS.SVS_Descr FROM IN_VCHHDR_Trans, SYS_BRANCH,SYS_BRANCH SYS_BRANCH_TO,Sys_VCHSTATUS Where IN_VCHHDR_Trans.VCHT_BranchNo_to=SYS_BRANCH_to.BRA_NUMBER AND SYS_BRANCH_to.Bra_Level=1 AND IN_VCHHDR_Trans.VCHT_BranchNo=SYS_BRANCH.BRA_NUMBER AND SYS_BRANCH.Bra_Level=1 AND IN_VCHHDR_Trans.VCHT_STATUS=Sys_VCHSTATUS.SVS_Number AND VCHT_TYPE='" & VCHT_TYPE & "'")
        If MyFilter <> "" Then
            Msg = Msg.Append(" AND " & MyFilter)
        End If
        If OrderBy = "" Then
            Msg = Msg.Append(" Order By " & OrderBy)
        End If
        TblHead = MyDll.GetDataInventory(MyDll.UserName, Msg.ToString(), "IN_VCHHDR_Trans")

        DV1.DataSource = TblHead
        SetColumnVisible()
        TabControl2.SelectedTab = TabItemsList
    End Sub

    Private Sub SetColumnVisible()
        Dim Bool As Boolean = False
        Dim i As Integer = 0
        Dim ColName As String
        For j As Int16 = 0 To DV1.ColumnCount - 1

            DV1.Columns(j).Visible = False

        Next

        For i = 0 To UBound(MYColumn)
            ColName = MYColumn(i, 0)
            If MYColumn(i, 1) = "True" Then
                DV1.Columns(ColName).Visible = True
            Else
                DV1.Columns(ColName).Visible = False
            End If
            DV1.Columns(ColName).DisplayIndex = i + 1
            'DV1.Refresh()
        Next

    End Sub
    Private Sub SetColumnVisible111()
        Dim Bool As Boolean = False
        Dim i As Integer = 0
        For j As Int16 = 0 To DV1.ColumnCount - 1

            DV1.Columns(j).Visible = False


        Next

        i = UBound(MYColumn)
        Do Until i < 0


            For j As Int16 = DV1.ColumnCount - 1 To 0 Step -1
                If DV1.Columns(j).Name.ToUpper() = MYColumn(i, 0) Then
                    DV1.Columns(j).DisplayIndex = i
                    If MYColumn(i, 1) = "True" Then
                        DV1.Columns(j).Visible = True
                    Else
                        DV1.Columns(j).Visible = False
                    End If

                    i -= 1
                    Exit For
                End If

            Next
        Loop

    End Sub

    Private Sub BtnAdd_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnAdd.Click
        With IN_FrmVouchers_TransferSection_LOCAL
            .MdiParent = MDIForm
            .Parent = MDIForm.FrmPanel
            .Location = New Point(((MDIForm.FrmPanel.Width) - .Width) / 2, ((MDIForm.FrmPanel.Height) - .Height) / 2)
            .NewInvoice()
            .Show()
            Me.Hide()
        End With
        'With IN_FrmVouchers_TransferSection_LOCAL
        '    .MdiParent = Me.MdiParent
        '    .NewInvoice()
        '    .Show()
        '    ' MDIForm.WindowState = FormWindowState.Normal
        '    'MDIForm.WindowState = FormWindowState.Maximized
        '    Me.Hide()
        'End With
    End Sub

    Private Sub BtnForm_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnForm.Click
        ShowDetails()
    End Sub
    Private Sub ShowDetails()
        If DV1.SelectedRows Is Nothing Then Exit Sub
        If DV1.SelectedRows.Count = 0 Then Exit Sub
        If DV1.SelectedRows(0).Selected = False Then Exit Sub

        With IN_FrmVouchers_TransferSection_LOCAL
            .MdiParent = MDIForm
            .Parent = MDIForm.FrmPanel
            .Location = New Point(((MDIForm.FrmPanel.Width) - .Width) / 2, ((MDIForm.FrmPanel.Height) - .Height) / 2)
            Dim vchtSerialValue As String = DV1.CurrentRow.Cells("VCHT_Serial").Value.ToString()
            Dim foundRows As DataRow() = TblHead.Select("VCHT_Serial = '" & vchtSerialValue & "'")
            .GetInvoice(foundRows(0))
            .Show()
            Me.Hide()
        End With
    End Sub

    Private Sub BtnCopyInvoice_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
        Dim Dr As DataGridViewRow

        With IN_FrmVouchers_TransferSection_LOCAL
            Dr = DV1.CurrentRow
            .MdiParent = Me.MdiParent
            .CopyInvoice(Dr.Cells("VCHT_TYPE").Value, Dr.Cells("VCHT_YEAR").Value, Dr.Cells("VCHT_BranchNo").Value, Dr.Cells("VCHT_SERIAL").Value)
            .Show()
            'MDIForm.WindowState = FormWindowState.Normal
            'MDIForm.WindowState = FormWindowState.Maximized
            Me.Hide()
        End With
    End Sub

    Private Sub DV1_RowEnter(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewCellEventArgs)

    End Sub

    Private Sub BtnDelete_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
        DeleteSlip()
    End Sub
    Private Sub DeleteSlip()
        If DV1.SelectedRows Is Nothing Then Exit Sub
        If DV1.SelectedRows.Count = 0 Then Exit Sub
        If DV1.SelectedRows(0).Selected = False Then Exit Sub

        Dim Dr As DataGridViewRow
        Dr = DV1.CurrentRow

        If ShowMsg("ها أنت متأكد من حذف الفاتورة؟", 0, MessageBoxButtons.YesNo) = Windows.Forms.DialogResult.Yes Then
            MyInvoice.DeleteSlip(Dr.Cells("VCHT_TYPE").Value, Dr.Cells("VCHT_YEAR").Value, Dr.Cells("VCHT_BranchNo").Value, Dr.Cells("VCHT_SERIAL").Value)
            DV1.Rows.Remove(Dr)
        End If
    End Sub

    Private Sub BtnPrint_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnPrint.Click
        lb.Text = "جاري الطباعه"
        'MyInvoice.PrintInvoice(Dr.Cells("VCHT_TYPE").Value, Dr.Cells("VCHT_YEAR").Value, Dr.Cells("VCHT_SERIAL").Value, Dr.Cells("VCHT_BranchNo").Value)
        'Dr.Cells("VCHT_PRINTED").Value = True
        If _HaveStore <> 1 Then
            PrintInvoiceNew()
        ElseIf _HaveStore = 1 Then
            PrintInvoice()
        End If
        lb.Text = ""
    End Sub
    Private Sub PrintInvoiceNew()
        Dim Dr As DataGridViewRow
        Dim Rep As New CrRep_Store_Invoice
        Dim RepDS As New AshDataSet
        Dim MyInvoiceCur As New Inventory.VouchersTransfer
        Dim ItemArr As String = ""
        Dim Msg1, Msg2, Msg3, Str As String
        Dim _008Dt, _014Dt, _007Dt, _012Dt, Dt2 As DataTable
        Dim _007orDt, _014orDt, _012orDt, AllTransDT As DataTable
        Dim ReportDt As DataTable
        Dim MyDate As DateTime
        Try
            Dr = DV1.CurrentRow
            Dim TransId = Dr.Cells("VCHT_SERIAL").Value.ToString()
            Dim TeleId = Dr.Cells("VCHT_TELEGRAM").Value.ToString()
            Dim _Year = Dr.Cells("VCHT_YEAR").Value.ToString()
            MyDate = CDate(Format(CDate(Dr.Cells("VCHT_CURRENTDATE").Value.ToString()), "dd/MM/yyyy"))

            ReportDt = AshDll.GetTable()
            AshDll.OpenLocalConn()
            Str = " Select  VCHT_TYPE,VCHT_YEAR,VCHT_SERIAL,VCHT_BranchNo From  ORION.IN_VCHHDR_TRANS  " _
                & " Where VCHT_TYPE In('007','012','014') And (VCHT_TELEGRAM In ('" & TeleId & "') Or VCHT_SERIAL IN(" & TransId & ")) And  VCHT_YEAR = " & _Year & " " _
                & " Order by VCHT_TYPE,VCHT_SERIAL"
            AllTransDT = AshDll.GetOledDt(Str, "T1")

            Msg1 = "SELECT DISTINCT  VCH_DESCR AS v_desc,VDTT_TYPE AS v_Type,VDTT_YEAR AS v_Year,VDTT_NUMBER AS v_Serial, " _
                & " CONCAT(VDTT_YEAR, VDTT_BRANCHNO) || REPLACE(REPLACE(VDTT_STORE_TO, '.', ''), VDTT_BRANCHNO, '') || LPAD(REGEXP_REPLACE(VDTT_NUMBER, '[^-_]+', 1, 2), 5, '0') AS v_InvNO, " _
                & " ORION.GetBranchDesc(VDTT_STORE_TO) AS v_Store,TO_CHAR(CREATED_DATE, 'dd/MM/yyyy') AS v_Date,SUM(VDTT_TOTALROW) AS v_Total " _
                & " FROM     ORION.IN_VCHDTL_TRANS INNER JOIN ORION.IN_VCHTYPE A ON A.VCH_CODE = VDTT_TYPE " _
                & " WHERE VDTT_TYPE = '007' And VDTT_NUMBER = " & TransId & " And VDTT_YEAR = " & _Year & " " _
                & " GROUP BY VCH_DESCR,VDTT_TYPE,VDTT_YEAR,VDTT_BRANCHNO,VDTT_STORE_TO,TO_CHAR(CREATED_DATE, 'dd/MM/yyyy'),VDTT_NUMBER Order by v_Serial "
            _007Dt = AshDll.GetOledDt(Msg1, "T1")

            ' Concat(VDTT_YEAR, VDTT_BRANCHNO) || REPLACE(REPLACE(VDTT_STORE_TO,'.',''),VDTT_BRANCHNO,'')||(LPAD(REGEXP_REPLACE(VDTT_ARRANGE_SERIAL, '[^-_]+', 1, 2), 5, '0')) 

            Msg2 = " Select VCH_DESCR v_desc,VDTT_TYPE v_Type,VDTT_YEAR v_Year,VDTT_ARRANGE_SERIAL v_Serial,VCHT_BRANCH_INVOICE_NO As v_InvNO," _
                & " ORION.GetBranchDesc(VDTT_STORE_TO) v_Store,to_char(VCHT_CURRENTDATE,'dd/MM/yyyy') v_Date,Sum(VDTT_TOTALROW) v_Total From ORION.IN_VCHDTL_TRANS D INNER Join ORION.IN_VCHHDR_TRANS H ON H.VCHT_TYPE=D.VDTT_TYPE  And H.VCHT_SERIAL = D.VDTT_NUMBER " _
                & " Inner Join ORION.IN_VCHTYPE A on A.VCH_CODE = VDTT_TYPE  " _
                & " Where  VDTT_TYPE = '014'  And cast(h.VCHT_TELEGRAM as number) In (" & Trim(TeleId) & ") And VDTT_YEAR = " & _Year & "   and H.VCHT_YEAR = " & _Year & " " _
                & " GROUP BY VCH_DESCR,VDTT_TYPE,VDTT_YEAR,VDTT_ARRANGE_SERIAL,VDTT_BRANCHNO,VDTT_STORE_TO,to_char(VCHT_CURRENTDATE,'dd/MM/yyyy'),VCHT_BRANCH_INVOICE_NO Order by VDTT_ARRANGE_SERIAL  "
            '& " Where VDTT_TYPE = '014'  And h.VCHT_TELEGRAM In (Select VCHT_SERIAL From ORION.IN_VCHHDR_TRANS Where VCHT_TYPE = '007'  And VCHT_SERIAL = :X1) " _
            _014Dt = AshDll.GetOledDt(Msg2, "T2")



            'Msg3 = " Select VCH_DESCR v_desc,VDTT_TYPE v_Type,VDTT_YEAR v_Year,VDTT_ARRANGE_SERIAL v_Serial,VCHT_BRANCH_INVOICE_NO As v_InvNO," _
            '    & " ORION.GetBranchDesc(VDTT_STORE_TO) v_Store,to_char(VCHT_CURRENTDATE,'dd/MM/yyyy') v_Date,Sum(VDTT_TOTALROW) v_Total From ORION.IN_VCHDTL_TRANS D INNER Join ORION.IN_VCHHDR_TRANS H ON H.VCHT_TYPE=D.VDTT_TYPE  And H.VCHT_SERIAL = D.VDTT_NUMBER " _
            '    & " Inner Join ORION.IN_VCHTYPE A on A.VCH_CODE = VDTT_TYPE  " _
            '    & " Where VDTT_TYPE = '012'  " _
            '    & " AND VCHT_CURRENTDATE  between  To_date('" & Format(CDate(MyDate), "dd/MM/yyyy") & " 00:00:00','dd/MM/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(MyDate), "dd/MM/yyyy") & " 23:59:59','dd/MM/yyyy HH24:mi:ss') " _
            '    & " And VDTT_YEAR = " & _Year & "   And H.VCHT_YEAR = " & _Year & " " _
            '    & " GROUP BY VCH_DESCR,VDTT_TYPE,VDTT_YEAR,VDTT_ARRANGE_SERIAL,VDTT_BRANCHNO,VDTT_STORE_TO,to_char(VCHT_CURRENTDATE,'dd/MM/yyyy'),VCHT_BRANCH_INVOICE_NO Order by VDTT_ARRANGE_SERIAL  "
            ''& " Where VDTT_TYPE = '014'  And h.VCHT_TELEGRAM In (Select VCHT_SERIAL From ORION.IN_VCHHDR_TRANS Where VCHT_TYPE = '007'  And VCHT_SERIAL = :X1) " _
            '_012Dt = AshDll.GetOledDt(Msg3, "T2")

            ' & " And TO_NUMBER(h.VCHT_TELEGRAM)  In (" & Trim(TeleId) & ") " _


            'Str = " Select VCHT_SERIAL From ORION.IN_VCHHDR_TRANS Where VCHT_TYPE = '014'  And VCHT_TELEGRAM In (" & TransId & ") And VCHT_YEAR = " & _Year & "  Order By VCHT_SERIAL "
            'Dt2 = AshDll.GetOledDt(Str, "T")
            'If Dt2.Rows.Count <> 0 Then
            '    For j As Integer = 0 To Dt2.Rows.Count - 1
            '        If ItemArr <> "" Then
            '            ItemArr = " '" & Dt2.Rows(j).Item("VCHT_SERIAL").ToString & "' " & "," & ItemArr
            '        Else
            '            ItemArr = " '" & Dt2.Rows(j).Item("VCHT_SERIAL").ToString & "' "
            '        End If
            '    Next
            'End If

            'Msg3 = "SELECT VCHT_TYPE As v_Type,VCHT_YEAR As v_Year,VCHT_SERIAL As v_Serial,VCHT_BRANCH_INVOICE_NO As v_InvNO,VCHT_BY As v_Store,to_char(VCHT_INVOICE_DATE,'dd/MM/yyyy') As v_Date,VCHT_INVOICE_SUM As v_Total FROM ORION.IN_VCHHDR_TRANS  WHERE VCHT_TYPE = '014'  " _
            '    & " And VCHT_TELEGRAM in (" & ItemArr & " ) And VCHT_YEAR = " & _Year & "  " _
            '    & " GROUP BY VCHT_TYPE,VCHT_YEAR,VCHT_BRANCH_INVOICE_NO,VCHT_BRANCHNO,VCHT_STORE_TO,VCHT_BY,VCHT_INVOICE_SUM,to_char(VCHT_INVOICE_DATE,'dd/MM/yyyy'),VCHT_SERIAL Order by VCHT_BRANCH_INVOICE_NO "

            '_008Dt = AshDll.GetOledDt(Msg3, "T3")

            ReportDt.Clear()
            'If _008Dt.Rows.Count <> 0 Then
            '    For i As Integer = 0 To _008Dt.Rows.Count - 1
            '        With _008Dt.Rows(i)
            '            ReportDt.Rows.Add(.Item("v_Type"), .Item("v_Year"), .Item("v_Serial"), .Item("v_InvNO"), .Item("v_Store"), .Item("v_Date"), .Item("v_Total"))
            '        End With
            '    Next
            'End If
            If _007Dt.Rows.Count <> 0 Then
                For i As Integer = 0 To _007Dt.Rows.Count - 1
                    With _007Dt.Rows(i)
                        ReportDt.Rows.Add(.Item("v_desc"), .Item("v_Type"), .Item("v_Year"), .Item("v_Serial"), .Item("v_InvNO"), .Item("v_Store"), .Item("v_Date"), .Item("v_Total"))
                    End With
                Next
            End If
            If _014Dt.Rows.Count <> 0 Then
                For i As Integer = 0 To _014Dt.Rows.Count - 1
                    With _014Dt.Rows(i)
                        ReportDt.Rows.Add(.Item("v_desc"), .Item("v_Type"), .Item("v_Year"), .Item("v_Serial"), .Item("v_InvNO"), .Item("v_Store"), .Item("v_Date"), .Item("v_Total"))
                    End With
                Next
            End If

            'If _012Dt.Rows.Count <> 0 Then
            '    For i As Integer = 0 To _012Dt.Rows.Count - 1
            '        With _012Dt.Rows(i)
            '            ReportDt.Rows.Add(.Item("v_desc"), .Item("v_Type"), .Item("v_Year"), .Item("v_Serial"), .Item("v_InvNO"), .Item("v_Store"), .Item("v_Date"), .Item("v_Total"))
            '        End With
            '    Next
            'End If

            AshDll.CloseConn()
            If ReportDt.Rows.Count <> 0 Then
                MyInvoiceCur.TblHeader = AllTransDT
                Rep.SetDataSource(ReportDt)
                Dim Frm As New Frm_Report
                Rep.SetParameterValue("BranchName", MyDll.BranchName)
                Rep.SetParameterValue("TransID", TransId)
                Frm.CrV.ReportSource = Rep
                Frm.MyInvoice = MyInvoiceCur ' MyInvoice '.PrintInvoice()
                Frm.CrV.Zoom(1)
                Frm.Show()
            End If


        Catch ex As Exception

        End Try
    End Sub
    Private Sub PrintInvoice()
        Dim Dr As DataGridViewRow
        Dim Rep As New CrRep_Vouchers_TransferSection_LOCAL
        Dim RepDS As New GlobalDS
        Dim RepDs1 As New DataSet
        Dim MyInvoiceCur As New Inventory.VouchersTransfer
        Dim Msg As String
        Dr = DV1.CurrentRow
        Msg = "Select IN_VCHHDR_Trans.* FROM IN_VCHHDR_Trans Where VCHT_BranchNo=" & Dr.Cells("VCHT_BranchNo").Value.ToString() & " And VCHT_SERIAL=" & Dr.Cells("VCHT_SERIAL").Value.ToString() & " And VCHT_YEAR=" & Dr.Cells("VCHT_YEAR").Value.ToString() & " And VCHT_TYPE='" & VCHT_TYPE & "'"
        MyInvoiceCur.SelectHeader(Msg)
        MyInvoiceCur.InvoiceDetails("", "")
        '   RepDS.Tables("IN_VCHHDR_TRANS").Merge(MyInvoiceCur.TblHeader.Copy)

        RepDs1.Tables.Add(MyInvoiceCur.TblHeader.Copy)

        If Dr.Cells("VCHT_Status").Value = 0 Then
            MyInvoiceCur.TblDetails = ArrangeTransTemp(MyInvoiceCur.TblDetails)
            MyInvoiceCur.TblDetails = GetCartonsTemp(MyInvoiceCur.TblDetails)
        End If

        '   RepDS.Tables("IN_VCHDTL_TRANS").Merge(MyInvoiceCur.TblDetails.Copy)
        RepDs1.Tables.Add(MyInvoiceCur.TblDetails.Copy)

        Rep.SetDataSource(RepDs1)

        Try
            Dim Frm As New Frm_Report
            Rep.SetParameterValue("BranchName", MyDll.BranchName)
            Frm.CrV.ReportSource = Rep
            'If Frm.ShowDialog(Me) = Windows.Forms.DialogResult.Yes Then
            'MyInvoice.PrintInvoice(Dr.Cells("VCHT_TYPE").Value, Dr.Cells("VCHT_YEAR").Value, Dr.Cells("VCHT_SERIAL").Value, Dr.Cells("VCHT_BranchNo").Value)
            'End If
            'Dr.Cells("VCHT_PRINTED").Value = True
            Frm.MyInvoice = MyInvoiceCur ' MyInvoice '.PrintInvoice()
            Frm.CrV.Zoom(1)
            Frm.Show()
            '  MyInvoice.PrintInvoice()
        Catch ex As Exception
            ShowMsg("تأكد من الطابعة", 0)
        End Try

    End Sub
    Public Function ArrangeTransTemp(ByVal Tbl As DataTable) As DataTable
        Dim RRFound() As DataRow
        Dim MyInt As Int32
        Dim MyCounter As Int32 = 0
        Dim Dr As DataGridViewRow
        If Tbl.Rows.Count = 0 Then
            Return Tbl
        End If
        Dim CurStore As String = ""
        Dim NewStore As String = ""

        RRFound = Tbl.Select("1=1", "VDTT_STORE", DataViewRowState.CurrentRows)
        If RRFound.Length = 0 Then
            Return Tbl
        End If

        Dr = DV1.CurrentRow
        MyInt = MyInvoice.SelectSerialsStore(Dr.Cells("VCHT_TYPE").Value, Dr.Cells("VCHT_YEAR").Value, RRFound(0)("VDTT_STORE_TO")) + 1

        CurStore = RRFound(0)("VDTT_STORE")
        NewStore = RRFound(0)("VDTT_STORE")
        RRFound(0)("VDTT_Arrange_SERIAL") = MyInt
        MyCounter += 1

        For I As Int32 = 1 To RRFound.Length - 1
            MyCounter += 1
            NewStore = RRFound(I)("VDTT_STORE")

            RRFound(I)("VDTT_Arrange_SERIAL") = MyInt

            If MyCounter = MaxRec Then
                MyInt += 1
                MyCounter = 0
                CurStore = RRFound(I)("VDTT_STORE")
            End If

            If CurStore <> NewStore Then
                MyInt += 1
                MyCounter = 1
                CurStore = RRFound(I)("VDTT_STORE")
                RRFound(I)("VDTT_Arrange_SERIAL") = MyInt
            End If
        Next I

        Tbl.AcceptChanges()

        Return Tbl.Copy
    End Function
    Private Function GetCartonsTemp(ByVal Tbl As DataTable) As DataTable
        Dim RRFound() As DataRow
        Dim MyInt As Int32
        Dim MyCounter As Int32 = 0
        Dim Cartons As Double
        Dim Msg As String

        If Tbl.Rows.Count = 0 Then
            Return Tbl
        End If
        Dim CurItem As String = ""
        Dim NewItem As String = ""

        RRFound = Tbl.Select("1=1", "VDTT_ITMCODE", DataViewRowState.CurrentRows)
        If RRFound.Length = 0 Then
            Return Tbl
        End If

        CurItem = RRFound(0)("VDTT_ITMCODE")
        NewItem = RRFound(0)("VDTT_ITMCODE")
        Msg = "Select IC_Units From IN_Carton Where IC_Code in (Select ICS_Code From IN_ITEMS_Cartons,IN_ITEMS Where ICS_Code=IC_Code AND IN_ITEMS.ITM_CODE=IN_ITEMS_Cartons.ICS_ITEM AND ICS_ITEM='" & NewItem & "') "
        Try
            Cartons = MyDll.GetDoubleInventory(Msg)
        Catch ex As Exception
            Cartons = 0.0
        End Try
        RRFound(0)("VDTT_CARTON") = Cartons
        For I As Int32 = 1 To RRFound.Length - 1
            MyCounter += 1
            NewItem = RRFound(I)("VDTT_ITMCODE")
            RRFound(I)("VDTT_CARTON") = Cartons
            If CurItem <> NewItem Then
                MyInt += 1
                MyCounter = 1
                CurItem = RRFound(I)("VDTT_ITMCODE")
                Try
                    Msg = "Select IC_Units From IN_Carton Where IC_Code in (Select ICS_Code From IN_ITEMS_Cartons,IN_ITEMS Where ICS_Code=IC_Code AND IN_ITEMS.ITM_CODE=IN_ITEMS_Cartons.ICS_ITEM AND ICS_ITEM='" & NewItem & "') "
                    Cartons = MyDll.GetDoubleInventory(Msg)
                Catch ex As Exception
                    Cartons = 0.0
                End Try
                RRFound(I)("VDTT_CARTON") = Cartons
            End If
        Next I
        Tbl.AcceptChanges()
        Return Tbl.Copy
    End Function
    Public Function ArrangeTrans() As Boolean
        Dim RRFound() As DataRow
        Dim MyInt As Int32
        Dim MyCounter As Int32 = 0
        If MyInvoice.TblDetails.Rows.Count = 0 Then
            Return False
        End If
        Dim CurStore As String = ""
        Dim NewStore As String = ""

        RRFound = MyInvoice.TblDetails.Select("1=1", "VDTT_STORE_TO", DataViewRowState.CurrentRows)
        If RRFound.Length = 0 Then
            Return False
        End If


        MyInt = MyInvoice.NewSerialsTrans()
        CurStore = RRFound(0)("VDTT_STORE_TO")
        NewStore = RRFound(0)("VDTT_STORE_TO")
        RRFound(0)("VDTT_Arrange_SERIAL") = MyInt
        MyCounter += 1

        For I As Int32 = 1 To RRFound.Length - 1

            MyCounter += 1
            NewStore = RRFound(I)("VDTT_STORE_TO")
            RRFound(I)("VDTT_Arrange_SERIAL") = MyInt

            If MyCounter = MaxRec Then
                MyInt = MyInvoice.NewSerialsTrans()
                MyCounter = 0
                CurStore = RRFound(I)("VDTT_STORE_TO")
            End If

            If CurStore <> NewStore Then
                MyInt = MyInvoice.NewSerialsTrans()
                MyCounter = 1
                CurStore = RRFound(I)("VDTT_STORE_TO")
                RRFound(I)("VDTT_Arrange_SERIAL") = MyInt
            End If

        Next I

        Return True
    End Function
    Private Sub BtnCancel_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnCancel.Click
        Dim Dr As DataGridViewRow
        Dr = DV1.CurrentRow
        If ShowMsg("هل أنت متأكد من إلغاء الفاتورة؟", 0, MessageBoxButtons.YesNo) = Windows.Forms.DialogResult.Yes Then
            If MyInvoice.ReverseData(Dr.Cells("VCHT_TYPE").Value, Dr.Cells("VCHT_YEAR").Value, Dr.Cells("VCHT_SERIAL").Value, Dr.Cells("VCHT_BranchNo").Value) = False Then
                ShowMsg("حدث خطأ في ترحيل البيانات.", 0, MessageBoxButtons.OK)
            Else
                Dr.Cells("SVS_Descr").Value = "الغاء"
                Dr.Cells("VCHT_STATUS").Value = "3"
                BtnCancel.Enabled = False
            End If
        End If
    End Sub

    Private Sub DV1_DoubleClick(ByVal sender As System.Object, ByVal e As System.EventArgs)
        ShowDetails()
    End Sub

    Private Sub IN_FrmVouchers_TransferSection_LIST_Shown(ByVal sender As Object, ByVal e As System.EventArgs) Handles MyBase.Shown

    End Sub

    Private Sub BtnDoQuery_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnDoQuery.Click
        DoSearch()
    End Sub

    Private Sub DoSearch()
        Dim Msg As New StringBuilder()
        Dim MsgTemp As String
        Dim Nod As New NodeClass
        Dim XX As ListViewItem
        Dim CC As String
        Msg = Msg.Append(" 2=2 ")

        If ChckDate.Checked = True Then
            If (IsDate(DT_VCHT_INVOICE_DATE1.Value) = True) And (IsDate(DT_VCHT_INVOICE_DATE2.Value) = True) Then
                Msg = Msg.Append(" AND " & DT_VCHT_INVOICE_DATE1.Tag & " between  To_date('" & Format(CDate(DT_VCHT_INVOICE_DATE1.Value), "dd/MM/yyyy") & " 00:00:00','dd/mm/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(DT_VCHT_INVOICE_DATE2.Text), "dd/MM/yyyy") & " 23:59:59','dd/mm/yyyy HH24:mi:ss')")
                'MsgFilter = MsgFilter.Append(" AND (to_date(CurDateTime,'dd/MM/yyyy') between " & Msg & ")")
            ElseIf (IsDate(DT_VCHT_INVOICE_DATE1.Value) = True) Then
                Msg = Msg.Append(" AND " & DT_VCHT_INVOICE_DATE1.Tag & " between  To_date('" & Format(CDate(DT_VCHT_INVOICE_DATE1.Text), "dd/MM/yyyy") & " 00:00:00','dd/MM/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(DT_VCHT_INVOICE_DATE2.Text), "dd/MM/yyyy") & " 23:59:59','dd/MM/yyyy HH24:mi:ss')")
            ElseIf (IsDate(DT_VCHT_INVOICE_DATE2.Value) = True) Then
                Msg = Msg.Append(" AND " & DT_VCHT_INVOICE_DATE1.Tag & " between  To_date('" & Format(CDate(DT_VCHT_INVOICE_DATE1.Text), "dd/MM/yyyy") & " 00:00:00','dd/MM/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(DT_VCHT_INVOICE_DATE2.Text), "dd/MM/yyyy") & " 23:59:59','dd/MM/yyyy HH24:mi:ss')")
            End If
        End If
        MsgTemp = ""

        For I As Int32 = 1 To LvCasheir.Items.Count - 1
            XX = LvCasheir.Items(I)
            If XX.Checked = True Then
                If MsgTemp = "" Then
                    MsgTemp = XX.Tag
                Else
                    MsgTemp = MsgTemp & "," & XX.Tag & ""
                End If
            End If
        Next

        If MsgTemp <> "" Then
            Msg = Msg.Append(" AND Created_User in(" & MsgTemp & ")")
        End If

        MsgTemp = ""
        For I As Integer = 1 To LvPOSNo.Items.Count - 1
            XX = LvPOSNo.Items(I)
            If XX.Checked = True Then
                If MsgTemp = "" Then
                    MsgTemp = XX.Tag

                Else
                    MsgTemp = MsgTemp & "," & XX.Tag & ""
                End If
            End If
        Next

        If MsgTemp <> "" Then
            Msg = Msg.Append(" AND VCHT_STATION_NO in(" & MsgTemp & ")")
        End If



        MsgTemp = ""
        If (Txt_VCHT_SERIAL1.Text <> "") And (Txt_VCHT_SERIAL2.Text <> "") Then
            Msg = Msg.Append(" AND " & Txt_VCHT_SERIAL1.Tag & " Between " & Txt_VCHT_SERIAL1.Text & " AND " & Txt_VCHT_SERIAL2.Text)
        ElseIf (Txt_VCHT_SERIAL1.Text <> "") Then
            Msg = Msg.Append(" AND " & Txt_VCHT_SERIAL1.Tag & "=" & Txt_VCHT_SERIAL1.Text)
        ElseIf (Txt_VCHT_SERIAL2.Text <> "") Then
            Msg = Msg.Append(" AND " & Txt_VCHT_SERIAL2.Tag & "=" & Txt_VCHT_SERIAL2.Text)
        End If
        'Txt_netValue
        If (Txt_VCHT_INVOICE_SUM1.Text <> "") And (Txt_VCHT_INVOICE_SUM2.Text <> "") Then
            Msg = Msg.Append(" AND " & Txt_VCHT_INVOICE_SUM1.Tag & " Between " & Txt_VCHT_INVOICE_SUM1.Text & " AND " & Txt_VCHT_INVOICE_SUM2.Text)
        ElseIf (Txt_VCHT_INVOICE_SUM1.Text <> "") Then
            Msg = Msg.Append(" AND " & Txt_VCHT_INVOICE_SUM1.Tag & "=" & Txt_VCHT_INVOICE_SUM1.Text)
        ElseIf (Txt_VCHT_INVOICE_SUM2.Text <> "") Then
            Msg = Msg.Append(" AND " & Txt_VCHT_INVOICE_SUM2.Tag & "=" & Txt_VCHT_INVOICE_SUM2.Text)
        End If

        If (Txt_VCHT_YEAR1.Text <> "") And (Txt_VCHT_YEAR2.Text <> "") Then
            Msg = Msg.Append(" AND " & Txt_VCHT_YEAR1.Tag & " Between " & Txt_VCHT_YEAR1.Text & " AND " & Txt_VCHT_YEAR2.Text)
        ElseIf (Txt_VCHT_YEAR1.Text <> "") Then
            Msg = Msg.Append(" AND " & Txt_VCHT_YEAR1.Tag & "=" & Txt_VCHT_YEAR1.Text)
        ElseIf (Txt_VCHT_YEAR2.Text <> "") Then
            Msg = Msg.Append(" AND " & Txt_VCHT_YEAR2.Tag & "=" & Txt_VCHT_YEAR2.Text)
        End If

        MsgTemp = ""

        Msg = Msg.Append(" AND 0 not in (Select Count(*) From IN_VCHDTL_TRANS B Where B.VDTT_TYPE=IN_VCHHDR_Trans.VCHT_TYPE AND B.VDTT_YEAR=IN_VCHHDR_Trans.VCHT_YEAR AND B.VDTT_NUMBER=IN_VCHHDR_Trans.VCHT_SERIAL AND B.VDTT_BRANCHNO=IN_VCHHDR_Trans.VCHT_BranchNo AND B.VDTT_TYPE='" & VCHT_TYPE & "'")
        If (Txt_VDTT_ITMCODE.Text <> "") Then
            'Msg = Msg.Append(" AND " & Txt_itemno.Tag & "='" & Txt_itemno.Text & "'")
            Msg = Msg.Append(" AND B.VDTT_ITMCODE='" & Txt_VDTT_ITMCODE.Text & "'")
        End If


        If (Txt_VDTT_Arrange_SERIAL1.Text <> "") And (Txt_VDTT_Arrange_SERIAL2.Text <> "") Then
            ' Msg = Msg.Append(" AND 0 not in(" & Txt_VDTT_Arrange_SERIAL1.Tag & " Between " & Txt_VDTT_Arrange_SERIAL1.Text & " AND " & Txt_VDTT_Arrange_SERIAL2.Text)
            MsgTemp = MsgTemp & " AND B." & Txt_VDTT_Arrange_SERIAL1.Tag & " between " & Txt_VDTT_Arrange_SERIAL1.Text & " AND " & Txt_VDTT_Arrange_SERIAL2.Text
        ElseIf (Txt_VDTT_Arrange_SERIAL1.Text <> "") Then
            MsgTemp = MsgTemp & " AND B." & Txt_VDTT_Arrange_SERIAL1.Tag & "=" & Txt_VDTT_Arrange_SERIAL1.Text
        ElseIf (Txt_VDTT_Arrange_SERIAL2.Text <> "") Then
            MsgTemp = MsgTemp & " AND B." & Txt_VDTT_Arrange_SERIAL2.Tag & "=" & Txt_VDTT_Arrange_SERIAL2.Text
        End If

        If MsgTemp <> "" Then
            Msg = Msg.Append(" " & MsgTemp)
        End If

        MsgFilterStores = New StringBuilder
        Dim MsgTemp1 As String = ""
        For I As Integer = 0 To Tv1.Nodes.Count - 1
            Nod = Tv1.Nodes(I)
            GetNodeChild(Nod)
        Next

        If MsgFilterStores.Length > 0 Then
            Msg = Msg.Append(" AND VDTT_STORE in(" & MsgFilterStores.ToString() & ")")
        End If

        MsgTemp1 = ""
        MsgFilterStores = New StringBuilder
        For I As Integer = 0 To TV2.Nodes.Count - 1
            Nod = TV2.Nodes(I)
            GetNodeChild(Nod)
        Next

        If MsgFilterStores.Length > 0 Then
            Msg = Msg.Append(" AND VDTT_STORE_To in(" & MsgFilterStores.ToString() & ")")
        End If

        If MsgTemp1 <> "" Then

        End If

        Msg = Msg.Append(")")

        MsgTemp = ""
        DoQuery(Msg.ToString())

    End Sub
    Private Sub GetNodeChild(ByVal MyParentNod As NodeClass)
        Dim I As Int32 = 0
        Dim Nod As NodeClass

        For I = 0 To MyParentNod.Nodes.Count - 1
            Nod = MyParentNod.Nodes(I)
            If Nod.Checked = True Then
                If (MyParentNod.Any_Level_Number = MyBranchDll.MaxLevel - 1) Then

                    If MsgFilterStores.Length = 0 Then
                        MsgFilterStores = MsgFilterStores.Append("'" & Nod.Any_FullPath & "'")
                    Else
                        MsgFilterStores = MsgFilterStores.Append(",'" & Nod.Any_FullPath & "'")
                    End If
                End If
            End If

            GetNodeChild(Nod)
        Next

    End Sub

    Private Sub BtnPreQuery_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnPreQuery.Click
        NewQuery()
    End Sub
    Private Sub NewQuery()
        BtnPreQuery.Visible = False
        BtnDoQuery.Visible = True
        TabControl2.SelectedTab = TabItemsQuery
    End Sub

    Private Sub BtnPrintRF_Click(sender As Object, e As EventArgs) Handles BtnPrintRF.Click
        Dim Rep As New CrRep_Store_Invoice
        Dim RepDS As New AshDataSet
        Dim MyInvoiceCur As New Inventory.VouchersTransfer
        Dim ItemArr As String = ""
        Dim Msg3 As String
        Dim _012Dt As DataTable
        Dim _012orDt, AllTransDT As DataTable
        Dim ReportDt As DataTable
        Dim MyDate As DateTime
        Try

            Dim _Year = dateTimePicker.Value.Year

            ReportDt = AshDll.GetTable()
            AshDll.OpenLocalConn()
            Msg3 = " Select VCH_DESCR v_desc,VDTT_TYPE v_Type,VDTT_YEAR v_Year,VCHT_SERIAL v_Serial,VCHT_BRANCH_INVOICE_NO As v_InvNO," _
                & " ORION.GetBranchDesc(VDTT_STORE_TO) v_Store,to_char(VCHT_CURRENTDATE,'dd/MM/yyyy') v_Date,Sum(VDTT_TOTALROW) v_Total From ORION.IN_VCHDTL_TRANS D INNER Join ORION.IN_VCHHDR_TRANS H ON H.VCHT_TYPE=D.VDTT_TYPE  And H.VCHT_SERIAL = D.VDTT_NUMBER " _
                & " Inner Join ORION.IN_VCHTYPE A on A.VCH_CODE = VDTT_TYPE  " _
                & " Where VDTT_TYPE = '012'  " _
                & " AND VCHT_CURRENTDATE  between  To_date('" & Format(CDate(dateTimePicker.Value), "dd/MM/yyyy") & " 00:00:00','dd/MM/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(dateTimePicker.Value), "dd/MM/yyyy") & " 23:59:59','dd/MM/yyyy HH24:mi:ss') " _
                & " And VDTT_YEAR = " & _Year & "   And H.VCHT_YEAR = " & _Year & " " _
                & " GROUP BY VCH_DESCR,VDTT_TYPE,VDTT_YEAR,VCHT_SERIAL,VDTT_BRANCHNO,VDTT_STORE_TO,to_char(VCHT_CURRENTDATE,'dd/MM/yyyy'),VCHT_BRANCH_INVOICE_NO Order by VCHT_SERIAL  "
            '& " Where VDTT_TYPE = '014'  And h.VCHT_TELEGRAM In (Select VCHT_SERIAL From ORION.IN_VCHHDR_TRANS Where VCHT_TYPE = '007'  And VCHT_SERIAL = :X1) " _
            _012Dt = AshDll.GetOledDt(Msg3, "T2")
            ReportDt.Clear()
            Dim TransId
            If _012Dt.Rows.Count <> 0 Then
                TransId = _012Dt.Rows(0).Item("v_Serial")
                For i As Integer = 0 To _012Dt.Rows.Count - 1
                    With _012Dt.Rows(i)
                        ReportDt.Rows.Add(.Item("v_desc"), .Item("v_Type"), .Item("v_Year"), .Item("v_Serial"), .Item("v_InvNO"), .Item("v_Store"), .Item("v_Date"), .Item("v_Total"))
                    End With
                Next
            End If

            AshDll.CloseConn()
            If ReportDt.Rows.Count <> 0 Then
                MyInvoiceCur.TblHeader = AllTransDT
                Rep.SetDataSource(ReportDt)
                Dim Frm As New Frm_Report
                Rep.SetParameterValue("BranchName", MyDll.BranchName)
                Rep.SetParameterValue("TransID", TransId)
                Frm.CrV.ReportSource = Rep
                Frm.MyInvoice = MyInvoiceCur ' MyInvoice '.PrintInvoice()
                Frm.CrV.Zoom(1)
                Frm.Show()
            End If


        Catch ex As Exception

        End Try
    End Sub

    Private Sub BtnPrintStoreInvoice_Click(sender As Object, e As EventArgs) Handles BtnPrintStoreInvoice.Click
        Dim Rep As New CrRep_Store_Invoice
        Dim RepDS As New AshDataSet
        Dim MyInvoiceCur As New Inventory.VouchersTransfer
        Dim ItemArr As String = ""
        Dim Msg3 As String
        Dim _012Dt As DataTable
        Dim _012orDt, AllTransDT As DataTable
        Dim ReportDt As DataTable
        Dim MyDate As DateTime
        Try

            Dim _Year = dateTimePicker.Value.Year

            ReportDt = AshDll.GetTable()
            AshDll.OpenLocalConn()
            Msg3 = " Select VCH_DESCR v_desc,VDTT_TYPE v_Type,VDTT_YEAR v_Year,VCHT_SERIAL v_Serial,VCHT_BRANCH_INVOICE_NO As v_InvNO," _
                & " ORION.GetBranchDesc(VDTT_STORE_TO) v_Store,to_char(VCHT_CURRENTDATE,'dd/MM/yyyy') v_Date,Sum(VDTT_TOTALROW) v_Total From ORION.IN_VCHDTL_TRANS D INNER Join ORION.IN_VCHHDR_TRANS H ON H.VCHT_TYPE=D.VDTT_TYPE  And H.VCHT_SERIAL = D.VDTT_NUMBER " _
                & " Inner Join ORION.IN_VCHTYPE A on A.VCH_CODE = VDTT_TYPE  " _
                & " Where VDTT_TYPE = '014'  And VCHT_ISTRANS = 9 " _
                & " AND VCHT_CURRENTDATE  between  To_date('" & Format(CDate(dateTimePicker.Value), "dd/MM/yyyy") & " 00:00:00','dd/MM/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(dateTimePicker.Value), "dd/MM/yyyy") & " 23:59:59','dd/MM/yyyy HH24:mi:ss') " _
                & " And VDTT_YEAR = " & _Year & "   And H.VCHT_YEAR = " & _Year & " " _
                & " GROUP BY VCH_DESCR,VDTT_TYPE,VDTT_YEAR,VCHT_SERIAL,VDTT_BRANCHNO,VDTT_STORE_TO,to_char(VCHT_CURRENTDATE,'dd/MM/yyyy'),VCHT_BRANCH_INVOICE_NO Order by VCHT_SERIAL  "
            '& " Where VDTT_TYPE = '014'  And h.VCHT_TELEGRAM In (Select VCHT_SERIAL From ORION.IN_VCHHDR_TRANS Where VCHT_TYPE = '007'  And VCHT_SERIAL = :X1) " _
            _012Dt = AshDll.GetOledDt(Msg3, "T2")
            ReportDt.Clear()
            Dim TransId
            If _012Dt.Rows.Count <> 0 Then
                TransId = _012Dt.Rows(0).Item("v_Serial")
                For i As Integer = 0 To _012Dt.Rows.Count - 1
                    With _012Dt.Rows(i)
                        ReportDt.Rows.Add(.Item("v_desc"), .Item("v_Type"), .Item("v_Year"), .Item("v_Serial"), .Item("v_InvNO"), .Item("v_Store"), .Item("v_Date"), .Item("v_Total"))
                    End With
                Next
            End If

            AshDll.CloseConn()
            If ReportDt.Rows.Count <> 0 Then
                MyInvoiceCur.TblHeader = AllTransDT
                Rep.SetDataSource(ReportDt)
                Dim Frm As New Frm_Report
                Rep.SetParameterValue("BranchName", MyDll.BranchName)
                Rep.SetParameterValue("TransID", TransId)
                Frm.CrV.ReportSource = Rep
                Frm.MyInvoice = MyInvoiceCur ' MyInvoice '.PrintInvoice()
                Frm.CrV.Zoom(1)
                Frm.Show()
            End If


        Catch ex As Exception

        End Try
    End Sub

    Private Sub BtnPrintDirectInvoice_Click(sender As Object, e As EventArgs) Handles BtnPrintDirectInvoice.Click
        lb.Text = "جاري الطباعه"
        PrintInvoiceNew()
        lb.Text = ""
    End Sub
End Class