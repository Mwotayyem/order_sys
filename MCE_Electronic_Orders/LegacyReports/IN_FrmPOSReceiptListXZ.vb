Imports System.Text
Imports MCEPOS.Inventory
Public Class IN_FrmPOSReceiptListXZ
    Public TblHead As DataTable
    Dim MYColumn(10, 2) As String
    Dim TblSequence As DataTable
    Dim MyVal As Boolean
    Dim rep As New Receipt2Copy
    Dim Ash As New MceCls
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

    Private Sub IN_FrmPOSReceiptListXZ_Deactivate(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Deactivate
        CheckFormSecurity()
    End Sub
    Private Sub CheckFormSecurity()
        CMD.CMDQuery = CheckSecurity("1.2.4.5.1")
        BtnPreQuery.Enabled = CMD.CMDQuery

        CMD.CMDPrint = CheckSecurity("1.2.4.5.2")
        BtnPrint.Enabled = CMD.CMDPrint

        CMD.CMDDelete = CheckSecurity("1.2.4.5.3")
        BtnDelete.Enabled = CMD.CMDDelete

    End Sub
    Private Sub IN_FrmPOSReceiptList_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load
        Dim NSize As New Size(TabControl2.ItemSize.Width, ToolStripHead.Size.Height - 5)
        TabControl2.ItemSize = NSize

        NSize = New Size(TabControl2.ItemSize.Width, ToolStripHead.Size.Height - 5)
        TabControl2.ItemSize = NSize
        TabControl2.Dock = DockStyle.Fill
        'GetColumnVisible()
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

    Private Sub RefLists()
        Dim Tbl As DataTable
        Dim Msg As String
        Dim XX As ListViewItem

        LvPOSNo.Items.Clear()
        LvPOSNo.Items.Add("[«·ﬂ·]")
        Msg = "Select * from IN_POS"
        Tbl = MyDll.GetDataInventory(MyDll.UserName, Msg, "IN_POS")
        For i As Int32 = 0 To Tbl.Rows.Count - 1
            XX = LvPOSNo.Items.Add("")
            XX.Text = "      " & Tbl.Rows(i)("POS_No")
            XX.Tag = Tbl.Rows(i)("POS_No")
        Next


        LvCasheir.Items.Clear()
        LvCasheir.Items.Add("[«·ﬂ·]")
        Tbl = MyDll.GetUsers()
        For i As Int32 = 0 To Tbl.Rows.Count - 1
            XX = LvCasheir.Items.Add("")
            XX.Text = "      " & Tbl.Rows(i)("Usr_Name")
            XX.Tag = Tbl.Rows(i)("Usr_Number")
        Next

        LvSections.Items.Clear()
        LvSections.Items.Add("[«·ﬂ·]")
        Msg = "Select lev3.Bra_Descr , lev3.Bra_Code From SYS_Branch Lev1,SYS_Branch Lev2, SYS_Branch Lev3 Where lev1.bra_Number=" & MyDll.BranchNumber.ToString() & " AND lev2.Bra_Parent=lev1.Bra_Code AND lev3.Bra_Parent=lev2.Bra_Code AND Lev3.Bra_Level=3 and Lev3.Bra_Type=2 Order By lev3.Bra_Code"
        Tbl = MyDll.GetDataInventory(MyDll.UserName, Msg, "SYS_Branch")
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

        DoQuery("XZ_YEAR=" & SysDate.Year.ToString() & " AND XZ_BranchNo=" & MyDll.BranchNumber.ToString() & " AND XZ_DATE between to_date('" & MyDate1 & "','dd/mm/yyyy') AND to_date('" & MyDate2 & "','dd/mm/yyyy')")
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
        Dim SaleZX As New SalesXZ

        BtnPreQuery.Visible = True
        BtnDoQuery.Visible = False
        Btn_cancelFilter.Visible = False
        'Msg = Msg.Append("SELECT IN_POSRECEIPT.RECEIPTTYPE,IN_RECEIPTTYPE.CODEDESC, IN_POSRECEIPT.ISTRANS, IN_POSRECEIPT.CURYEAR, IN_POSRECEIPT.BRANCHNO , SYS_BRANCH.Bra_Descr, IN_POSRECEIPT.STORENO , Store_BRANCH.Bra_Descr Store_Descr, IN_POSRECEIPT.POSNO, IN_POSRECEIPT.CASHIERNO, IN_POSRECEIPT.CASHIERNAME, IN_POSRECEIPT.RECEIPTNO, IN_POSRECEIPT.CURDATETIME, IN_POSRECEIPT.NETVALUE, IN_POSRECEIPT.TOTALQTY, IN_POSRECEIPT.POS_STATUS, IN_POSRECEIPT.POS_PRINTED , Sys_VCHSTATUS.SVS_Descr FROM IN_POSRECEIPT, IN_RECEIPTTYPE, SYS_BRANCH,SYS_BRANCH Store_BRANCH,Sys_VCHSTATUS Where IN_POSRECEIPT.RECEIPTTYPE = IN_RECEIPTTYPE.CODE0 AND IN_POSRECEIPT.BRANCHNO = SYS_BRANCH.BRA_NUMBER AND IN_POSRECEIPT.STORENO = Store_BRANCH.BRA_CODE AND SYS_BRANCH.Bra_Level=1 AND IN_POSRECEIPT.POS_Status=Sys_VCHSTATUS.SVS_Number")
        Msg = Msg.Append("SELECT IN_POSXZ.*,Sys_Users.USR_NAME , SYS_BRANCH.Bra_Descr,  Store_BRANCH.Bra_Descr Store_Descr FROM IN_POSXZ, SYS_BRANCH , SYS_BRANCH Store_BRANCH , Sys_Users Where IN_POSXZ.XZ_BranchNo=SYS_BRANCH.BRA_NUMBER AND IN_POSXZ.XZ_StoreNo=Store_BRANCH.BRA_CODE AND SYS_BRANCH.Bra_Level=1 AND Sys_Users.USR_NUMBER=IN_POSXZ.XZ_CASHEIR ")
        If MyFilter <> "" Then
            Msg = Msg.Append(" AND " & MyFilter)
        End If
        If OrderBy = "" Then
            Msg = Msg.Append(" Order By " & OrderBy)
        End If
        TblHead = SaleZX.SelectData(Msg.ToString()) 'MyDll.GetDataInventory(MyDll.UserName, Msg.ToString(), "IN_POSXZ")
        DV1.AutoGenerateColumns = False
        DV1.DataSource = TblHead
        'SetColumnVisible()
        TabControl2.SelectedTab = TabItemsList
    End Sub
    Private Function DoQueryList(Optional ByVal MyFilter As String = "", Optional ByVal OrderBy As String = "StoreNo,POSNO,RECEIPTno,CurDateTime") As DataTable
        Dim Msg As New StringBuilder()
        Dim SaleZX As New SalesXZ
        Dim MyTblHead As DataTable
        BtnPreQuery.Visible = True
        BtnDoQuery.Visible = False
        Btn_cancelFilter.Visible = False
        'Msg = Msg.Append("SELECT IN_POSRECEIPT.RECEIPTTYPE,IN_RECEIPTTYPE.CODEDESC, IN_POSRECEIPT.ISTRANS, IN_POSRECEIPT.CURYEAR, IN_POSRECEIPT.BRANCHNO , SYS_BRANCH.Bra_Descr, IN_POSRECEIPT.STORENO , Store_BRANCH.Bra_Descr Store_Descr, IN_POSRECEIPT.POSNO, IN_POSRECEIPT.CASHIERNO, IN_POSRECEIPT.CASHIERNAME, IN_POSRECEIPT.RECEIPTNO, IN_POSRECEIPT.CURDATETIME, IN_POSRECEIPT.NETVALUE, IN_POSRECEIPT.TOTALQTY, IN_POSRECEIPT.POS_STATUS, IN_POSRECEIPT.POS_PRINTED , Sys_VCHSTATUS.SVS_Descr FROM IN_POSRECEIPT, IN_RECEIPTTYPE, SYS_BRANCH,SYS_BRANCH Store_BRANCH,Sys_VCHSTATUS Where IN_POSRECEIPT.RECEIPTTYPE = IN_RECEIPTTYPE.CODE0 AND IN_POSRECEIPT.BRANCHNO = SYS_BRANCH.BRA_NUMBER AND IN_POSRECEIPT.STORENO = Store_BRANCH.BRA_CODE AND SYS_BRANCH.Bra_Level=1 AND IN_POSRECEIPT.POS_Status=Sys_VCHSTATUS.SVS_Number")
        Msg = Msg.Append("SELECT IN_POSXZ.*,Sys_Users.USR_NAME , SYS_BRANCH.Bra_Descr,  Store_BRANCH.Bra_Descr Store_Name, XZ_SERIAL MySerial FROM IN_POSXZ, SYS_BRANCH , SYS_BRANCH Store_BRANCH , Sys_Users Where IN_POSXZ.XZ_BranchNo=SYS_BRANCH.BRA_NUMBER AND IN_POSXZ.XZ_StoreNo=Store_BRANCH.BRA_CODE AND SYS_BRANCH.Bra_Level=1 AND Sys_Users.USR_NUMBER=IN_POSXZ.XZ_CASHEIR ")
        If MyFilter <> "" Then
            Msg = Msg.Append(" AND " & MyFilter)
        End If
        If OrderBy = "" Then
            Msg = Msg.Append(" Order By " & OrderBy)
        End If
        MyTblHead = SaleZX.SelectData(Msg.ToString()) 'MyDll.GetDataInventory(MyDll.UserName, Msg.ToString(), "IN_POSXZ")
        '
        MyTblHead.TableName = "IN_POS_HeadX"
        Return MyTblHead
    End Function
    Private Function DoQueryList2(Optional ByVal MyFilter As String = "", Optional ByVal OrderBy As String = "StoreNo,POSNO,RECEIPTno,CurDateTime") As DataTable
        Dim Msg As New StringBuilder()
        Dim SaleZX As New SalesXZ
        Dim MyTblHead As DataTable
        BtnPreQuery.Visible = True
        BtnDoQuery.Visible = False
        Btn_cancelFilter.Visible = False
        'Msg = Msg.Append("SELECT IN_POSRECEIPT.RECEIPTTYPE,IN_RECEIPTTYPE.CODEDESC, IN_POSRECEIPT.ISTRANS, IN_POSRECEIPT.CURYEAR, IN_POSRECEIPT.BRANCHNO , SYS_BRANCH.Bra_Descr, IN_POSRECEIPT.STORENO , Store_BRANCH.Bra_Descr Store_Descr, IN_POSRECEIPT.POSNO, IN_POSRECEIPT.CASHIERNO, IN_POSRECEIPT.CASHIERNAME, IN_POSRECEIPT.RECEIPTNO, IN_POSRECEIPT.CURDATETIME, IN_POSRECEIPT.NETVALUE, IN_POSRECEIPT.TOTALQTY, IN_POSRECEIPT.POS_STATUS, IN_POSRECEIPT.POS_PRINTED , Sys_VCHSTATUS.SVS_Descr FROM IN_POSRECEIPT, IN_RECEIPTTYPE, SYS_BRANCH,SYS_BRANCH Store_BRANCH,Sys_VCHSTATUS Where IN_POSRECEIPT.RECEIPTTYPE = IN_RECEIPTTYPE.CODE0 AND IN_POSRECEIPT.BRANCHNO = SYS_BRANCH.BRA_NUMBER AND IN_POSRECEIPT.STORENO = Store_BRANCH.BRA_CODE AND SYS_BRANCH.Bra_Level=1 AND IN_POSRECEIPT.POS_Status=Sys_VCHSTATUS.SVS_Number")
        Msg = Msg.Append("SELECT IN_POSXZ.*,Sys_Users.USR_NAME , SYS_BRANCH.Bra_Descr,  Store_BRANCH.Bra_Descr Store_Name, XZ_SERIAL MySerial FROM IN_POSXZ, SYS_BRANCH , SYS_BRANCH Store_BRANCH , Sys_Users Where IN_POSXZ.XZ_BranchNo=SYS_BRANCH.BRA_NUMBER AND IN_POSXZ.XZ_StoreNo=Store_BRANCH.BRA_CODE AND SYS_BRANCH.Bra_Level=1 AND Sys_Users.USR_NUMBER=IN_POSXZ.XZ_CASHEIR ")
        If MyFilter <> "" Then
            Msg = Msg.Append(" AND " & MyFilter)
        End If
        If OrderBy = "" Then
            Msg = Msg.Append(" Order By " & OrderBy)
        End If
        MyTblHead = SaleZX.SelectData(Msg.ToString()) 'MyDll.GetDataInventory(MyDll.UserName, Msg.ToString(), "IN_POSXZ")
        '
        MyTblHead.TableName = "IN_POS_HeadX"



        Return MyTblHead
    End Function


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
    Private Function GetQueryFilter() As String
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
                Msg = Msg.Append(" AND XZ_DATE between  To_date('" & Format(CDate(TxtCurDateTime1.Value), "dd/MM/yyyy") & " 00:00:00','dd/MM/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(TxtCurDateTime2.Value), "dd/MM/yyyy") & " 23:59:59','dd/MM/yyyy HH24:mi:ss')")
            ElseIf (IsDate(TxtCurDateTime1.Value) = True) Then
                Msg = Msg.Append(" AND XZ_DATE between  To_date('" & Format(CDate(TxtCurDateTime1.Value), "dd/MM/yyyy") & " 00:00:00','dd/MM/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(TxtCurDateTime1.Value), "dd/MM/yyyy") & " 23:59:59','dd/MM/yyyy HH24:mi:ss')")
            ElseIf (IsDate(TxtCurDateTime2.Value) = True) Then
                Msg = Msg.Append(" AND XZ_DATE between  To_date('" & Format(CDate(TxtCurDateTime2.Value), "dd/MM/yyyy") & " 00:00:00','dd/MM/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(TxtCurDateTime2.Value), "dd/MM/yyyy") & " 23:59:59','dd/MM/yyyy HH24:mi:ss')")
            End If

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
            Msg = Msg.Append(" AND XZ_POSNO in(" & MsgTemp & ")")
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
            Msg = Msg.Append(" AND XZ_CASHEIR in(" & MsgTemp & ")")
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
            Msg = Msg.Append(" AND XZ_StoreNo in(" & MsgTemp & ")")
        End If

        MsgTemp = ""
        If (TxtReceiptNo1.Text <> "") And (TxtReceiptNo2.Text <> "") Then
            Msg = Msg.Append(" AND XZ_SERIAL Between " & TxtReceiptNo1.Text & " AND " & TxtReceiptNo2.Text)
        ElseIf (TxtReceiptNo1.Text <> "") Then
            Msg = Msg.Append(" AND XZ_SERIAL=" & TxtReceiptNo1.Text)
        ElseIf (TxtReceiptNo2.Text <> "") Then
            Msg = Msg.Append(" AND XZ_SERIAL=" & TxtReceiptNo2.Text)
        End If

        If txtReptype.Text.Length <> 0 Then
            Msg = Msg.Append(" AND XZ_TYPE in('" & txtReptype.Text & "')")
        End If

        MsgTemp = ""
        MsgTemp = ""
        Return Msg.ToString
    End Function
    Private Sub BtnDoQuery_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnDoQuery.Click

        DoQuery(GetQueryFilter)
    End Sub

    Private Sub BtnForm_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
        PrintInvoice()
    End Sub

    Private Sub DV1_DoubleClick(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles DV1.DoubleClick
        PrintInvoice()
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
    Private Sub LvCasheir_ItemChecked(ByVal sender As Object, ByVal e As System.Windows.Forms.ItemCheckedEventArgs) Handles LvCasheir.ItemChecked
        If (e.Item.Index = 0) Then
            For i As Int32 = 1 To LvCasheir.Items.Count - 1
                LvCasheir.Items(i).Checked = e.Item.Checked
            Next
        End If
    End Sub


    Private Sub TxtReceiptNo1_KeyPress(ByVal sender As Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles TxtReceiptNo1.KeyPress
        e.Handled = MyDll.CodeOnly(e.KeyChar, TxtReceiptNo1)
    End Sub

    Private Sub TxtReceiptNo2_KeyPress(ByVal sender As Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles TxtReceiptNo2.KeyPress
        e.Handled = MyDll.CodeOnly(e.KeyChar, TxtReceiptNo2)
    End Sub

    Private Sub BtnPrint_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnPrint.Click
        PrintInvoice()
    End Sub

    Private Function PrintInvoice() As Boolean
        Dim I As Integer = 0
        Dim MsgFilter As New StringBuilder()
        Dim Msg As String = ""
        Dim MsgF As String = ""
        Dim MyVar() As String
        Dim Rep As New CrRep_ReceiptX2
        Dim MyDs As New AshDataSet
        Dim TblHead As DataTable
        Dim TblDetail As DataTable
        Dim RR As DataRow
        Dim Rec As DataRow
        Dim RDV As DataGridViewRow
        Dim MySale As New SalesXZ()
        Dim Frm As New Frm_Report
        Dim MyCurSlip As New SalesXZ

        Dim RepDt As DataTable

        Dim MyFilter, MyFilter1 As String

        If DV1.SelectedRows Is Nothing Then Exit Function
        If DV1.SelectedRows.Count = 0 Then Exit Function
        If DV1.SelectedRows(0).Selected = False Then Exit Function

        ' TblHead = MyDs.Tables("V_POSXZ").Clone 'MyDs.Tables("IN_POS_HeadX").Clone
        ' TblDetail = MyDs.Tables("IN_POS_DetailX") 'MyDs.Tables("IN_POS_DetailX").Clone
        RDV = DV1.Rows(DV1.CurrentCell.RowIndex)
        Ash.OpenLocalConn()
        RepDt = Ash.GetOledDt("Select * From ORION.V_POSXZ Where XZ_SERIAL = " & RDV.Cells("XZ_SERIAL").Value & "  And XZ_YEAR = " & RDV.Cells("XZ_YEAR").Value & " ", "X")
        Ash.CloseConn()
        MyFilter = " Where to_date(to_char(CurDateTime,'dd/MM/yyyy'),'dd/MM/yyyy') = to_date('" & Format(RDV.Cells("XZ_DATE").Value, "dd/MM/yyyy") & "','dd/mm/yyyy') " _
            & " And to_date(to_char(CurDateTime,'HH24:mi:ss'),'HH24:mi:ss')  between to_date('" & Format(RDV.Cells("XZ_FROMTIME").Value, "HH:mm:ss") & "','HH24:mi:ss') " _
            & " And to_date('" & Format(RDV.Cells("XZ_TOTIME").Value, "HH:mm:ss") & "','HH24:mi:ss')  " _
            & " And CASHIERNO = " & RDV.Cells("XZ_CASHEIR").Value & " "

        MyFilter1 = " Where to_date(to_char(CREATED_DATE,'dd/MM/yyyy'),'dd/MM/yyyy') = to_date('" & Format(RDV.Cells("XZ_DATE").Value, "dd/MM/yyyy") & "','dd/mm/yyyy') " _
            & " And to_date(to_char(CREATED_DATE,'HH24:mi:ss'),'HH24:mi:ss')  between to_date('" & Format(RDV.Cells("XZ_FROMTIME").Value, "HH:mm:ss") & "','HH24:mi:ss') " _
            & " And to_date('" & Format(RDV.Cells("XZ_TOTIME").Value, "HH:mm:ss") & "','HH24:mi:ss')  " _
            & " And USER_NO = " & RDV.Cells("XZ_CASHEIR").Value & " "


        Dim DelSlipCnt As Double = MyDll.GetDoubleInventory("Select Count(*) From IN_POSRECEIPTLOG  " & MyFilter & " ")
        Dim DelSlipTotal As Double = MyDll.GetDoubleInventory("Select NVL(Sum(netValue),0) From IN_POSRECEIPTLOG  " & MyFilter & "")
        Dim DelItemCnt As Double = MyDll.GetDoubleInventory("Select Count(*) From ORION.IN_POSRECEIPTDTL_LOG  " & MyFilter1 & "")
        Dim DelItemTotal As Double = MyDll.GetDoubleInventory("Select NVL(Sum(TOTAL_PRICE),0) From ORION.IN_POSRECEIPTDTL_LOG " & MyFilter1 & "")

        Dim VisaDtl As String = "SELECT DECODE(PAYVISATYPE, NULL, 'No Name', PAYVISATYPE) AS VISATYPE,count(RECEIPTNO) Cnt,Sum(PAYVALUEVISA) VisaTotal FROM ORION.IN_POSRECEIPT R " _
                & " Where CURDATETIME between  to_date('" & Format(RDV.Cells("XZ_FROMTIME").Value, " dd/MM/yyyy HH:mm:ss") & "','dd/mm/yyyy HH24:mi:ss') AND to_date('" & Format(RDV.Cells("XZ_TOTIME").Value, "dd/MM/yyyy HH:mm:ss") & "','dd/mm/yyyy HH24:mi:ss') " _
                & " And PAYVALUEVISA <> 0 And CASHIERNO = " & RDV.Cells("XZ_CASHEIR").Value & " And POSNO = " & RDV.Cells("XZ_POSNO").Value & "   " _
                & "  Group by DECODE(PAYVISATYPE, NULL, 'No Name', PAYVISATYPE)   "
        ' And CASHIERNO = " & RDV.Cells("XZ_CASHEIR").Value & "
        Ash.OpenLocalConn()
        Dim creditDetailsDt As DataTable = Ash.GetOledDt(VisaDtl, "TblCreditDetails")
        Ash.CloseConn()

        Dim reportDs As New DataSet()

        RepDt.TableName = "V_POSXZ"
        creditDetailsDt.TableName = "TblCreditDetails"

        reportDs.Tables.Add(RepDt.Copy)
        reportDs.Tables.Add(creditDetailsDt.Copy)

        Rep.SetDataSource(reportDs)
        '  Rep.SetParameterValue("UserId", MyDll.GetDescrString("Select USR_FULLNAME From ORION.SYS_USERS Where USR_NUMBER = " & RDV.Cells("XZ_CASHEIR").Value & " "))
        'Rep.SetParameterValue("BranchName", MyDll.BranchName.ToString())
        Rep.SetParameterValue("SlipCnt", DelSlipCnt)
        Rep.SetParameterValue("SlipTot", DelSlipTotal)
        Rep.SetParameterValue("ItemCnt", DelItemCnt)
        Rep.SetParameterValue("ItemTot", DelItemTotal)


        MyCurSlip.SelectData("", "XZ_BranchNo=" & RDV.Cells("XZ_BranchNo").Value.ToString() & " AND XZ_YEAR=" & RDV.Cells("XZ_YEAR").Value.ToString() & " AND XZ_SERIAL=" & RDV.Cells("XZ_SERIAL").Value.ToString())

        'Rep.PrintToPrinter(1, False, 1, 1)
        With Frm
            .CrV.ReportSource = Rep
            .CrV.Show()
            .MyInvoice = MyCurSlip
            .Show(Me)
        End With

    End Function

    Private Function PrintInvoice2() As Boolean
        'Dim I As Integer = 0
        Dim MsgFilter As New StringBuilder()
        Dim Msg As String = ""
        'Dim MsgF As String = ""
        'Dim MyVar() As String
        Dim Rep As New CrRep_CustomXZ

        ''  Dim MyDs As New GlobalDS
        'Dim TblHead As DataTable
        'Dim TblDetail As DataTable
        'Dim RR As DataRow
        'Dim Rec As DataRow
        'Dim RDV As DataGridViewRow
        'Dim MySale As New SalesXZ()
        Dim Frm As New Frm_Report
        'Dim MyCurSlip As New SalesXZ
        Dim MyDateFrom As String = ""
        Dim MyDateTo As String = ""
        Dim MyFilter As String
        Dim RepDS As New AshDataSet
        Dim Tbl As DataTable = RepDS.Tables("IN_POSXZ").Clone

        Msg = "SELECT * FROM ORION.V_POSXZ A Where "
        '& " A.XZ_CASHSALES,A.XZ_INCASHSALES,A.XZ_CREDITSALES,A.XZ_COUPONSALES,A.XZ_DISCOUNTVALUE,A.XZ_RETURNAMOUNT,A.XZ_SALESCOUNT,A.XZ_RETURNCOUNT, " _
        '& " A.USR_NAME " _
        '& " FROM ORION.V_POSXZ A Where "

        If ChckDate.Checked = True Then
            If (IsDate(TxtCurDateTime1.Value) = True) And (IsDate(TxtCurDateTime2.Value) = True) Then
                MyDateFrom = Format(TxtCurDateTime1.Value, "dd/MM/yyyy")
                MyDateTo = Format(TxtCurDateTime2.Value, "dd/MM/yyyy")
            ElseIf (IsDate(TxtCurDateTime1.Value) = True) Then
                MyDateFrom = Format(TxtCurDateTime1.Value, "dd/MM/yyyy")
            ElseIf (IsDate(TxtCurDateTime2.Value) = True) Then
                MyDateTo = Format(TxtCurDateTime2.Value, "dd/MM/yyyy")
            End If
        End If
        MsgFilter.Append(GetQueryFilter())
        'MsgFilter = MsgFilter.Append(" Where A.XZ_CREATEDDATE between  To_date('" & Format(CDate(TxtCurDateTime1.Value), "dd/MM/yyyy") & " 00:00:00','dd/mm/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(TxtCurDateTime2.Value), "dd/MM/yyyy") & " 23:59:59','dd/mm/yyyy HH24:mi:ss')")
        'If txtReptype.Text.Length <> 0 Then
        '    MsgFilter = MsgFilter.Append(" AND A.XZ_TYPE in('" & txtReptype.Text & "') ")
        'End If
        Msg = Msg & MsgFilter.ToString & "order by A.XZ_SERIAL asc"

        RepDS.CaseSensitive = False
        Tbl = MyDll.GetDataInventory(MyDll.UserName, Msg, "V_POSXZ")
        Tbl.TableName = "V_POSXZ"
        If RepDS.Tables.Contains("V_POSXZ") = True Then
            Try
                RepDS.Tables.Remove("V_POSXZ")
            Catch ex As Exception
            End Try
        End If

        RepDS.Tables.Add(Tbl)
        rep.SetDataSource(RepDS)

        ' Ash Refund Discount Report
        MyFilter = " Where CURDATETIME Between To_date('" & Format(CDate(TxtCurDateTime1.Value), "dd/MM/yyyy") & " 00:00:00','dd/mm/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(TxtCurDateTime2.Value), "dd/MM/yyyy") & " 23:59:59','dd/mm/yyyy HH24:mi:ss')"
        Dim RFDiscount As Double = MyDll.GetDoubleInventory("Select Sum(Decode(receiptType, 2, NVL(DISCOUNTVALUE, 0))) As RFDiscount From IN_POSRECEIPT  " & MyFilter & " ")
        Dim DiscountRepType As DataTable
        DiscountRepType = MyDll.GetDataInventory(MyDll.UserName, "Select DISCOUNTREP_TYPE From ORION.SYS_SETTINGS ", "T")

        ' rep.SetDataSource(MyDs)
        rep.SetParameterValue("MyDate1", MyDateFrom)
        Rep.SetParameterValue("MyDate2", MyDateTo)
        If DiscountRepType.Rows(0).Item("DISCOUNTREP_TYPE") = 1 Then
            rep.SetParameterValue("RFDiscount", RFDiscount)
        Else
            rep.SetParameterValue("RFDiscount", 0)
        End If
        With Frm
            .CrV.ReportSource = rep
            .CrV.Show()
            ' .MyInvoice = MyCurSlip
            .Show(Me)
        End With
    End Function
    Private Function PrintInvoice3() As Boolean
        Dim MsgFilter As New StringBuilder()
        Dim Msg As String = ""
        Dim Rep As New CrRep_ByCashier
        Dim Frm As New Frm_Report
        Dim MyDateFrom As String = ""
        Dim MyDateTo As String = ""
        Dim MyFilter As String
        Dim RepDS As New AshDataSet
        Dim Tbl As DataTable = RepDS.Tables("IN_POSXZ").Clone

        Msg = "SELECT XZ_CASHEIR,USR_NAME,Sum(XZ_CASHSALES) XZ_CASHSALES,Sum(XZ_INCASHSALES) XZ_INCASHSALES,Sum(XZ_SALESCOUNT) XZ_SALESCOUNT,Sum(XZ_RETURNAMOUNT) XZ_RETURNAMOUNT,
            Sum(XZ_RETURNCOUNT) XZ_RETURNCOUNT,Sum(XZ_CREDITSALES) XZ_CREDITSALES,Sum(XZ_COUPONSALES) XZ_COUPONSALES,
            Sum(XZ_COUPONCOUNT) XZ_COUPONCOUNT,Sum(XZ_DISCOUNTVALUE) XZ_DISCOUNTVALUE,Sum(XZ_RECEIVABLEVALUE) XZ_RECEIVABLEVALUE,Sum(XZ_RECEIVABLECOUNT) XZ_RECEIVABLECOUNT,
            Sum(XZ_TALBATVALUE) XZ_TALBATVALUE,Sum(XZ_TALBATCOUNT) XZ_TALBATCOUNT,Sum(XZ_TALBATRETURN) XZ_TALBATRETURN,Sum(XZ_TALBATRETURNCOUNT) XZ_TALBATRETURNCOUNT
            FROM ORION.V_POSXZ A Where "

        If ChckDate.Checked = True Then
            If (IsDate(TxtCurDateTime1.Value) = True) And (IsDate(TxtCurDateTime2.Value) = True) Then
                MyDateFrom = Format(TxtCurDateTime1.Value, "dd/MM/yyyy")
                MyDateTo = Format(TxtCurDateTime2.Value, "dd/MM/yyyy")
            ElseIf (IsDate(TxtCurDateTime1.Value) = True) Then
                MyDateFrom = Format(TxtCurDateTime1.Value, "dd/MM/yyyy")
            ElseIf (IsDate(TxtCurDateTime2.Value) = True) Then
                MyDateTo = Format(TxtCurDateTime2.Value, "dd/MM/yyyy")
            End If
        End If
        MsgFilter.Append(GetQueryFilter())
        Msg = Msg & MsgFilter.ToString & "Group By A.XZ_CASHEIR,A.USR_NAME Order by A.USR_NAME"

        RepDS.CaseSensitive = False
        Tbl = MyDll.GetDataInventory(MyDll.UserName, Msg, "V_POSXZ")
        Tbl.TableName = "V_POSXZ"
        If RepDS.Tables.Contains("V_POSXZ") = True Then
            Try
                RepDS.Tables.Remove("V_POSXZ")
            Catch ex As Exception
            End Try
        End If

        RepDS.Tables.Add(Tbl)
        Rep.SetDataSource(RepDS)
        Rep.SetParameterValue("MyDate1", MyDateFrom)
        Rep.SetParameterValue("MyDate2", MyDateTo)

        ' Ash Refund Discount Report
        'MyFilter = " Where CURDATETIME Between To_date('" & Format(CDate(TxtCurDateTime1.Value), "dd/MM/yyyy") & " 00:00:00','dd/mm/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(TxtCurDateTime2.Value), "dd/MM/yyyy") & " 23:59:59','dd/mm/yyyy HH24:mi:ss')"
        'Dim RFDiscount As Double = MyDll.GetDoubleInventory("Select Sum(Decode(receiptType, 2, NVL(DISCOUNTVALUE, 0))) As RFDiscount From IN_POSRECEIPT  " & MyFilter & " ")
        'Dim DiscountRepType As DataTable
        'DiscountRepType = MyDll.GetDataInventory(MyDll.UserName, "Select DISCOUNTREP_TYPE From ORION.SYS_SETTINGS ", "T")

        '' rep.SetDataSource(MyDs)

        'If DiscountRepType.Rows(0).Item("DISCOUNTREP_TYPE") = 1 Then
        '    Rep.SetParameterValue("RFDiscount", RFDiscount)
        'Else
        '    Rep.SetParameterValue("RFDiscount", 0)
        'End If
        With Frm
            .CrV.ReportSource = Rep
            .CrV.Show()
            ' .MyInvoice = MyCurSlip
            .Show(Me)
        End With
    End Function
    Private Function PrintInvoiceList() As Boolean
        Dim I As Integer = 0
        Dim MsgFilter As New StringBuilder()
        Dim Msg As String = ""
        Dim MsgF As String = ""
        Dim MyVar() As String
        Dim Rep As CrRep_ReceiptDetailsXY
        Rep = New CrRep_ReceiptDetailsXY
        'Dim MyDs As New GlobalDS
        Dim TblHead As DataTable

        Dim RR As DataRow

        Dim RDV As DataGridViewRow
        Dim MySale As New SalesXZ()
        Dim Frm As New Frm_Report
        Dim MyCurSlip As New SalesXZ
        Dim MyDate1 As String = ""
        Dim MyDate2 As String = ""

        TblHead = DoQueryList(GetQueryFilter)

        'Dim MyDate1 As DateTime = RDV.Cells("XZ_DATE").Value
        TblHead.TableName = "IN_POS_HeadX"
        If ChckDate.Checked = True Then


            If (IsDate(TxtCurDateTime1.Value) = True) And (IsDate(TxtCurDateTime2.Value) = True) Then

                MyDate1 = Format(TxtCurDateTime1.Value, "dd/MM/yyyy")
                MyDate2 = Format(TxtCurDateTime2.Value, "dd/MM/yyyy")

            ElseIf (IsDate(TxtCurDateTime1.Value) = True) Then
                MyDate1 = Format(TxtCurDateTime1.Value, "dd/MM/yyyy")
            ElseIf (IsDate(TxtCurDateTime2.Value) = True) Then
                MyDate2 = Format(TxtCurDateTime2.Value, "dd/MM/yyyy")
            End If

        End If

        Rep.Database.Tables(0).SetDataSource(TblHead)
        Rep.SetParameterValue("MyDate1", MyDate1)
        Rep.SetParameterValue("MyDate2", MyDate2)

        '        Rep.SetDataSource(TblHead)

        'MyCurSlip.SelectData("", "XZ_BranchNo=" & RDV.Cells("XZ_BranchNo").Value.ToString() & " AND XZ_YEAR=" & RDV.Cells("XZ_YEAR").Value.ToString() & " AND XZ_SERIAL=" & RDV.Cells("XZ_SERIAL").Value.ToString())

        'Rep.PrintToPrinter(1, False, 1, 1)
        With Frm
            .CrV.ReportSource = Rep
            .CrV.Show()
            '.MyInvoice = MyCurSlip
            .Show(Me)
        End With

    End Function
    Private Sub ChckDate_CheckedChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles ChckDate.CheckedChanged
        TxtCurDateTime1.Enabled = ChckDate.Checked
        TxtCurDateTime2.Enabled = ChckDate.Checked
    End Sub


    Private Sub Btn_cancelFilter_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Btn_cancelFilter.Click
        LvPOSNo.Items(0).Checked = False
        LvSections.Items(0).Checked = False
        LvCasheir.Items(0).Checked = False

        ChckDate.Checked = False
        TxtReceiptNo1.Text = ""
        TxtReceiptNo2.Text = ""


    End Sub

    Private Sub BtnDelete_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnDelete.Click
        Dim MySlip As New SalesXZ
        Dim RDV As DataGridViewRow = DV1.Rows(DV1.CurrentCell.RowIndex)
        If RDV.Cells("XZ_TYPE").Value = "Z" Then Exit Sub

        If ShowMsg("Â· √‰  „ √ﬂœ „‰ Õ–› «·ﬁÌœø", 0, MessageBoxButtons.YesNo, MySounds.None) <> Windows.Forms.DialogResult.Yes Then Exit Sub
        MySlip.DeleteSlip(RDV.Cells("XZ_BranchNo").Value, RDV.Cells("XZ_YEAR").Value, RDV.Cells("XZ_SERIAL").Value)
        DV1.Rows.Remove(RDV)
    End Sub

    Private Sub DV1_CellContentClick(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewCellEventArgs) Handles DV1.CellContentClick

    End Sub

    Private Sub DV1_RowEnter(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewCellEventArgs) Handles DV1.RowEnter
        BtnDelete.Enabled = ((DV1.Item("XZ_TYPE", e.RowIndex).Value & "" = "X") And (CMD.CMDDelete = True))
    End Sub

    Private Sub BtnPrintList_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnPrintList.Click
        PrintInvoice3()
        'PrintInvoiceList()
    End Sub

    Private Sub CustomPrint_Click(sender As Object, e As EventArgs) Handles CustomPrint.Click
        PrintInvoice2()
    End Sub

    Private Sub ToolStripLabel3_Click(sender As Object, e As EventArgs) Handles ToolStripLabel3.Click

    End Sub
End Class