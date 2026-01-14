Imports System.Text
Imports QRCoder
Imports System.IO

Public Class IN_FrmPOSReceiptList
    Public TblHead As DataTable
    Dim MYColumn(10, 2) As String
    Dim TblSequence As DataTable
    Dim MyVal As Boolean
    Dim rep As New Receipt1Copy
    Dim rep1 As New CrRepTaxDetails
    Public MyInvoice As Inventory.Sales
    Dim Ash As New MceCls
    Dim _PrintBtn As Integer
    Dim _UpdateCustomerName As Double = False
    Dim _CustomerFound As Integer = 0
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
        'If Ind <> I Then
        'Return False
        'End If
        'Dim RRFound() As DataRow = TblSequence.Select("Seq='" & (Ind + 1).ToString() & "'")

        'If RRFound.Length > 0 Then

        'Return False
        'End If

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

    Private Sub PopulateCmb(ByVal CMB As ComboBox)
        Dim J As Int16 = CMB.SelectedIndex
        'If MyVal = True Then Exit Sub
        'MyVal = True
        'CMB.DataSource = TblSequence '.Tables("tbl0")
        'CMB.DisplayMember = "Seq"
        'CMB.ValueMember = "Seq"
        'Exit Sub
        TblSequence.AcceptChanges()
        CMB.Items.Clear()
        For i As Int16 = 0 To TblSequence.Rows.Count - 1
            If TblSequence.Rows(i).RowState <> DataRowState.Deleted Then
                CMB.Items.Add(TblSequence.Rows(i)("Seq"))
            Else
                CMB.Items.Add(i)
            End If
        Next
        If CMB.Items.Count < J Then
            CMB.SelectedIndex = J - 1
        Else
            CMB.SelectedIndex = J
        End If

    End Sub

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

    Private Sub IN_FrmPOSReceiptList_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load
        Dim NSize As New Size(TabControl2.ItemSize.Width, ToolStripHead.Size.Height - 5)
        TabControl2.ItemSize = NSize
        BtnCancel.Visible = False
        NSize = New Size(TabControl2.ItemSize.Width, ToolStripHead.Size.Height - 5)
        TabControl2.ItemSize = NSize
        TabControl2.Dock = DockStyle.Fill

        If My.Settings.LoginType = 1 Then
            DiscountInfo.Visible = True
        End If
        GetColumnVisible()
        'GetQuery()
        NewQuery()
        GetTblSequence()
        'PopulateAllCMB()
        AddHandler TblSequence.RowChanged, AddressOf RowAddedSeq
        AddHandler TblSequence.RowDeleted, AddressOf RowDeletedSeq

        RefLists()
        GetSecurity()
        CheckFormSecurity()
    End Sub
    Private Sub CheckFormSecurity()
        BtnAdd.Enabled = CheckSecurity("1.1.1")
        BtnCopyInvoice.Enabled = CheckSecurity("1.1.15")
        BtnCancel.Enabled = CheckSecurity("1.1.16")
        BtnDelete.Enabled = CheckSecurity("1.1.20")
        BtnPreQuery.Enabled = CheckSecurity("1.1.21")
        BtnDoQuery.Enabled = CheckSecurity("1.1.21")
        BtnPrint.Visible = CheckSecurity("1.2.4.2.1")
        ExpToExcel.Visible = CheckSecurity("1.2.4.2.2")
        BtnPrintVatInvoice.Visible = CheckSecurity("1.2.4.2.3")
    End Sub

    Private Sub RefLists()
        Dim Tbl As DataTable
        Dim Msg As String
        Dim XX As ListViewItem

        LvReceiptType.Items.Clear()
        LvReceiptType.Items.Add("[«·ﬂ·]")
        Msg = "select code0, codedesc from IN_receiptType"
        Tbl = MyDll.GetDataInventory(MyDll.UserName,Msg, "IN_receiptType")
        For i As Int32 = 0 To Tbl.Rows.Count - 1
            XX = LvReceiptType.Items.Add("")
            XX.Text = "      " & Tbl.Rows(i)("codedesc")
            XX.Tag = Tbl.Rows(i)("code0")
        Next

        LvCasheir.Items.Clear()
        LvCasheir.Items.Add("[«·ﬂ·]")
        Tbl = MyDll.GetUsers()
        For i As Int32 = 0 To Tbl.Rows.Count - 1
            XX = LvCasheir.Items.Add("")
            XX.Text = "      " & Tbl.Rows(i)("Usr_Name")
            XX.Tag = Tbl.Rows(i)("Usr_Number")
        Next

        LvPOSNo.Items.Clear()
        LvPOSNo.Items.Add("[«·ﬂ·]")
        Msg = "Select * from IN_POS"
        Tbl = MyDll.GetDataInventory(MyDll.UserName,Msg, "IN_POS")
        For i As Int32 = 0 To Tbl.Rows.Count - 1
            XX = LvPOSNo.Items.Add("")
            XX.Text = "      " & Tbl.Rows(i)("POS_No")
            XX.Tag = Tbl.Rows(i)("POS_No")
        Next

        LvSections.Items.Clear()
        LvSections.Items.Add("[«·ﬂ·]")
        Msg = "Select lev3.Bra_Descr , lev3.Bra_Code From SYS_Branch Lev1,SYS_Branch Lev2, SYS_Branch Lev3 Where lev1.bra_Number=" & MyDll.BranchNumber.ToString() & " AND lev2.Bra_Parent=lev1.Bra_Code AND lev3.Bra_Parent=lev2.Bra_Code AND Lev3.Bra_Level=3 and Lev3.Bra_Type=2 Order By lev3.Bra_Code"
        Tbl = MyDll.GetDataInventory(MyDll.UserName,Msg, "SYS_Branch")
        For i As Int32 = 0 To Tbl.Rows.Count - 1
            XX = LvSections.Items.Add("")
            XX.Text = "      " & Tbl.Rows(i)("Bra_Descr")
            XX.Tag = Tbl.Rows(i)("Bra_Code")
        Next

    End Sub
   
    Private Sub GetQuery()
        Dim MyDate1 As String
        Dim MyDate2 As String
        Dim SysDate As DateTime = MyDll.GetDate()
        Dim DayCount As Int32 = Date.DaysInMonth(SysDate.Year, SysDate.Month)
        MyDate1 = "01/" & SysDate.Month & "/" & SysDate.Year
        MyDate2 = DayCount.ToString() & "/" & SysDate.Month & "/" & SysDate.Year

        DoQuery("CurYear=" & SysDate.Year.ToString() & " AND BranchNo=" & MyDll.BranchNumber.ToString() & " AND CurDateTime between to_date('" & MyDate1 & "','dd/mm/yyyy') AND to_date('" & MyDate2 & "','dd/mm/yyyy')")
    End Sub
    Private Sub BtnClose_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)

    End Sub

    Private Sub BtnClose_Click_1(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnClose.Click
        Me.Close()
    End Sub

    Private Sub BtnPreQuery_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnPreQuery.Click
        NewQuery()
    End Sub

    Private Sub NewQuery()
        BtnPreQuery.Visible = False
        BtnDoQuery.Visible = True
        Btn_cancelFilter.Visible = True
        TabControl2.SelectedTab = TabItemsQuery
    End Sub
    Private Sub DoQuery(Optional ByVal MyFilter As String = "", Optional ByVal OrderBy As String = "StoreNo,POSNO,RECEIPTno,CurDateTime")
        Dim Msg As New StringBuilder()
        BtnPreQuery.Visible = True
        BtnDoQuery.Visible = False
        Btn_cancelFilter.Visible = False
        'Msg = Msg.Append("SELECT IN_POSRECEIPT.RECEIPTTYPE,IN_RECEIPTTYPE.CODEDESC, IN_POSRECEIPT.ISTRANS, IN_POSRECEIPT.CURYEAR, IN_POSRECEIPT.BRANCHNO , SYS_BRANCH.Bra_Descr, IN_POSRECEIPT.STORENO , Store_BRANCH.Bra_Descr Store_Descr, IN_POSRECEIPT.POSNO, IN_POSRECEIPT.CASHIERNO, IN_POSRECEIPT.CASHIERNAME, IN_POSRECEIPT.RECEIPTNO, IN_POSRECEIPT.CURDATETIME, IN_POSRECEIPT.NETVALUE, IN_POSRECEIPT.TOTALQTY, IN_POSRECEIPT.POS_STATUS, IN_POSRECEIPT.POS_PRINTED , Sys_VCHSTATUS.SVS_Descr FROM IN_POSRECEIPT, IN_RECEIPTTYPE, SYS_BRANCH,SYS_BRANCH Store_BRANCH,Sys_VCHSTATUS Where IN_POSRECEIPT.RECEIPTTYPE = IN_RECEIPTTYPE.CODE0 AND IN_POSRECEIPT.BRANCHNO = SYS_BRANCH.BRA_NUMBER AND IN_POSRECEIPT.STORENO = Store_BRANCH.BRA_CODE AND SYS_BRANCH.Bra_Level=1 AND IN_POSRECEIPT.POS_Status=Sys_VCHSTATUS.SVS_Number")
        Msg = Msg.Append("SELECT IN_POSRECEIPT.*,IN_RECEIPTTYPE.CODEDESC, SYS_BRANCH.Bra_Descr,  Store_BRANCH.Bra_Descr Store_Descr,  Sys_VCHSTATUS.SVS_Descr FROM IN_POSRECEIPT, IN_RECEIPTTYPE, SYS_BRANCH,SYS_BRANCH Store_BRANCH,Sys_VCHSTATUS Where IN_POSRECEIPT.RECEIPTTYPE = IN_RECEIPTTYPE.CODE0 AND IN_POSRECEIPT.BRANCHNO = SYS_BRANCH.BRA_NUMBER AND IN_POSRECEIPT.STORENO = Store_BRANCH.BRA_CODE AND SYS_BRANCH.Bra_Level=1 AND IN_POSRECEIPT.POS_Status=Sys_VCHSTATUS.SVS_Number")
        If MyFilter <> "" Then
            Msg = Msg.Append(" AND " & MyFilter)
        End If
        If OrderBy = "" Then
            Msg = Msg.Append(" Order By " & OrderBy)
        End If
        TblHead = MyDll.GetDataInventory(MyDll.UserName,Msg.ToString(), "IN_POSRECEIPT")

        DV1.DataSource = TblHead
        SetColumnVisible()
        TabControl2.SelectedTab = TabItemsList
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

    Private Sub BtnDoQuery_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnDoQuery.Click
        Dim Msg As New StringBuilder()
        Dim MsgTemp As String
        Dim XX As ListViewItem
        Dim TmpDateTime As DateTime

        Msg = Msg.Append(" 2=2 ")

        If ChckDate.Checked = True Then

            If TxtCurDateTime2.Value < TxtCurDateTime1.Value Then
                TmpDateTime = TxtCurDateTime2.Value
                TxtCurDateTime2.Value = TxtCurDateTime1.Value
                TxtCurDateTime1.Value = TmpDateTime
            End If

            If (IsDate(TxtCurDateTime1.Value) = True) And (IsDate(TxtCurDateTime2.Value) = True) Then
                'Msg = Msg.Append(" AND to_date(CurDateTime,'dd/mm/yyyy') between  To_date('" & Format(CDate(TxtCurDateTime1.Value), "dd/MM/yyyy") & "','dd/mm/yyyy') AND To_date('" & Format(CDate(TxtCurDateTime2.Value), "dd/MM/yyyy") & "','dd/mm/yyyy')")
                Msg = Msg.Append(" AND CurDateTime between  To_date('" & Format(CDate(TxtCurDateTime1.Value), "dd/MM/yyyy") & " 00:00:00','dd/MM/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(TxtCurDateTime2.Value), "dd/MM/yyyy") & " 23:59:59','dd/MM/yyyy HH24:mi:ss')")
            ElseIf (IsDate(TxtCurDateTime1.Value) = True) Then
                Msg = Msg.Append(" AND CurDateTime between  To_date('" & Format(CDate(TxtCurDateTime1.Value), "dd/MM/yyyy") & " 00:00:00','dd/MM/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(TxtCurDateTime1.Value), "dd/MM/yyyy") & " 23:59:59','dd/MM/yyyy HH24:mi:ss')")
            ElseIf (IsDate(TxtCurDateTime2.Value) = True) Then
                Msg = Msg.Append(" AND CurDateTime between  To_date('" & Format(CDate(TxtCurDateTime2.Value), "dd/MM/yyyy") & " 00:00:00','dd/MM/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(TxtCurDateTime2.Value), "dd/MM/yyyy") & " 23:59:59','dd/MM/yyyy HH24:mi:ss')")
            End If

        End If


        MsgTemp = ""
        For I As Integer = 1 To LvReceiptType.Items.Count - 1
            XX = LvReceiptType.Items(I)
            If XX.Checked = True Then
                If MsgTemp = "" Then
                    MsgTemp = XX.Tag
                Else
                    MsgTemp = MsgTemp & "," & XX.Tag & ""
                End If
            End If
        Next

        If MsgTemp <> "" Then
            Msg = Msg.Append(" AND receiptType in(" & MsgTemp & ")")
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
            Msg = Msg.Append(" AND CASHIERno in(" & MsgTemp & ")")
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
            Msg = Msg.Append(" AND POSNO in(" & MsgTemp & ")")
        End If

        MsgTemp = ""
        For I As Integer = 1 To LvSections.Items.Count - 1
            XX = LvSections.Items(I)
            If XX.Checked = True Then

                If MsgTemp = "" Then
                    MsgTemp = "'" & XX.Tag & "'"
                Else
                    MsgTemp = MsgTemp & ",'" & XX.Tag & "'"
                End If
            End If
        Next

        If MsgTemp <> "" Then
            Msg = Msg.Append(" AND StoreNo in(" & MsgTemp & ")")
        End If

        MsgTemp = ""
        If (TxtReceiptNo1.Text <> "") And (TxtReceiptNo2.Text <> "") Then
            'Msg = Msg.Append(" AND RECEIPTno Between " & TxtReceiptNo1.Text & " AND " & TxtReceiptNo2.Text)
            Msg = Msg.Append(" AND (RECEIPTno Between " & TxtReceiptNo1.Text & " AND " & TxtReceiptNo2.Text & ")")

        ElseIf (TxtReceiptNo1.Text <> "") Then
            'Msg = Msg.Append(" AND RECEIPTno=" & TxtReceiptNo1.Text)
            Msg = Msg.Append(" AND (RECEIPTno=" & TxtReceiptNo1.Text & " AND RECEIPTNO_TRMPTRANS = " & TxtReceiptNo1.Text & ")")

        ElseIf (TxtReceiptNo2.Text <> "") Then
            'Msg = Msg.Append(" AND RECEIPTno=" & TxtReceiptNo2.Text)
            Msg = Msg.Append(" AND (RECEIPTno=" & TxtReceiptNo2.Text & " AND RECEIPTNO_TRMPTRANS = " & TxtReceiptNo2.Text & ")")

        End If
        'Txt_netValue
        If (Txt_netValue1.Text <> "") And (Txt_netValue2.Text <> "") Then
            Msg = Msg.Append(" AND netValue Between " & Txt_netValue1.Text & " AND " & Txt_netValue2.Text)
        ElseIf (Txt_netValue1.Text <> "") Then
            Msg = Msg.Append(" AND netValue=" & Txt_netValue1.Text)
        ElseIf (Txt_netValue2.Text <> "") Then
            Msg = Msg.Append(" AND netValue=" & Txt_netValue2.Text)
        End If

        If (Txt_itemno.Text <> "") Then
            'Msg = Msg.Append(" AND " & Txt_itemno.Tag & "='" & Txt_itemno.Text & "'")
            Msg = Msg.Append(" AND (IN_POSRECEIPT.CURYear,IN_POSRECEIPT.BranchNo,IN_POSRECEIPT.POSNO,IN_POSRECEIPT.RECEIPTno) in (Select B.CURYear,B.BranchNo,B.POSNO,B.RECEIPTno From IN_POSRECEIPTDTL B Where B.CURYear=IN_POSRECEIPT.CURYear AND B.BranchNo=IN_POSRECEIPT.BranchNo AND B.POSNO=IN_POSRECEIPT.POSNO AND B.RECEIPTno=IN_POSRECEIPT.RECEIPTno AND B.itemno='" & Txt_itemno.Text & "')")
        End If
        '
        If (Txt_BarCode.Text <> "") Then
            Msg = Msg.Append(" AND (IN_POSRECEIPT.CURYear,IN_POSRECEIPT.BranchNo,IN_POSRECEIPT.POSNO,IN_POSRECEIPT.RECEIPTno) in (Select B.CURYear,B.BranchNo,B.POSNO,B.RECEIPTno From IN_POSRECEIPTDTL B Where B.CURYear=IN_POSRECEIPT.CURYear AND B.BranchNo=IN_POSRECEIPT.BranchNo AND B.POSNO=IN_POSRECEIPT.POSNO AND B.RECEIPTno=IN_POSRECEIPT.RECEIPTno AND B.BarCode='" & Txt_BarCode.Text & "')")
        End If

        MsgTemp = ""

        If CheckNew.Checked = True Then
            If MsgTemp = "" Then
                MsgTemp = "" & CheckNew.Tag & ""
            Else
                MsgTemp = MsgTemp & "," & CheckNew.Tag & ""
            End If
        End If
        If CheckUpdate.Checked = True Then
            If MsgTemp = "" Then
                MsgTemp = "" & CheckUpdate.Tag & ""
            Else
                MsgTemp = MsgTemp & "," & CheckUpdate.Tag & ""
            End If
        End If
        If CheckCancel.Checked = True Then
            If MsgTemp = "" Then
                MsgTemp = "" & CheckCancel.Tag & ""
            Else
                MsgTemp = MsgTemp & "," & CheckCancel.Tag & ""
            End If
        End If
        If MsgTemp <> "" Then
            Msg = Msg.Append(" AND POS_Status in(" & MsgTemp & ")")
        End If
        MsgTemp = ""

        If ChkHaveVisa.Checked = True Then
            Msg = Msg.Append(" AND PAYVALUEVISA <> 0 ")
        End If

        If ChkHaveCoupon.Checked = True Then
            Msg = Msg.Append(" AND PAYVALUECHECKNUMBER = 99")
        End If

        If ChkHaveDiscount.Checked = True Then
            Msg = Msg.Append(" AND DISCOUNTVALUE <> 0 ")
        End If

        MsgTemp = ""
        If ChkNormalSlip.Checked = True Then
            Msg = Msg.Append(" AND CUSTTYPE = 1 ")
        End If
        If ChkTalbatSlip.Checked = True Then
            Msg = Msg.Append(" AND CUSTTYPE = 2 ")
        End If
        If ChkDeptSlip.Checked = True Then
            Msg = Msg.Append(" AND CUSTTYPE = 3 ")
        End If

        DoQuery(Msg.ToString())
    End Sub

    Private Sub DV1_RowEnter(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewCellEventArgs) Handles DV1.RowEnter
        BtnDelete.Enabled = ((DV1.Item("POS_STATUS", e.RowIndex).Value = 0) And (DV1.Item("receiptType", e.RowIndex).Value = 1))
        BtnCopyInvoice.Enabled = (DV1.Item("receiptType", e.RowIndex).Value = 1)
        'BtnCancel.Enabled = (Not ((DV1.Item("POS_STATUS", e.RowIndex).Value = 3) Or (DV1.Item("POS_STATUS", e.RowIndex).Value = 4)) And (DV1.Item("receiptType", e.RowIndex).Value = 1))
        Btn_Transfer.Enabled = (((DV1.Item("POS_STATUS", e.RowIndex).Value = 0)) And (DV1.Item("receiptType", e.RowIndex).Value = 1))
    End Sub

    Private Sub BtnCopyInvoice_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnCopyInvoice.Click
        Dim Dr As DataGridViewRow

        'With IN_FrmPOSRECEIPT
        '    Dr = DV1.CurrentRow
        '    .MdiParent = Me.MdiParent
        '    .CopyInvoice(Dr.Cells("BranchNO").Value, Dr.Cells("CurYear").Value, Dr.Cells("POSNO").Value, Dr.Cells("ReceiptNo").Value)
        '    .Show()
        '    MDIForm.WindowState = FormWindowState.Normal
        '    MDIForm.WindowState = FormWindowState.Maximized
        '    Me.Hide()
        'End With
    End Sub

    Private Sub BtnAdd_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnAdd.Click
        'With IN_FrmPOSRECEIPT
        '    .MdiParent = Me.MdiParent
        '    .NewInvoice()
        '    .Show()
        '    .BackToListSale = True
        '    MDIForm.WindowState = FormWindowState.Normal
        '    MDIForm.WindowState = FormWindowState.Maximized
        '    Me.Hide()
        'End With
    End Sub

    Private Sub BtnForm_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnForm.Click
        ShowDetails()
    End Sub

    Private Sub ShowDetails()
        Dim MyInvoiceCur As New Inventory.Sales
        Dim Dr As DataGridViewRow
        Dim TmpDt As DataTable
        If DV1.SelectedRows Is Nothing Then Exit Sub
        If DV1.SelectedRows.Count = 0 Then Exit Sub
        If DV1.SelectedRows(0).Selected = False Then Exit Sub

        Dr = DV1.CurrentRow
        Dim RR As DataRow
        RR = MyInvoiceCur.SelectHeader("", " CURYear=" & Dr.Cells("CURYear").Value.ToString() & " AND BranchNo=" & Dr.Cells("BranchNo").Value.ToString() & " AND StoreNo='" & Dr.Cells("StoreNo").Value & "' AND POSNO=" & Dr.Cells("POSNO").Value & " AND RECEIPTno=" & Dr.Cells("RECEIPTno").Value).Rows(0)
        GetInvoice(RR)
        ShowDiscountInfoe(RR)
    End Sub
    Private Sub ShowDiscountInfoe(ByVal RR As DataRow)
        Dim str As String
        Try
            str = "SELECT Distinct H.NAT_NO,H.FULL_NAME,D.PHONE FROM MARKETSPOS.MEPS_MASTER H inner join MARKETSPOS.MEPS_DETAILS D on D.ID = H.ID and D.NAT_NO = H.NAT_NO  " _
                & " Where H.NAT_NO = '" & RR.Item("NATIONAL_ID") & "' "

            Ash.OpenConn()
            DiscountInfo.DataSource = Ash.GetOledDt(str, "T")
            Ash.CloseConn()
        Catch ex As Exception
        End Try
    End Sub
    Public Sub GetInvoice(ByVal RR As DataRow)
        DV1.AutoGenerateColumns = False
        DV2.AutoGenerateColumns = False
        MyInvoice = New Inventory.Sales()
        GetColumnVisible()
        MyInvoice.SelectHeader("", "1=2")
        MyInvoice.InvoiceDetails("2=1", "")
        MyInvoice.TblHeader.Rows.Clear()
        MyInvoice.TblDetails.Rows.Clear()

        Dim Rec As DataRow = MyInvoice.TblHeader.NewRow()
        Dim Col As String

        For J As Int16 = 0 To MyInvoice.TblHeader.Columns.Count - 1
            Col = MyInvoice.TblHeader.Columns(J).ColumnName
            If RR.Table.Columns.Contains(Col) = True Then
                Rec(Col) = RR(Col)
            End If
        Next
        DV1.AutoGenerateColumns = False
        MyInvoice.TblHeader.Rows.Add(Rec)
        MyInvoice.TblHeader.AcceptChanges()
        MyInvoice.InvoiceDetails("", "")

        DV2.DataSource = MyInvoice.TblDetails



        DV2.CurrentCell = DV2.Item("itemno", DV2.NewRowIndex)
        DV2.Focus()
        SetColumnVisible()
        'CalcDV()
        If (Rec("POS_STATUS") = 0) Then
            CheckFormSecurity()
        End If
    End Sub
    Private Sub DV1_DoubleClick(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles DV1.DoubleClick
        ShowDetails()
    End Sub


    Private Sub CheckAllCMBS(ByVal Cmb As ComboBox)
        If Cmb.SelectedIndex = 0 Then
            If Cmb.Items.Count > 2 Then
                Cmb.Items.RemoveAt(Cmb.Items.Count - 1)
                'CmbSortBranch.
                'CmbSortCashier.
                'CmbSortReceiptNo.
                'CmbSortReceiptType.
                'CmbSortPOS.
                'CmbSortCurDateTime.
            End If
        End If
    End Sub

    Private Sub LvReceiptType_ItemChecked(ByVal sender As System.Object, ByVal e As System.Windows.Forms.ItemCheckedEventArgs) Handles LvReceiptType.ItemChecked
        If (e.Item.Index = 0) Then
            For i As Int32 = 1 To LvReceiptType.Items.Count - 1
                LvReceiptType.Items(i).Checked = e.Item.Checked
            Next
        End If
    End Sub
    Private Sub LvCasheir_ItemChecked(ByVal sender As Object, ByVal e As System.Windows.Forms.ItemCheckedEventArgs) Handles LvCasheir.ItemChecked
        If (e.Item.Index = 0) Then
            For i As Int32 = 1 To LvCasheir.Items.Count - 1
                LvCasheir.Items(i).Checked = e.Item.Checked
            Next
        End If
    End Sub

    Private Sub LvPOSNo_ItemChecked(ByVal sender As System.Object, ByVal e As System.Windows.Forms.ItemCheckedEventArgs) Handles LvPOSNo.ItemChecked
        If (e.Item.Index = 0) Then
            For i As Int32 = 1 To LvPOSNo.Items.Count - 1
                LvPOSNo.Items(i).Checked = e.Item.Checked
            Next
        End If
    End Sub

    Private Sub LvSections_ItemChecked(ByVal sender As System.Object, ByVal e As System.Windows.Forms.ItemCheckedEventArgs) Handles LvSections.ItemChecked
        If (e.Item.Index = 0) Then
            For i As Int32 = 1 To LvSections.Items.Count - 1
                LvSections.Items(i).Checked = e.Item.Checked
            Next
        End If
    End Sub

    Private Sub TxtReceiptNo1_KeyPress(ByVal sender As Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles TxtReceiptNo1.KeyPress
        e.Handled = MyDll.CodeOnly(e.KeyChar, TxtReceiptNo1)
    End Sub
    Private Sub TxtReceiptNo2_KeyPress(ByVal sender As Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles TxtReceiptNo2.KeyPress
        e.Handled = MyDll.CodeOnly(e.KeyChar, TxtReceiptNo2)
    End Sub
    Private Sub Txt_netValue1_KeyPress(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles Txt_netValue1.KeyPress
        e.Handled = MyDll.CodeOnly(e.KeyChar, Txt_netValue1)
    End Sub

    Private Sub Txt_netValue2_KeyPress(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles Txt_netValue2.KeyPress
        e.Handled = MyDll.CodeOnly(e.KeyChar, Txt_netValue2)
    End Sub
    Private Sub BtnPrint_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnPrint.Click
        _PrintBtn = 1
        Ash._TmpCustmerName = ""
        PrintInvoice()
    End Sub
    Private Sub BtnPrintVatInvoice_Click(sender As Object, e As EventArgs) Handles BtnPrintVatInvoice.Click
        Dim frm As New IN_FrmDefineCustomer()
        If frm.ShowDialog() = DialogResult.OK Then
            Ash._TmpCustmerName = frm.CustomerName
            _PrintBtn = 2
            PrintInvoice()
        Else
            Ash._TmpCustmerName = ""
        End If
    End Sub
    Private Function SumTaxBytype(ByVal mainDt As DataTable) As DataTable
        Dim dtTaxSummary As New DataTable()
        Dim taxDict As New Dictionary(Of Decimal, Tuple(Of Decimal, Decimal))()
        Try
            dtTaxSummary.Columns.Add("TaxType", GetType(Decimal))
            dtTaxSummary.Columns.Add("TotalTaxSum", GetType(Decimal))
            dtTaxSummary.Columns.Add("Total_Price", GetType(Decimal))
            For Each row As DataRow In mainDt.Rows
                Dim taxRate As Decimal = Convert.ToDecimal(row("TaxType"))
                Dim taxAmount As Decimal = Convert.ToDecimal(row("TotalTaxSum"))
                Dim saleAmount As Decimal = Convert.ToDecimal(row("Total_Price"))
                If taxDict.ContainsKey(taxRate) Then
                    Dim current = taxDict(taxRate)
                    taxDict(taxRate) = New Tuple(Of Decimal, Decimal)(current.Item1 + taxAmount, current.Item2 + saleAmount)
                Else
                    taxDict.Add(taxRate, New Tuple(Of Decimal, Decimal)(taxAmount, saleAmount))
                End If
            Next
            For Each kvp As KeyValuePair(Of Decimal, Tuple(Of Decimal, Decimal)) In taxDict
                dtTaxSummary.Rows.Add(kvp.Key, kvp.Value.Item1, kvp.Value.Item2)
            Next
            Return dtTaxSummary
        Catch ex As Exception
            MessageBox.Show(ex.Message)
            Return Nothing
        End Try
    End Function

    Private Function PrintInvoice() As Boolean
        Dim MySys As New SystemInfo.Branches()
        Dim MyInvoiceCur As New Inventory.Sales
        Dim TblSys As DataTable
        Dim Tbl, TblDtl, VisaDtlDt As DataTable 'New DataSet
        Dim RepDS As New GlobalDS
        Dim Dr As DataGridViewRow
        Dim RR, RRHeader As DataRow
        rep = New Receipt1Copy
        Dim Str, Str1 As String
        RepDS.CaseSensitive = False
        Dr = DV1.CurrentRow
        If DV1.CurrentRow Is Nothing Then
            ShowMsg("«·—Ã«¡ «Œ Ì«— ”ÿ— «·›« Ê—… «· Ì  —€» ›Ì ÿ»«⁄ Â«", 0, MessageBoxButtons.OK)
            Exit Function
        End If
        'Dim RepDs1 As New DataSet
        Tbl = MyInvoiceCur.SelectHeader("", " CURYear=" & Dr.Cells("CURYear").Value.ToString() & " And BranchNo=" & Dr.Cells("BranchNo").Value.ToString() & " And StoreNo='" & Dr.Cells("StoreNo").Value & "' AND POSNO=" & Dr.Cells("POSNO").Value & " AND RECEIPTno=" & Dr.Cells("RECEIPTno").Value)
        RR = Tbl.Rows(0)
        If RR("BranchNo") = 507 Then ' for Aqaba Market VAT  
            Str = "SELECT A.*,A.TOTAL_PRICE,
            COALESCE(CASE WHEN B.ITEM_PRICE_TYPE IN (8) THEN (B.ITEM_SALE_TAX/100) ELSE 0 END, 0) AS TaxType,
            COALESCE(CASE WHEN B.ITEM_PRICE_TYPE IN (8) THEN (A.TOTAL_PRICE * B.ITEM_SALE_TAX)/100 ELSE 0 END, 0) AS TotalTaxSum
            FROM IN_POSRECEIPTDTL A LEFT JOIN COMMDIV.ITEM_PRICE@CommDiv B  ON B.ITEM_CODE = A.ITEMNO AND B.ITEM_PRICE_TYPE IN (8)
            WHERE A.BranchNo = " & RR("BranchNo") & "  AND A.POSNO = " & RR("POSNO") & "  AND A.CURYear = " & RR("CURYear") & " AND A.RECEIPTno = " & RR("RECEIPTno")
        Else
            Str = "SELECT A.*,A.TOTAL_PRICE,
            COALESCE(CASE WHEN B.ITEM_PRICE_TYPE NOT IN (3,4,8) THEN (B.ITEM_SALE_TAX/100) ELSE 0 END, 0) AS TaxType,
            COALESCE(CASE WHEN B.ITEM_PRICE_TYPE NOT IN (3,4,8) THEN (A.TOTAL_PRICE * B.ITEM_SALE_TAX)/100 ELSE 0 END, 0) AS TotalTaxSum
            FROM IN_POSRECEIPTDTL A LEFT JOIN COMMDIV.ITEM_PRICE@CommDiv B  ON B.ITEM_CODE = A.ITEMNO AND B.ITEM_PRICE_TYPE NOT IN (3,4,8)
            WHERE A.BranchNo = " & RR("BranchNo") & "  AND A.POSNO = " & RR("POSNO") & "  AND A.CURYear = " & RR("CURYear") & " AND A.RECEIPTno = " & RR("RECEIPTno")
        End If
        TblDtl = MyDll.GetDataInventory(MyDll.UserName, Str, "IN_POSRECEIPTDTL")
        If _PrintBtn = 2 Then
            VisaDtlDt = SumTaxBytype(TblDtl)
            VisaDtlDt.TableName = "TaxDetails"
        End If
        Dim RepDs1 As New DataSet()
        RepDs1.Tables.Add(Tbl.Copy)
        RepDs1.Tables.Add(TblDtl.Copy)
        If _PrintBtn = 2 Then
            RepDs1.Tables.Add(VisaDtlDt.Copy)
            Dim subRpt As CrystalDecisions.CrystalReports.Engine.ReportDocument = rep.Subreports("CrRepTaxDetails.rpt")
            subRpt.SetDataSource(VisaDtlDt)
        End If
        rep.SetDataSource(RepDs1)

        'If _PrintBtn = 2 Then
        '    Dim subRpt As CrystalDecisions.CrystalReports.Engine.ReportDocument = rep.Subreports("CrRepTaxDetails.rpt")
        '    subRpt.SetDataSource(VisaDtlDt)
        'End If

        Dim MyFilter As String = "Bra_Level=1 And Bra_Number = " & MyDll.BranchNumber.ToString() & " "
        TblSys = MySys.SelectBranch(MyFilter)

        If _PrintBtn = 2 Then
            If RR("CLIENT_NAME").ToString().Length <> 0 Then
                If ShowMsg("ÌÊÃœ «”„ „Œ“‰ „”»ﬁ« ⁄·Ï «·›« Ê—…° Â·  —€» » ⁄œÌ· «·«”„ø", 0, MessageBoxButtons.YesNo) = Windows.Forms.DialogResult.Yes Then
                    _UpdateCustomerName = True
                Else
                    _UpdateCustomerName = False
                    _CustomerFound = 1
                    Ash._TmpCustmerName = RR("CLIENT_NAME").ToString()
                End If
            End If
            Dim totalTaxSum As Decimal = Convert.ToDecimal(VisaDtlDt.Compute("SUM(TotalTaxSum)", ""))
            rep.SetParameterValue("ShowSubreport", True)
            rep.SetParameterValue("CustomerName", Ash._TmpCustmerName)
            rep.SetParameterValue("TaxTotal", totalTaxSum)
        ElseIf _PrintBtn = 1 Then
            rep.SetParameterValue("ShowSubreport", False)
            rep.SetParameterValue("CustomerName", Ash._TmpCustmerName)
            rep.SetParameterValue("TaxTotal", 0)
        End If
        rep.SetParameterValue("str1", TblSys.Rows(0)("BRA_FAX").ToString())
        rep.SetParameterValue("storename", TblSys.Rows(0)("Bra_Descr"))
        rep.SetParameterValue("Telno", TblSys.Rows(0)("Bra_Tel").ToString())
        rep.SetParameterValue("VisaDescr", RR("PAYVISATYPE").ToString())
        rep.SetParameterValue("WalletDescr", RR("PAYWALLETTYPE").ToString())
        rep.SetParameterValue("ReceiveableName", RR("PAYRECEIVABLETYPE").ToString())

        Dim SlipBarCode As String = " * " & CInt(RR("POSNO")).ToString("D2") & "^-" & CInt(Format(RR("CurDateTime"), "ddMMyyyy")).ToString("D8") & "^-" & CInt(RR("RECEIPTno")).ToString("D5") & "^-" & CInt(1).ToString("D1") & "*"
        rep.SetParameterValue("SlipCode", SlipBarCode)
        '*********************************************************************************
        Dim CustTypeStr As String
        If RR("CUSTCODE") Is DBNull.Value OrElse RR("CUSTCODE").ToString() = "0" Then
            CustTypeStr = ""
        Else
            Ash.OpenLocalConn()
            CustTypeStr = Ash.GetDescrInventory("Select VISADECR From ORION.SYS_VISATYPE Where VISACODE = " & RR("CUSTCODE").ToString() & " ")
            Ash.CloseConn()
        End If
        If CustTypeStr.Length <> 0 Then
            rep.SetParameterValue("CustType", CustTypeStr)
            rep.SetParameterValue("CustRef", RR("CUSTREF").ToString())
        Else
            rep.SetParameterValue("CustType", "")
            rep.SetParameterValue("CustRef", RR("CUSTREF").ToString())
        End If
        Dim TmpQRImage As String = ""
        TmpQRImage = QRCodeFile(SlipBarCode)
        rep.SetParameterValue("QRImagePath", TmpQRImage)
        rep.SetParameterValue("SpecialOffers", "")
        '*********************************************************************************
        Try
            Frm_Report.CrV.ReportSource = rep
            Frm_Report.Show()
            'rep.PrintToPrinter(1, False, 1, 0)
            'MyInvoiceCur.PrintInvoice()
            If _PrintBtn = 2 AndAlso _CustomerFound = 0 OrElse _UpdateCustomerName = True Then
                Dim UpStr As String
                _UpdateCustomerName = False
                UpStr = " Update ORION.IN_POSRECEIPT Set CLIENT_NAME = '" & Ash._TmpCustmerName & "'
                    Where BranchNo=" & RR("BranchNo") & " And POSNO=" & RR("POSNO") & " And CURYear=" & RR("CURYear") & " And RECEIPTno=" & RR("RECEIPTno") & " "
                Ash.OpenLocalConn()
                Ash.Do_SQL_Trans_One(UpStr)
                Ash.CloseConn()
            Else
                _CustomerFound = 0
            End If
            Ash._TmpCustmerName = ""
            Return True
        Catch ex As Exception
            ShowMsg(" √ﬂœ „‰ «·ÿ«»⁄…", 0)
            Return False
        End Try
    End Function
    Public Function QRCodeFile(ByVal QrPlainText) As String
        Try
            Dim text As String = QrPlainText
            Dim qrGenerator As New QRCodeGenerator()
            Dim qrCodeData As QRCodeData = qrGenerator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q)
            Dim qrCode As New QRCode(qrCodeData)
            Dim qrCodeImage As Image = qrCode.GetGraphic(10) ' Adjust the size as needed
            Dim tempFilePath As String = Path.GetTempFileName() 'My.Application.Info.DirectoryPath & "\X.png"
            qrCodeImage.Save(tempFilePath, System.Drawing.Imaging.ImageFormat.Png)
            Return tempFilePath
        Catch ex As Exception
        End Try
    End Function
    Private Sub BtnCancel_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnCancel.Click
        Dim MyInvoiceCur As New Inventory.Sales
        Dim Dr As DataGridViewRow
        Dr = DV1.CurrentRow
        If Dr.Cells("POS_STATUS").Value = 0 Then
            If ShowMsg("Â· √‰  „ √ﬂœ „‰ ≈·€«¡ «·›« Ê—…ø", 0, MessageBoxButtons.YesNo) = Windows.Forms.DialogResult.Yes Then
                MyInvoiceCur.SelectHeader("", " CURYear=" & Dr.Cells("CURYear").Value.ToString() & " And BranchNo=" & Dr.Cells("BranchNo").Value.ToString() & " And StoreNo='" & Dr.Cells("StoreNo").Value & "' AND POSNO=" & Dr.Cells("POSNO").Value & " AND RECEIPTno=" & Dr.Cells("RECEIPTno").Value)
                MyInvoiceCur.InvoiceDetails()

                If MyInvoiceCur.ReverseData() = False Then
                    ShowMsg("ÕœÀ Œÿ√ ›Ì  —ÕÌ· «·»Ì«‰« .", 0, MessageBoxButtons.OK)
                Else
                    Dr.Cells("SVS_Descr").Value = "«·€«¡"
                    Dr.Cells("POS_STATUS").Value = "3"
                    BtnCancel.Enabled = False
                End If
            End If
        ElseIf Dr.Cells("POS_STATUS").Value = 2 Then

            If ShowMsg("Â· √‰  „ √ﬂœ „‰ ≈·€«¡ «·›« Ê—…ø", 0, MessageBoxButtons.YesNo) = Windows.Forms.DialogResult.Yes Then
                MyInvoiceCur.SelectHeader("", " CURYear=" & Dr.Cells("CURYear").Value.ToString() & " AND BranchNo=" & Dr.Cells("BranchNo").Value.ToString() & " AND StoreNo='" & Dr.Cells("StoreNo").Value & "' AND POSNO=" & Dr.Cells("POSNO").Value & " AND RECEIPTno=" & Dr.Cells("RECEIPTno").Value)
                MyInvoiceCur.InvoiceDetails()

                If MyInvoiceCur.ReverseData() = False Then
                    ShowMsg("ÕœÀ Œÿ√ ›Ì  —ÕÌ· «·»Ì«‰« .", 0, MessageBoxButtons.OK)
                Else
                    Dr.Cells("SVS_Descr").Value = "«·€«¡"
                    Dr.Cells("POS_STATUS").Value = "3"
                    BtnCancel.Enabled = False
                End If
            End If
        End If
    End Sub

    Private Sub Txt_netValue1_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Txt_netValue1.TextChanged

    End Sub

    Private Sub BtnDelete_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnDelete.Click

    End Sub

    Private Sub Btn_Transfer_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Btn_Transfer.Click
        Dim MyInvoiceCur As New Inventory.Sales
        Dim Dr As DataGridViewRow
        Dr = DV1.CurrentRow

        If Dr.Cells("POS_STATUS").Value = 0 Then
            If ShowMsg("Â· √‰  „ √ﬂœ „‰  —ÕÌ· «·›« Ê—…ø", 0, MessageBoxButtons.YesNo) = Windows.Forms.DialogResult.Yes Then
                MyInvoiceCur.SelectHeader("", " CURYear=" & Dr.Cells("CURYear").Value.ToString() & " AND BranchNo=" & Dr.Cells("BranchNo").Value.ToString() & " AND StoreNo='" & Dr.Cells("StoreNo").Value & "' AND POSNO=" & Dr.Cells("POSNO").Value & " AND RECEIPTno=" & Dr.Cells("RECEIPTno").Value)
                MyInvoiceCur.InvoiceDetails()

                If MyInvoiceCur.TransferData() = False Then
                    ShowMsg("ÕœÀ Œÿ√ ›Ì  —ÕÌ· «·»Ì«‰« .", 0, MessageBoxButtons.OK)
                Else
                    Dr.Cells("SVS_Descr").Value = " ÕœÌÀ"
                    Dr.Cells("POS_STATUS").Value = "1"
                    Btn_Transfer.Enabled = False
                End If
            End If
        End If
    End Sub

    Private Sub ChckDate_CheckedChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles ChckDate.CheckedChanged
        TxtCurDateTime1.Enabled = ChckDate.Checked
        TxtCurDateTime2.Enabled = ChckDate.Checked
    End Sub


    Private Sub Btn_cancelFilter_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Btn_cancelFilter.Click
        LvPOSNo.Items(0).Checked = False
        LvSections.Items(0).Checked = False
        LvCasheir.Items(0).Checked = False
        LvReceiptType.Items(0).Checked = False
        ChckDate.Checked = False
        CheckNew.Checked = False
        CheckUpdate.Checked = False
        CheckCancel.Checked = False
        TxtReceiptNo1.Text = ""
        TxtReceiptNo2.Text = ""
        Txt_netValue1.Text = ""
        Txt_netValue2.Text = ""
        Txt_itemno.Text = ""
        Txt_BarCode.Text = ""
    End Sub

    Private Sub IN_FrmPOSReceiptList_KeyDown(sender As Object, e As KeyEventArgs) Handles Me.KeyDown
        If e.KeyCode = Keys.F12 Then
            BtnCancel.Visible = True
        End If

    End Sub

    Private Sub ExpToExcel_Click(sender As Object, e As EventArgs) Handles ExpToExcel.Click
        Try
            Dim FILE_NAME As String
            Dim dataTable As DataTable = TryCast(DV1.DataSource, DataTable)
            Dim BranchNo As String = DV1.SelectedRows(0).Cells("BranchNo").Value.ToString()

            Dim folderPath As String = "D:\ExportSalesInvoice"
            If Not Directory.Exists(folderPath) Then
                Directory.CreateDirectory(folderPath)
            End If

            FILE_NAME = "Slip-" + BranchNo + Format(Date.Now, "dd-MM-yyyy") + ".xlsx"
            Ash.ExportToExcel(dataTable, folderPath, FILE_NAME)

            Dim StartDate As Date = DateAdd(DateInterval.Day, -1, Date.Now)
            Dim EndDate As Date = Date.Now
            Ash.End_Excel_App(StartDate, EndDate)
            MessageBox.Show(" „ «·≈‰ Â«¡ „‰  ’œÌ— «·„·›")
            Process.Start(folderPath)
        Catch ex As Exception

        End Try
    End Sub
End Class