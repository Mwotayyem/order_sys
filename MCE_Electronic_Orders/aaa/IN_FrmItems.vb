Imports Inventory
Imports System.Text
Imports MyInterface = MCEPOS
Imports System.Threading
Imports System.IO
Imports MCEPOS.Inventory

Public Class IN_FrmItems
    '7afi
    Public tableName As String
    Public conn As OleDb.OleDbConnection
    Public destenationM As New List(Of Integer)
    Public constr As String
    Dim AshDll As New MceCls
    '7afi
    Dim ValidateItem As Boolean = True
    Dim cancelled As Boolean
    Dim newRowNeeded As Boolean
    Const initialSize As Integer = 3
    Dim numberOfRows As Integer = initialSize
    Dim MsgSelect, GroupFilter, GlobalFilter As String
    Dim ItemsCount As Long
    Dim MsgCount As String
    Dim TblCartons, TblItems, TreeTbl, TreeTblQty, TblUnits, TblStopStatus, TblClasses, TblCountry, TblBarcodes, TblNotes As DataTable
    Dim TxtItmCode As TextBox
    Dim TxtItmUPC As TextBox
    Dim TxtItmCountry As TextBox
    Dim MyBranchDll As New MyInterface.SystemInfo.Branches
    Dim DVTbl As DataView

    Dim MyErrProv As New ErrorProvider()
    Dim DisplayIndex As Integer
    Dim MsgCountryFilter As StringBuilder
    Dim RowValidatedYes, RowValidatedUPCYes As Boolean
    Dim RowFoundBranchNumber As Integer
    Dim RRFindBranch() As DataRow
    Dim MYColumn(,) As String
    Dim MsgQ As New StringBuilder()
    Dim MyDllAll As New Inventory.Items
    Dim BranchNo As String
    Dim MyRemote As New MainApplication
    Public MyRefData As Thread
    WithEvents EvenMainItems As New Inventory.Items

    Dim MceIP As DataTable
    Dim IpStr As String

    Structure Priv
        Dim Update As Boolean
        Dim Add As Boolean
        Dim Delete As Boolean
        Dim NavigateCompany As Boolean
        Dim Query As Boolean
    End Structure
    Dim Cmd As Priv

    Sub NextBuffer() Handles EvenMainItems.GetNextBuffer
        ' Handle the event.
        ' Dim Msg As String = DV1.Tag & " AND RowNum Between (" & (TblItems.Rows.Count + 1).ToString() & " AND " & (TblItems.Rows.Count + 500).ToString & ")"
        Dim PreCount As Int64 = 0 'TblItems.Rows.Count
        Dim CurTbl As DataTable
        Dim Msg As String
        Dim MaxRec As Long = ItemsCount
        Dim NextCount As Long = 100
        Dim CurCount As Long = TblItems.Rows.Count + NextCount
        Exit Sub
        Do Until MaxRec >= TblItems.Rows.Count


            'Msg &= Filter & " AND RowNum Between (" & (TblItems.Rows.Count + 1).ToString() & " AND " & (TblItems.Rows.Count + 500).ToString & ")"

            If GlobalFilter <> "" Then
                Msg = MsgSelect & " Where RowNum Between " & (TblItems.Rows.Count + 1).ToString() & " AND " & (TblItems.Rows.Count + 500).ToString & " AND " & GlobalFilter & ""
            Else
                Msg = MsgSelect & " Where RowNum Between " & (TblItems.Rows.Count + 1).ToString() & " AND " & (TblItems.Rows.Count + 500).ToString
            End If

            Msg &= GroupFilter
            CurTbl = TblItems.Clone
            CurTbl = MyDllAll.SelectItemsSep(Msg, CurCount, CurCount + 100)
            TblItems.Merge(CurTbl.Copy)
            'TblItems = CurTbl.Copy  ' & " AND RowNum<=" & newRowNeeded)
            PreCount = TblItems.Rows.Count
            CurCount += 100
            Application.DoEvents()
        Loop
        'TblItems.Merge(MyDllAll.SelectItemsSep(Msg))

    End Sub

    Private Sub BtnClose_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
        Me.Close()
    End Sub

    Private Sub IN_FrmItems_FormClosing(ByVal sender As Object, ByVal e As System.Windows.Forms.FormClosingEventArgs) Handles Me.FormClosing
        Exit Sub
        e.Cancel = True
        BtnReturn_Click(sender, e)
        DisplayList()
        Me.Hide()
    End Sub

    Private Sub IN_FrmItems_KeyUp(ByVal sender As Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles Me.KeyUp
        If e.KeyCode = Keys.F2 Then
            BtnSave_Click(sender, e)
        ElseIf e.KeyCode = Keys.F3 Then
            BtnAdd_Click(sender, e)
        ElseIf e.KeyCode = Keys.F4 Then
            BtnDelete_Click(sender, e)
        ElseIf e.KeyCode = Keys.F7 Then
            BtnQuery_Click(sender, e)
        ElseIf e.KeyCode = Keys.F8 Then
            BtnSearch_Click(sender, e)
        ElseIf e.KeyCode = Keys.F9 Then
            BtnList_Click(sender, e)
        ElseIf e.KeyCode = Keys.F10 Then
            BtnForm_Click(sender, e)
        ElseIf e.KeyCode = Keys.F12 Then
            Me.Close()
        End If
    End Sub


    Private Sub RowChanged(ByVal Sender As Object, ByVal E As System.Data.DataRowChangeEventArgs)
        'here we use the e which contains the row to validate the column/columns.
        'I'm keeping this simple to only check for null values and empty string values
        '     If CheckPrimaryIsOk(Me.Name, DG) = False Then
        '    MsgBox("ÌÊÃœ »⁄÷ «·ﬁÌ„ €Ì— „ﬂ „·…")
        '   E.Row.SetColumnError("ITM_NAME", "√œŒ· «·«”„")
        '  End If
        Exit Sub
        If (TblItems Is Nothing) Then
            Exit Sub
        End If

        RowValidatedYes = True

        If E.Action <> DataRowAction.Commit Then
            ' TblItems.AcceptChanges()
        Else
            'GetUPCs()
        End If
        RowValidatedYes = False
        Exit Sub
        Dim TblChange As DataTable = TblItems.GetChanges(DataRowState.Modified)
        If Not (TblChange Is Nothing) Then

            If (TblItems.GetChanges(DataRowState.Modified).Rows.Count > 0) Then
                TblItems.AcceptChanges()
            End If

        End If

        Dim TblAdd As DataTable = TblItems.GetChanges(DataRowState.Added)
        If Not (TblAdd Is Nothing) Then
            If (TblItems.GetChanges(DataRowState.Added).Rows.Count > 0) Then
                TblItems.AcceptChanges()
            End If
        End If


    End Sub

    Public Sub GetInitial()
        'DV1.VirtualMode = True
        TXT_BARCODE11.Text = ""
        Cmd.Add = True
        Cmd.Delete = True
        Cmd.NavigateCompany = True
        Cmd.Update = True
        BranchNo = MyDll.BranchNumber.ToString()
        RefCmbs()

        'MyRefData = New Thread(AddressOf GetItems)
        'MyRefData.Priority = ThreadPriority.Highest
        'MyRefData.Start()

        'RefList("ITM_CODE in(Select IB_ITEM FROM In_Branch_Items WHERE In_Branch_Items.IB_ITEM=IN_ITEMS.ITM_CODE AND IB_ITEMQTY<>0 and IB_BranchNO=" & MyDll.BranchNumber.ToString() & " AND IB_ITEM=ITM_CODE)", True)
        Frm_wait.Show()
        Frm_wait.Refresh()


        'RmaiRoosan

        Dim DT_ITM_STOP5 As DataTable
        DT_ITM_STOP5 = Get_ITM_Stop5("1=1 ")

        Try
            If DT_ITM_STOP5.Rows.Count > 0 Then
                UpdateItemsDetails(DT_ITM_STOP5)
                UpdateBranchDetails(DT_ITM_STOP5)
                UpdateUPCs(DT_ITM_STOP5)
            End If
        Catch ex As Exception

        End Try

        ' RmaiRoosan


        RefList(" 1=1 ")
        Frm_wait.Dispose()

        'Dim msg As String = "IN_ITEMS.ITM_TYPE, IN_ITEMS.ITM_CODE, IN_ITEMS.ITM_CODE_OLD, IN_ITEMS.ITM_NAME, IN_ITEMS.ITM_NAME_EN, " & _
        '     " IN_ITEMS.ITM_NAME_SHORT, IN_ITEMS.ITM_UNIT , IN_ITEMS.ITM_CLASS,  " & _
        '     " IN_ITEMS.ITM_STOP, IN_ITEMS.ITM_QTY, IN_ITEMS.ITM_QTYDAMAGE, " & _
        '     " IN_BRANCH_ITEMS.IB_ITEM_PRICE AS ITM_PRICE, IN_ITEMS.ITM_COST, IN_ITEMS.ITM_TAX, IN_ITEMS.ITM_COUNTRY, " & _
        '     " IN_ITEMS.ITM_DISCOUNT, IN_ITEMS.ITM_NOTES, IN_ITEMS.CREATED_DATE, IN_ITEMS.MODIFIED_DATE, IN_ITEMS.CREATED_USER, " & _
        '     " IN_ITEMS.MODIFIED_USER, IN_ITEMS.ITM_CARTON fROM in_items"

        'TblItems = MyRemote.GetDataInventory(msg, "In_ITEMS")
        'DV1.DataSource = DV1
        'DV1.AutoGenerateColumns = False

        GetColumnVisible()

    End Sub

    Private Sub GetItems()

        Do
            RefList(" 1=2 ")
            MyThread.Suspend()
        Loop

    End Sub

    Private Sub IN_FrmItems_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load


        GetInitial()
        MainMod.ReadConfigFile(Application.StartupPath & "\MCE\Broker.ini")
        Dim NSize As New Size(TabControl1.ItemSize.Width, ToolStrip3.Size.Height - 5)
        TabControl1.ItemSize = NSize

        NSize = New Size(TabControl2.ItemSize.Width, ToolStrip1.Size.Height - 5)
        TabControl2.ItemSize = NSize
        TabControl2.Dock = DockStyle.Fill
        DV1.AutoGenerateColumns = False
        DVUPC.AutoGenerateColumns = False

        MceIP = MyDll.GetDataInventory(MyDll.UserName, "Select SER_CONSTR From SYS_DBCON where SER_ID= 1", "Tmp")
        IpStr = MceIP.Rows(0).Item("SER_CONSTR").ToString

        txtYear.Text = Date.Now.Year
        RefCmbs()
        'BtnQuery_Click_1(sender, e)
    End Sub
    Private Sub RefBranch()
        Dim Nod As New NodeClass

        Tv1.Nodes.Clear()
        Nod.Text = "«·«”‹‹‹‹‹‹‹Ê«ﬁ"
        Nod.Any_FullPath = "0"
        Tv1.Nodes.Add(Nod)
        Tv1.ShowLines = True
        Tv1.SelectedImageIndex = 1

        RefStore()

    End Sub
    Private Sub RefBranch2()
        Dim Nod As New NodeClass

        TV2.Nodes.Clear()

        Nod.Text = "«·«”‹‹‹‹‹‹‹Ê«ﬁ"
        Nod.Any_FullPath = "0"

        TV2.Nodes.Add(Nod)
        TV2.ShowLines = True
        TV2.SelectedImageIndex = 1

        RefStoreQTY()
    End Sub
    Private Sub RefCmbs()
        AshDll.OpenConn()
        AshDll.FillCombo(CmbTrnType, "SELECT VCH_CODE,VCH_DESCR FROM ORION.IN_VCHTYPE Where VCH_CODE > '003' Order By VCH_CODE", "VCH_DESCR", "VCH_CODE")
        AshDll.CloseConn()
        RefUnits()
        RefClasses()
        RefCountries()
        RefStop()
        RefCartons()
    End Sub
    Private Sub RefCartons()
        Dim Msg As String


        If Txt_ITM_CODE.Text.Trim <> "" Then
            Msg = "Select IC_Code , IC_NAME From IN_Carton Where IC_Code in (Select ICS_Code From IN_ITEMS_Cartons Where ICS_Code=IC_Code AND ICS_ITEM='" & Txt_ITM_CODE.Text.Trim & "') Order By IC_Code"
        Else
            Msg = "Select IC_Code , IC_NAME From IN_Carton Order By IC_Code"
        End If
        TblCartons = MyDll.GetDataInventory(MyDll.UserName, Msg, "IN_Carton")
    End Sub
    Private Sub RefStop()
        Dim MyDll As New Inventory.ItemsStop()
        TblStopStatus = MyDll.SelectStops("")
    End Sub

    Private Sub RefCountries()
        Dim MyDll As New Inventory.Country()
        TblCountry = MyDll.SelectCountry("")
    End Sub

    Private Sub RefUnits()
        Dim MyDll As New Inventory.Units()
        TblUnits = MyDll.SelectUnits("")
    End Sub

    Private Sub RefClasses()
        Dim MyDll As New Inventory.Classes()
        TblClasses = MyDll.SelectClass("Class_Level=" & MyDll.MaxLevel.ToString())

    End Sub
    Private Sub BindControls()
        'On Error Resume Next
        Exit Sub
        Static Bool As Boolean

        Txt_ITM_CODE.DataBindings.Clear()
        Txt_ITM_CODE.DataBindings.Add(New Binding("Text", DVTbl, Txt_ITM_CODE.Tag))

        Txt_ITM_NAME.DataBindings.Clear()
        Txt_ITM_NAME.DataBindings.Add(New Binding("Text", DVTbl, Txt_ITM_NAME.Tag))

        Txt_ITM_NAME_EN.DataBindings.Clear()
        Txt_ITM_NAME_EN.DataBindings.Add(New Binding("Text", DVTbl, Txt_ITM_NAME_EN.Tag))

        Txt_ITM_NAME_SHORT.DataBindings.Clear()
        Txt_ITM_NAME_SHORT.DataBindings.Add(New Binding("Text", DVTbl, Txt_ITM_NAME_SHORT.Tag))

        Txt_ITM_UNIT.DataBindings.Clear()
        Txt_ITM_UNIT.DataBindings.Add(New Binding("Text", DVTbl, Txt_ITM_UNIT.Tag))

        TXT_ITM_CLASS.DataBindings.Clear()
        TXT_ITM_CLASS.DataBindings.Add(New Binding("Text", DVTbl, TXT_ITM_CLASS.Tag))

        Txt_ITM_COUNTRY.DataBindings.Clear()
        Txt_ITM_COUNTRY.DataBindings.Add(New Binding("Text", DVTbl, Txt_ITM_COUNTRY.Tag))

        Txt_ITM_TAX.DataBindings.Clear()
        Txt_ITM_TAX.DataBindings.Add(New Binding("Text", DVTbl, Txt_ITM_TAX.Tag))

        Txt_ITM_STOP.DataBindings.Clear()
        Txt_ITM_STOP.DataBindings.Add(New Binding("Text", DVTbl, Txt_ITM_STOP.Tag))

        Txt_ITM_PRICE.DataBindings.Clear()
        Txt_ITM_PRICE.DataBindings.Add(New Binding("Text", DVTbl, Txt_ITM_PRICE.Tag))

        Txt_ITM_NOTES.DataBindings.Clear()
        Txt_ITM_NOTES.DataBindings.Add(New Binding("Text", DVTbl, Txt_ITM_NOTES.Tag))

        Txt_ITM_Carton.DataBindings.Clear()
        Txt_ITM_Carton.DataBindings.Add(New Binding("Text", DVTbl, Txt_ITM_Carton.Tag))

        Lbl_ITM_QTY.DataBindings.Clear()
        Lbl_ITM_QTY.DataBindings.Add(New Binding("Text", DVTbl, Lbl_ITM_QTY.Tag))

        Bool = True
    End Sub
    Private Sub PopulateGrid(ByVal strSQL As String)
        Dim i As Integer
        Dim RDR As Odbc.OdbcDataReader = MyDll.GetDataInventoryReader(strSQL)

        Try
            DV1.Rows.Clear()
            'dv1.ColumnCount = 0

            If RDR.HasRows Then
                ' 
                ' Add Column Definitions 
                ' 
                With RDR
                    'For i = 0 To .FieldCount - 1
                    'DV1.Columns.Add(.GetName(i), .GetName(i))
                    'Next
                    For i = 0 To .FieldCount - 1
                        'TblItems.Columns.Add(.GetName(i), .Item(.GetName(i)).GetType)
                        'MsgBox(.Item(.GetName(i)).GetType())
                    Next
                    i = 0
                    'grdSQL.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.ColumnHeader)
                    While .Read
                        ' 
                        ' "cancelled" is global and set in the btnCancel_Click event 
                        ' 
                        If cancelled Then Exit While
                        Dim objCells(.FieldCount) As Object
                        .GetValues(objCells)
                        DV1.Rows.Add(objCells)
                        'TblItems.Rows.Add(objCells)
                        If i Mod 50 = 0 Then
                            Application.DoEvents()
                            lbl_CountSerachToolStrip.Text = i.ToString
                            If i Mod 100 = 0 Then
                                DV1.Invalidate()
                            End If
                        End If
                        i = i + 1
                    End While
                End With
                'txtMessage.Text = "Query Completed"
            Else
                'txtMessage.Text = "No Data Found For This Query"
            End If
            lbl_CountSerachToolStrip.Text = i.ToString

        Catch ex As Exception
            MsgBox("frmSQLQuery::PopulateGrid > " & ex.Message)
        Finally
            Me.Cursor = Cursors.Default

        End Try
    End Sub

    Private Sub RefList(ByVal Filter As String, Optional ByVal QtyFilter As Boolean = False)
        Dim MyDll As New Inventory.Items()
        Dim Msg As String
        Dim MsgG As String

        If Not (TblItems Is Nothing) Then
            TblItems.Rows.Clear()
        End If
        'DV1.Tag = Filter
        MsgCount = "SELECT  Count(*) " &
                     " FROM IN_ITEMS " &
                     " LEFT OUTER JOIN " &
                     " IN_STORES_ITEMS_UNITS ON IN_ITEMS.ITM_CODE = IN_STORES_ITEMS_UNITS.IU_ITEM LEFT OUTER JOIN" &
                     " IN_BRANCH_ITEMS ON IN_ITEMS.ITM_CODE = IN_BRANCH_ITEMS.IB_ITEM LEFT OUTER JOIN " &
                     " IN_UNITS ON IN_ITEMS.ITM_UNIT = IN_UNITS.UNI_CODE LEFT OUTER JOIN " &
                     " IN_COUNTRY ON IN_ITEMS.ITM_COUNTRY = IN_COUNTRY.COU_CODE LEFT OUTER JOIN " &
                     " IN_CLASSIFICATION ON IN_ITEMS.ITM_CLASS = IN_CLASSIFICATION.CLASS_CODE LEFT OUTER JOIN " &
                     " IN_ITEMS_STATUS ON IN_ITEMS_STATUS.IS_CODE = IN_ITEMS.ITM_STOP "

        'MsgSelect = "SELECT  IN_ITEMS.ITM_TYPE, IN_ITEMS.ITM_CODE, IN_ITEMS.ITM_CODE_OLD, IN_ITEMS.ITM_NAME, IN_ITEMS.ITM_NAME_EN, " & _
        '             " IN_ITEMS.ITM_NAME_SHORT, IN_ITEMS.ITM_UNIT, IN_UNITS.UNI_DESCR, IN_ITEMS.ITM_CLASS, IN_CLASSIFICATION.CLASS_DESCR, " & _
        '             " IN_ITEMS.ITM_STOP, IN_ITEMS_STATUS.IS_DESCR, IN_ITEMS.ITM_QTY, IN_ITEMS.ITM_QTYDAMAGE, " & _
        '             " IN_BRANCH_ITEMS.IB_ITEM_PRICE AS ITM_PRICE, IN_ITEMS.ITM_COST, IN_ITEMS.ITM_TAX, IN_ITEMS.ITM_COUNTRY, IN_COUNTRY.COU_DESCR, " & _
        '             " IN_ITEMS.ITM_DISCOUNT, IN_ITEMS.ITM_NOTES, IN_ITEMS.CREATED_DATE, IN_ITEMS.MODIFIED_DATE, IN_ITEMS.CREATED_USER, " & _
        '             " IN_ITEMS.MODIFIED_USER, IN_ITEMS.ITM_CARTON, SUM(nvl(IN_STORES_ITEMS_UNITS.IU_ITEMQTY,0)) AS ITM_QTYONHAND,sum(IN_STORES_ITEMS_UNITS.IU_ITEMQTY*IN_BRANCH_ITEMS.IB_ITEM_PRICE) as TotalPrice  " & _
        '             " FROM IN_ITEMS " & _
        '             " LEFT OUTER JOIN " & _
        '             " IN_STORES_ITEMS_UNITS ON IN_ITEMS.ITM_CODE = IN_STORES_ITEMS_UNITS.IU_ITEM LEFT OUTER JOIN" & _
        '             " IN_BRANCH_ITEMS ON IN_ITEMS.ITM_CODE = IN_BRANCH_ITEMS.IB_ITEM LEFT OUTER JOIN " & _
        '             " IN_UNITS ON IN_ITEMS.ITM_UNIT = IN_UNITS.UNI_CODE LEFT OUTER JOIN " & _
        '             " IN_COUNTRY ON IN_ITEMS.ITM_COUNTRY = IN_COUNTRY.COU_CODE LEFT OUTER JOIN " & _
        '             " IN_CLASSIFICATION ON IN_ITEMS.ITM_CLASS = IN_CLASSIFICATION.CLASS_CODE LEFT OUTER JOIN " & _
        '             " IN_ITEMS_STATUS ON IN_ITEMS_STATUS.IS_CODE = IN_ITEMS.ITM_STOP "

        MsgSelect = "SELECT IN_ITEMS.ITM_TYPE, IN_ITEMS.ITM_CODE, IN_ITEMS.ITM_NAME, IN_ITEMS.ITM_NAME_EN, " &
             " IN_ITEMS.ITM_NAME_SHORT, IN_ITEMS.ITM_UNIT , IN_ITEMS.ITM_CLASS,  " &
             " IN_ITEMS.ITM_STOP, IN_ITEMS.ITM_QTY, IN_ITEMS.ITM_QTYDAMAGE, " &
             " IN_BRANCH_ITEMS.IB_ITEM_PRICE AS ITM_PRICE, IN_ITEMS.ITM_COST, IN_ITEMS.ITM_TAX, IN_ITEMS.ITM_COUNTRY, " &
             " IN_ITEMS.ITM_DISCOUNT, IN_ITEMS.ITM_NOTES, IN_ITEMS.CREATED_DATE, IN_ITEMS.MODIFIED_DATE, IN_ITEMS.CREATED_USER, " &
             " IN_ITEMS.MODIFIED_USER, IN_ITEMS.ITM_CARTON,GetBranchQTY(" & BranchNo & ",IN_ITEMS.ITM_CODE) AS ITM_QTYONHAND , IN_BRANCH_ITEMS.IB_ITEMSTOP, IN_ITEMS_STATUS.IS_DESCR " &
             " FROM  IN_ITEMS_STATUS RIGHT OUTER JOIN IN_BRANCH_ITEMS ON IN_ITEMS_STATUS.IS_CODE = IN_BRANCH_ITEMS.IB_ITEMSTOP RIGHT OUTER JOIN IN_ITEMS ON IN_BRANCH_ITEMS.IB_ITEM = IN_ITEMS.ITM_CODE "
        '" LEFT OUTER JOIN IN_STORES_ITEMS_UNITS ON IN_ITEMS.ITM_CODE = IN_STORES_ITEMS_UNITS.IU_ITEM "

        DV1.Tag = MsgSelect '& Filter
        'Msg &= Filter & " AND RowNum Between (" & (TblItems.Rows.Count + 1).ToString() & " AND " & (TblItems.Rows.Count + 500).ToString & ")"
        GlobalFilter = Filter
        If Filter <> "" Then
            Msg = MsgSelect '& " AND " & GlobalFilter & "" '& " Where RowNum Between 1 AND 500 AND " & GlobalFilter & ""
        Else
            Msg = MsgSelect '& " Where RowNum Between 1 AND 500"
        End If

        'GroupFilter = " GROUP BY IN_ITEMS.ITM_CODE, IN_ITEMS.ITM_TYPE, IN_ITEMS.ITM_CODE_OLD, IN_ITEMS.ITM_NAME, IN_ITEMS.ITM_NAME_EN, " & _
        '             " IN_ITEMS.ITM_NAME_SHORT, IN_ITEMS.ITM_UNIT , IN_ITEMS.ITM_CLASS,  " & _
        '             " IN_ITEMS.ITM_STOP , IN_ITEMS.ITM_QTY,  IN_ITEMS.ITM_QTYDAMAGE, " & _
        '             " IN_BRANCH_ITEMS.IB_ITEM_PRICE, IN_ITEMS.ITM_COST, IN_ITEMS.ITM_TAX, IN_ITEMS.ITM_COUNTRY, " & _
        '             " IN_ITEMS.ITM_DISCOUNT, IN_ITEMS.ITM_NOTES, IN_ITEMS.CREATED_DATE, IN_ITEMS.MODIFIED_DATE, IN_ITEMS.CREATED_USER, " & _
        '             " IN_ITEMS.MODIFIED_USER, IN_ITEMS.ITM_CARTON , IN_BRANCH_ITEMS.IB_BRANCHNO "

        If QtyFilter = True Then
            If GlobalFilter <> "" Then
                MsgG = " Where GetBranchQTY(IN_BRANCH_ITEMS.IB_BRANCHNO,IN_ITEMS.ITM_CODE)<>0 AND IN_BRANCH_ITEMS.IB_BRANCHNO=" & BranchNo & " AND length(ITM_CODE)>5 AND " & GlobalFilter
                'MsgG = " Where GetBranchQTY(IN_BRANCH_ITEMS.IB_BRANCHNO,IN_ITEMS.ITM_CODE)<>0  " & GlobalFilter
            Else
                MsgG = " Where GetBranchQTY(IN_BRANCH_ITEMS.IB_BRANCHNO,IN_ITEMS.ITM_CODE)<>0 AND GetBranchNo(IN_STORES_ITEMS_UNITS.IU_Store)=" & BranchNo & " AND length(ITM_CODE)>5 AND IN_BRANCH_ITEMS.IB_BRANCHNO=" & BranchNo
                'MsgG = " Where GetBranchQTY(IN_BRANCH_ITEMS.IB_BRANCHNO,IN_ITEMS.ITM_CODE)<>0 "
            End If
        Else
            MsgG = " Where IN_BRANCH_ITEMS.IB_BRANCHNO=" & BranchNo & " AND length(ITM_CODE)>5 AND " & GlobalFilter
            'MsgG = " Where " & GlobalFilter
        End If

        'mezo
        'MsgSelect = MsgSelect & " And IN_ITEMS.ITM_QTYONHAND <> 0"

        Msg &= GroupFilter & MsgG & "   Order By ITM_CODE"


        'TblItems = Do_Reader(Msg, constr)

        AshDll.OpenLocalConn()
        ' TblItems = MyRemote.GetDataInventory(Msg, "In_ITEMS")
        TblItems = AshDll.GetOledDt(Msg, "In_ITEMS")


        'TblItems = MyRemote.GetDataInventory(Msg, "In_ITEMS") ' SelectItemsSep(Msg, 0, 100000) ' & " AND RowNum<=" & newRowNeeded)
        'TblItems = New DataTable("IN_Items")
        'PopulateGrid(Msg)
        Dim Col1 As New DataColumn("TotalPrice")
        Col1.DataType = System.Type.GetType("System.Double")
        Col1.Expression = "(ITM_QTYONHAND*ITM_PRICE)"
        'Col1.ColumnMapping = "TotalPrice"
        Col1.DefaultValue = 0
        TblItems.Columns.Add(Col1)

        ItemsCount = MyRemote.GetCountInventory(MsgCount & GroupFilter & MsgG)
        If Not (TblItems Is Nothing) Then
            RemoveHandler TblItems.RowChanged, AddressOf RowChanged
        End If
        DVTbl = TblItems.DefaultView

        DV1.AutoGenerateColumns = False
        DV1.DataSource = DVTbl 'TblItems
        BindControls()
        lbl_CountSerachToolStrip.Text = Me.BindingContext(DVTbl).Count  'Tbl.Rows.Count
        If Me.BindingContext(TblItems).Count = 0 Then
            lbl_CountSerachToolStrip.Text = 0
            txtCurRowToolStrip.Text = 0
            Me.NextToolStripButton.Enabled = False
            Me.MovePrevStripButton.Enabled = False
            Me.FirstToolStripButton.Enabled = False
            Me.LastToolStripButton.Enabled = False
        ElseIf Me.BindingContext(TblItems).Count = 1 Then
            lbl_CountSerachToolStrip.Text = 1
            txtCurRowToolStrip.Text = 1
            Me.NextToolStripButton.Enabled = False
            Me.MovePrevStripButton.Enabled = False
            Me.FirstToolStripButton.Enabled = False
            Me.LastToolStripButton.Enabled = False
        Else
            Me.BindingContext(DVTbl).Position = 0
            txtCurRowToolStrip.Text = Me.BindingContext(DVTbl).Position + 1
        End If

        AddHandler TblItems.RowChanged, AddressOf RowChanged
        AddHandler MyDllAll.GetNextBuffer, AddressOf NextBuffer
        LblRecorCount.Text = DVTbl.Count.ToString()
        Me.StatusStrip1.Refresh()
        'Me.TabItemsDetails.Refresh()
        'MyDllAll.NextBuffer()
        NextBuffer()
    End Sub

    'RamiRoosan
    Public Function Get_ITM_Stop5(ByVal Filter As String) As DataTable
        Dim MyDll As New Inventory.Items()
        Dim Msg As String
        Dim MsgG As String

        If Not (TblItems Is Nothing) Then
            TblItems.Rows.Clear()
        End If

        MsgSelect = "SELECT  IN_ITEMS.ITM_CODE ,IN_ITEMS_UPC.IB_UPC FROM  IN_ITEMS_STATUS RIGHT OUTER JOIN IN_BRANCH_ITEMS ON IN_ITEMS_STATUS.IS_CODE = IN_BRANCH_ITEMS.IB_ITEMSTOP RIGHT OUTER JOIN IN_ITEMS ON IN_BRANCH_ITEMS.IB_ITEM = IN_ITEMS.ITM_CODE RIGHT OUTER JOIN IN_ITEMS_UPC ON IN_ITEMS_UPC.IB_ITEM	 = IN_ITEMS.ITM_CODE "
        GlobalFilter = "IN_BRANCH_ITEMS.IB_ITEMSTOP=5"
        Msg = MsgSelect

        MsgG = " Where IN_BRANCH_ITEMS.IB_BRANCHNO=" & BranchNo & " AND " & GlobalFilter
        Msg &= MsgG & "   Order By ITM_CODE"

        'TblItems = MyRemote.GetDataInventory(Msg, "In_ITEMS")
        ' Ash.Saw
        AshDll.OpenLocalConn()
        TblItems = AshDll.GetOledDt(Msg, "In_ITEMS")
        Return TblItems
    End Function


    Sub FillData()
        If conn.State = ConnectionState.Closed Then conn.Open()


        Dim dr As OleDb.OleDbDataReader

        Dim command As OleDb.OleDbCommand
        command = New OleDb.OleDbCommand("SELECT * FROM Primary_Var order by sys_num", conn)
        command.Connection = conn
        dr = command.ExecuteReader()
        While (dr.Read())
            Dim StrNewRecord(3) As String
            StrNewRecord(0) = dr(0).ToString
            StrNewRecord(1) = dr(1).ToString
            'StrNewRecord(2) = dr(2).ToString


            'Dim LItem As New ListViewItem(StrNewRecord)
            'ListView2.Items.Add(LItem)
        End While
        'Catch
        '    'MessageBox.Show("" & Me.ComboBox1.Text & " Account Does Not Exist", "User Management", MessageBoxButtons.OK, MessageBoxIcon.Error)
        'End Try
        Try
            dr.Close()
        Catch
        End Try

    End Sub

    Private Sub RefList03062008(ByVal Filter As String, Optional ByVal QtyFilter As Boolean = False)
        Dim MyDll As New Inventory.Items()
        Dim Msg As String
        Dim MsgG As String

        If Not (TblItems Is Nothing) Then
            TblItems.Rows.Clear()
        End If
        'DV1.Tag = Filter
        MsgCount = "SELECT  Count(*) " &
                     " FROM IN_ITEMS " &
                     " LEFT OUTER JOIN " &
                     " IN_STORES_ITEMS_UNITS ON IN_ITEMS.ITM_CODE = IN_STORES_ITEMS_UNITS.IU_ITEM LEFT OUTER JOIN" &
                     " IN_BRANCH_ITEMS ON IN_ITEMS.ITM_CODE = IN_BRANCH_ITEMS.IB_ITEM LEFT OUTER JOIN " &
                     " IN_UNITS ON IN_ITEMS.ITM_UNIT = IN_UNITS.UNI_CODE LEFT OUTER JOIN " &
                     " IN_COUNTRY ON IN_ITEMS.ITM_COUNTRY = IN_COUNTRY.COU_CODE LEFT OUTER JOIN " &
                     " IN_CLASSIFICATION ON IN_ITEMS.ITM_CLASS = IN_CLASSIFICATION.CLASS_CODE LEFT OUTER JOIN " &
                     " IN_ITEMS_STATUS ON IN_ITEMS_STATUS.IS_CODE = IN_ITEMS.ITM_STOP "

        'MsgSelect = "SELECT  IN_ITEMS.ITM_TYPE, IN_ITEMS.ITM_CODE, IN_ITEMS.ITM_CODE_OLD, IN_ITEMS.ITM_NAME, IN_ITEMS.ITM_NAME_EN, " & _
        '             " IN_ITEMS.ITM_NAME_SHORT, IN_ITEMS.ITM_UNIT, IN_UNITS.UNI_DESCR, IN_ITEMS.ITM_CLASS, IN_CLASSIFICATION.CLASS_DESCR, " & _
        '             " IN_ITEMS.ITM_STOP, IN_ITEMS_STATUS.IS_DESCR, IN_ITEMS.ITM_QTY, IN_ITEMS.ITM_QTYDAMAGE, " & _
        '             " IN_BRANCH_ITEMS.IB_ITEM_PRICE AS ITM_PRICE, IN_ITEMS.ITM_COST, IN_ITEMS.ITM_TAX, IN_ITEMS.ITM_COUNTRY, IN_COUNTRY.COU_DESCR, " & _
        '             " IN_ITEMS.ITM_DISCOUNT, IN_ITEMS.ITM_NOTES, IN_ITEMS.CREATED_DATE, IN_ITEMS.MODIFIED_DATE, IN_ITEMS.CREATED_USER, " & _
        '             " IN_ITEMS.MODIFIED_USER, IN_ITEMS.ITM_CARTON, SUM(nvl(IN_STORES_ITEMS_UNITS.IU_ITEMQTY,0)) AS ITM_QTYONHAND,sum(IN_STORES_ITEMS_UNITS.IU_ITEMQTY*IN_BRANCH_ITEMS.IB_ITEM_PRICE) as TotalPrice  " & _
        '             " FROM IN_ITEMS " & _
        '             " LEFT OUTER JOIN " & _
        '             " IN_STORES_ITEMS_UNITS ON IN_ITEMS.ITM_CODE = IN_STORES_ITEMS_UNITS.IU_ITEM LEFT OUTER JOIN" & _
        '             " IN_BRANCH_ITEMS ON IN_ITEMS.ITM_CODE = IN_BRANCH_ITEMS.IB_ITEM LEFT OUTER JOIN " & _
        '             " IN_UNITS ON IN_ITEMS.ITM_UNIT = IN_UNITS.UNI_CODE LEFT OUTER JOIN " & _
        '             " IN_COUNTRY ON IN_ITEMS.ITM_COUNTRY = IN_COUNTRY.COU_CODE LEFT OUTER JOIN " & _
        '             " IN_CLASSIFICATION ON IN_ITEMS.ITM_CLASS = IN_CLASSIFICATION.CLASS_CODE LEFT OUTER JOIN " & _
        '             " IN_ITEMS_STATUS ON IN_ITEMS_STATUS.IS_CODE = IN_ITEMS.ITM_STOP "

        MsgSelect = "SELECT  IN_ITEMS.ITM_TYPE, IN_ITEMS.ITM_CODE, IN_ITEMS.ITM_NAME, IN_ITEMS.ITM_NAME_EN, " &
             " IN_ITEMS.ITM_NAME_SHORT, IN_ITEMS.ITM_UNIT , IN_ITEMS.ITM_CLASS,  " &
             " IN_ITEMS.ITM_STOP, IN_ITEMS.ITM_QTY, IN_ITEMS.ITM_QTYDAMAGE, " &
             " IN_BRANCH_ITEMS.IB_ITEM_PRICE AS ITM_PRICE, IN_ITEMS.ITM_COST, IN_ITEMS.ITM_TAX, IN_ITEMS.ITM_COUNTRY, " &
             " IN_ITEMS.ITM_DISCOUNT, IN_ITEMS.ITM_NOTES, IN_ITEMS.CREATED_DATE, IN_ITEMS.MODIFIED_DATE, IN_ITEMS.CREATED_USER, " &
             " IN_ITEMS.MODIFIED_USER, IN_ITEMS.ITM_CARTON,IN_BRANCH_ITEMS.IB_ITEMQTYONHAND AS ITM_QTYONHAND " &
             " FROM IN_ITEMS " &
             " LEFT OUTER JOIN IN_BRANCH_ITEMS ON IN_ITEMS.ITM_CODE = IN_BRANCH_ITEMS.IB_ITEM "
        '" LEFT OUTER JOIN IN_STORES_ITEMS_UNITS ON IN_ITEMS.ITM_CODE = IN_STORES_ITEMS_UNITS.IU_ITEM "
        'GetBranchQTY(" & BranchNo & ",IN_ITEMS.ITM_CODE) AS ITM_QTYONHAND  " & _
        DV1.Tag = MsgSelect '& Filter
        'Msg &= Filter & " AND RowNum Between (" & (TblItems.Rows.Count + 1).ToString() & " AND " & (TblItems.Rows.Count + 500).ToString & ")"
        GlobalFilter = Filter
        If Filter <> "" Then
            Msg = MsgSelect '& " AND " & GlobalFilter & "" '& " Where RowNum Between 1 AND 500 AND " & GlobalFilter & ""
        Else
            Msg = MsgSelect '& " Where RowNum Between 1 AND 500"
        End If

        'GroupFilter = " GROUP BY IN_ITEMS.ITM_CODE, IN_ITEMS.ITM_TYPE, IN_ITEMS.ITM_CODE_OLD, IN_ITEMS.ITM_NAME, IN_ITEMS.ITM_NAME_EN, " & _
        '             " IN_ITEMS.ITM_NAME_SHORT, IN_ITEMS.ITM_UNIT , IN_ITEMS.ITM_CLASS,  " & _
        '             " IN_ITEMS.ITM_STOP , IN_ITEMS.ITM_QTY,  IN_ITEMS.ITM_QTYDAMAGE, " & _
        '             " IN_BRANCH_ITEMS.IB_ITEM_PRICE, IN_ITEMS.ITM_COST, IN_ITEMS.ITM_TAX, IN_ITEMS.ITM_COUNTRY, " & _
        '             " IN_ITEMS.ITM_DISCOUNT, IN_ITEMS.ITM_NOTES, IN_ITEMS.CREATED_DATE, IN_ITEMS.MODIFIED_DATE, IN_ITEMS.CREATED_USER, " & _
        '             " IN_ITEMS.MODIFIED_USER, IN_ITEMS.ITM_CARTON , IN_BRANCH_ITEMS.IB_BRANCHNO "

        If QtyFilter = True Then
            If GlobalFilter <> "" Then
                MsgG = " Where IN_BRANCH_ITEMS.IB_ITEMQTYONHAND<>0 AND IN_BRANCH_ITEMS.IB_BRANCHNO=" & BranchNo & " AND " & GlobalFilter
                'MsgG = " Where GetBranchQTY(IN_BRANCH_ITEMS.IB_BRANCHNO,IN_ITEMS.ITM_CODE)<>0  " & GlobalFilter
            Else
                MsgG = " Where IN_BRANCH_ITEMS.IB_ITEMQTYONHAND<>0 AND GetBranchNo(IN_STORES_ITEMS_UNITS.IU_Store)=" & BranchNo & " AND IN_BRANCH_ITEMS.IB_BRANCHNO=" & BranchNo
                'MsgG = " Where GetBranchQTY(IN_BRANCH_ITEMS.IB_BRANCHNO,IN_ITEMS.ITM_CODE)<>0 "
            End If
        Else
            MsgG = " Where IN_BRANCH_ITEMS.IB_BRANCHNO=" & BranchNo & " AND " & GlobalFilter
            'MsgG = " Where " & GlobalFilter
        End If

        Msg &= GroupFilter & MsgG & " Order By ITM_CODE"


        TblItems = MyDll.SelectItemsSep(Msg, 0, 100000) ' & " AND RowNum<=" & newRowNeeded)
        'TblItems = New DataTable("IN_Items")
        'PopulateGrid(Msg)
        Dim Col1 As New DataColumn("TotalPrice")
        Col1.DataType = System.Type.GetType("System.Double")
        Col1.Expression = "(ITM_QTYONHAND*ITM_PRICE)"
        'Col1.ColumnMapping = "TotalPrice"
        Col1.DefaultValue = 0
        TblItems.Columns.Add(Col1)

        ItemsCount = MyRemote.GetCountInventory(MsgCount & GroupFilter & MsgG)
        If Not (TblItems Is Nothing) Then
            RemoveHandler TblItems.RowChanged, AddressOf RowChanged
        End If
        DVTbl = TblItems.DefaultView
        DV1.DataSource = DVTbl 'TblItems
        BindControls()
        lbl_CountSerachToolStrip.Text = Me.BindingContext(DVTbl).Count  'Tbl.Rows.Count
        If Me.BindingContext(TblItems).Count = 0 Then
            lbl_CountSerachToolStrip.Text = 0
            txtCurRowToolStrip.Text = 0
            Me.NextToolStripButton.Enabled = False
            Me.MovePrevStripButton.Enabled = False
            Me.FirstToolStripButton.Enabled = False
            Me.LastToolStripButton.Enabled = False
        ElseIf Me.BindingContext(TblItems).Count = 1 Then
            lbl_CountSerachToolStrip.Text = 1
            txtCurRowToolStrip.Text = 1
            Me.NextToolStripButton.Enabled = False
            Me.MovePrevStripButton.Enabled = False
            Me.FirstToolStripButton.Enabled = False
            Me.LastToolStripButton.Enabled = False
        Else
            Me.BindingContext(DVTbl).Position = 0
            txtCurRowToolStrip.Text = Me.BindingContext(DVTbl).Position + 1
        End If

        AddHandler TblItems.RowChanged, AddressOf RowChanged
        AddHandler MyDllAll.GetNextBuffer, AddressOf NextBuffer
        LblRecorCount.Text = DVTbl.Count.ToString()
        Me.StatusStrip1.Refresh()
        'Me.TabItemsDetails.Refresh()
        'MyDllAll.NextBuffer()
        NextBuffer()
    End Sub

    Dim NewITM As Boolean = False

    Private Sub BtnAdd_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnAdd.Click
        If BtnAdd.Enabled = False Then Exit Sub
        If BtnAdd.Visible = False Then Exit Sub
        Txt_ITM_CODE.Enabled = False
        Txt_ITM_NAME.Enabled = False
        BtnCartonList.Enabled = False
        BtnCountryList.Enabled = False
        BtnSTOPList.Enabled = False
        BtnCountryList.Enabled = False
        Txt_ITM_NAME_EN.Enabled = False
        Txt_ITM_NAME_SHORT.Enabled = False
        Txt_ITM_UNIT.Enabled = False
        Txt_ITM_Carton.Enabled = False
        Txt_ITM_COUNTRY.Enabled = False
        Txt_ITM_STOP.Enabled = False
        Txt_ITM_PRICE.Enabled = False
        Txt_IC_ITEM_MAXQTYSALE.Enabled = True
        Txt_ITM_TAX.Enabled = False

        NewITM = True
        TXT_BARCODE11.Text = ""
        Txt_ITM_CODE.Text = ""
        Txt_ITM_NAME.Text = ""
        TXT_ITM_CLASS.Text = ""
        Txt_ITM_UNIT.Text = ""
        Txt_ITM_COUNTRY.Text = ""
        Txt_ITM_STOP.Text = "0"

        Txt_ITM_TAX.Text = "0"
        Txt_ITM_NAME_EN.Text = ""
        Txt_ITM_NAME_SHORT.Text = ""
        Txt_ITM_NOTES.Text = ""
        Txt_ITM_PRICE.Text = "0.000"

        TabControl2.SelectedIndex = DisplayIndex
        DVTbl.RowFilter = ""
        AddList()
        BtnSave.Enabled = True
        TabControl2.SelectedTab = TabItemsDetails
        TabItemsDetails.Select()
        Txt_ITM_CODE.Select()
        TXT_BARCODE11.Focus()
        'Select Case TabControl2.SelectedTab.Name.ToUpper()
        '    Case TabItemsList.Name.ToUpper() : AddList()
        '    Case TabItemsDetails.Name.ToUpper()
        '        AddList()
        '        MySave = False
        '        TabControl1.SelectedTab = TabItemsDetails
        'End Select
        BtnCancel.Visible = True
        'btn_TO.Visible = True
        'btn_TO.Enabled = True
        BtnAdd.Enabled = False
        BtnQuery.Enabled = False
        BtnForm.Enabled = False
        BtnDelete.Enabled = False
        BtnList.Visible = False
        Btn_BranchPrice.Enabled = False
        Btn_Item_StoreQTY.Enabled = False
        NavigateToolStrip.Enabled = False
        txtCurRowToolStrip.Text = DVTbl.Count.ToString()
        ToolStripQuantities.Enabled = False

        'RefreshNavigate()
        ValidateItem = True
        TblBarcodes.Clear()
    End Sub

    Private Sub RefreshNavigate()
        Dim Cur As Int32 = Me.BindingContext(TblItems).Position + 1  'Val(txtCurRowToolStrip.Text)
        txtCurRowToolStrip.Text = "0"
        lbl_CountSerachToolStrip.Text = Me.BindingContext(TblItems).Count
        txtCurRowToolStrip.Text = Cur.ToString()

    End Sub

    Private Sub AddList()
        Dim rr As DataRow
        'Dim rr As DataGridViewRow
        Dim MyDllI As New Inventory.Items()

        TabControl2.SelectedTab = TabItemsList
        If TabControl2.SelectedTab.Name.ToUpper() <> TabItemsList.Name.ToUpper Then Exit Sub
        DV1.Select()
        DV1.Focus()
        DV1.ClearSelection()
        'rr = DV1.Rows.Add() ' DataGridViewRow()
        DV1.AllowUserToAddRows = True
        'rr = TblItems.NewRow
        'TblItems.Rows.Add(rr)
        Dim RV As DataRowView = DVTbl.AddNew

        'DV1.Rows.Add()
        DV1.AllowUserToAddRows = False

        DV1.Item(Txt_ITM_CODE.Tag, DVTbl.Count - 1).Selected = True
        'DV1.Item(Txt_ITM_CODE.Tag, DV1.NewRowIndex - 1).Selected = True
        'rr = TblItems.NewRow
        'TblItems.Rows.Add(rr)
        'rr = DV1.Rows.Insert(DV1.NewRowIndex, 1)
        'DV1.Rows.Add(rr)

        If DV1.CurrentCell.RowIndex <> DV1.NewRowIndex Then
            'rr = TblItems.NewRow
            'TblItems.Rows.Add(rr)
            'DV1.Item(Txt_ITM_CODE.Tag, DV1.NewRowIndex - 1).Selected = True
        Else
            DV1.Item(Txt_ITM_CODE.Tag, DV1.NewRowIndex).Selected = True
        End If
        GetUPCs()
        DV1.AllowUserToAddRows = False
        BtnQuery.Enabled = False
    End Sub
    Private Sub SaveList()
        Dim CurIndex As Int32 = DV1.CurrentCell.RowIndex
        Dim Tbl As DataTable = TblItems.GetChanges()
        If CurIndex = 0 Then

            'DV1.Item(Txt_ITM_CODE.Tag, DV1.NewRowIndex).Selected = True
            DV1.Item(Txt_ITM_CODE.Tag, CurIndex).Selected = True
        Else
            DV1.Item(Txt_ITM_CODE.Tag, 0).Selected = True
            DV1.Item(Txt_ITM_CODE.Tag, CurIndex).Selected = True
        End If
        'SaveData(DV1.Rows(DV1.CurrentCell.RowIndex))
        TabControl2.Focus()
        DV1.Select()
        RefreshNavigate()
    End Sub

    Private Sub BtnSave_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnSave.Click
        Txt_ITM_CODE.Focus()
        Txt_ITM_CODE.SelectAll()
        If BtnSave.Enabled = False Then Exit Sub
        If DVUPC.Rows.Count - 1 = 0 Then
            ShowMsg("«·—Ã«¡ ≈œŒ«· «·»‹«—ﬂ‹Êœ", 0, MessageBoxButtons.OK)
            Exit Sub
            DVUPC.Focus()
        End If
        TXT_ITM_CLASS.Text = "1.1.1.1"

        '7afi

        'If MyDll.BranchNumber = 1 Then
        '    If destenationM.Count = 0 Then ShowMsg("!!! «·—Ã‹«¡  ÕœÌ‹œ «·ÃÂ‹…", 0) : Exit Sub
        'End If

        SaveAll()
        Count_ITMCODE_BYUPC = 0
        Count_UPC = 0
        BtnForm.Visible = True
        BtnForm.Enabled = True
        'BtnList.Visible = False
        ShowMsg(" „ «·«‰ Â«¡ „‰ Õ›Ÿ «·»Ì«‰« ", 0, MessageBoxButtons.OK)
        TXT_BARCODE11.Text = ""
        destenationM.Clear()
        'NewITM = False
        DisplayList()








        BtnSave.Enabled = True
        Txt_ITM_CODE.Enabled = False
        Txt_ITM_NAME.Enabled = False
        BtnCartonList.Enabled = False
        BtnCountryList.Enabled = False
        BtnSTOPList.Enabled = False
        BtnCountryList.Enabled = False
        Txt_ITM_NAME_EN.Enabled = False
        Txt_ITM_NAME_SHORT.Enabled = False
        Txt_ITM_UNIT.Enabled = False
        Txt_ITM_Carton.Enabled = False
        Txt_ITM_COUNTRY.Enabled = False
        Txt_ITM_STOP.Enabled = False
        Txt_ITM_PRICE.Enabled = False
        Txt_IC_ITEM_MAXQTYSALE.Enabled = True
        Txt_ITM_TAX.Enabled = False

        NewITM = True
        TXT_BARCODE11.Text = ""
        Txt_ITM_CODE.Text = ""
        Txt_ITM_NAME.Text = ""
        TXT_ITM_CLASS.Text = ""
        Txt_ITM_UNIT.Text = ""
        Txt_ITM_COUNTRY.Text = ""
        Txt_ITM_STOP.Text = "0"

        Txt_ITM_TAX.Text = "0"
        Txt_ITM_NAME_EN.Text = ""
        Txt_ITM_NAME_SHORT.Text = ""
        Txt_ITM_NOTES.Text = ""
        Txt_ITM_PRICE.Text = "0.000"


        BtnCancel.Visible = True

        '' BtnAdd.Enabled = True
        BtnQuery.Enabled = True
        ' 'BtnForm.Enabled = True
        ''BtnDelete.Enabled = True
        BtnList.Visible = True
        Btn_BranchPrice.Enabled = True
        Btn_Item_StoreQTY.Enabled = True
        NavigateToolStrip.Enabled = True
        txtCurRowToolStrip.Text = DVTbl.Count.ToString()
        ToolStripQuantities.Enabled = True

        'RefreshNavigate()
        ValidateItem = True
        TblBarcodes.Clear()
    End Sub
    Private Sub SaveCartons()
        Dim Tbl As DataTable
        If Val(Txt_ITM_Carton.Text) = 0 Then Exit Sub
        Dim Msg As String = "Select Count(*) from IN_ITEMS_Cartons Where ICS_ITEM='" & Txt_ITM_CODE.Text.Trim & "' AND ICS_Code=" & Val(Txt_ITM_Carton.Text) & ""
        Dim MyCount As Int32 = MyDll.GetCountInventory(Msg)
        If MyCount = 0 Then
            Msg = "Insert Into IN_ITEMS_Cartons (ICS_ITEM,ICS_Code) Values('" & Txt_ITM_CODE.Text.Trim & "'," & Txt_ITM_Carton.Text & ")"
            '7afi
            'If MyDll.BranchNumber = 1 Then
            '    MyDll.DoCommandInventory(MyDll.UserName,Msg)

            '    Dim getFK_index As String = "select max(TRANSID) FROM IN_ITEMS_Cartons_LOG"
            '    Dim dt As DataTable = DO_Search(getFK_index, constr)
            '    Dim j As Integer
            '    For j = 0 To destenationM.Count - 1
            '        Dim ins_upc As String = "insert into in_midian(MARKET_ID,FK_INDEX,TBL_NAME) values(" & destenationM(j) & "," & dt.Rows(0).Item(0) & ",'IN_ITEMS_Cartons')"
            '        Do_SQL(ins_upc, constr)
            '    Next
            'End If
        End If
    End Sub
    Private Sub SaveAll()
        If BtnSave.Enabled = False Then Exit Sub
        If BtnSave.Visible = False Then Exit Sub
        Dim Tbl As DataTable

        '·«÷«›… »«—ﬂÊœ ›Ì Õ«· ﬂ«‰  «·„«œ… „ÊÃÊœ… 
        If Count_ITMCODE_BYUPC <> Count_UPC And (ITMCODE_BYUPC <> "0" Or ITMCODE_BYITMCODE <> "0") Then
            SaveUPCs()
        End If
        '· ⁄œÌ· —ﬁ„ „«œ… ›Ì Õ«· ﬂ«‰  «·„«œ… „ÊÃÊœ… »—ﬁ„ Œÿ√
        If ITMCODE_BYITMCODE = "0" And ITMCODE_BYUPC <> "0" Then


            If UpdateDataItem() = True Then

                UpdateBranchDetails()
                UpdateUPCs()
                SaveCartons()
                'Tbl = DVTbl.Table.GetChanges()
                ''Tbl = TblItems.GetChanges()
                'If Not (Tbl Is Nothing) Then
                '    'TblItems.AcceptChanges()
                '    DVTbl.Table.AcceptChanges()
                'End If
            End If

            '· ⁄œÌ· —ﬁ„ „«œ… ›Ì Õ«· ﬂ«‰  «·„«œ… „ÊÃÊœ… »—ﬁ„ Œÿ√
        ElseIf ITMCODE_BYITMCODE <> "0" And ITMCODE_BYUPC <> "0" Or ITMCODE_BYITMCODE <> ITMCODE_BYUPC Then


            If UpdateDataItem() = True Then

                UpdateBranchDetails()
                UpdateUPCs()
                SaveCartons()
                'Tbl = DVTbl.Table.GetChanges()
                ''Tbl = TblItems.GetChanges()
                'If Not (Tbl Is Nothing) Then
                '    'TblItems.AcceptChanges()
                '    DVTbl.Table.AcceptChanges()
                'End If
            End If

        End If

        If (ITMCODE_BYITMCODE = "0" And ITMCODE_BYUPC = "0") And (Count_ITMCODE_BYUPC > 0) Then
            SaveUPCs()
            If UpdateDataItem() = True Then

                UpdateBranchDetails()
                UpdateUPCs()
                SaveCartons()
                'Tbl = DVTbl.Table.GetChanges()
                ''Tbl = TblItems.GetChanges()
                'If Not (Tbl Is Nothing) Then
                '    'TblItems.AcceptChanges()
                '    DVTbl.Table.AcceptChanges()
                'End If
            End If
        End If

        '«÷«›… „«œ… ÃœÌœ…
        If ITMCODE_BYITMCODE = "0" And ITMCODE_BYUPC = "0" And Count_ITMCODE_BYUPC = 0 Then
            If InsertDataItem() = True Then
                SaveBranchDetail()
                SaveUPCs()
                SaveCartons()
                ValidateItem = False
                BtnList.Visible = True
                Tbl = DVTbl.Table.GetChanges()
                If Not (Tbl Is Nothing) Then
                    DVTbl.Table.AcceptChanges()
                    BtnCancel.Visible = False
                    DisplayList()
                    TabControl2.SelectedTab = TabItemsList
                End If
                'ValidateItem = False
                'BtnList.Visible = True
            End If

        End If







        'Dim Dr As DataRow = DVTbl(DV1.CurrentCell.RowIndex).Row
        'If Dr.HasVersion(DataRowVersion.Original) = True Then
        '    If ShowMsg("Â· √‰  „ √ﬂœ „‰ «· ⁄œÌ·ø", 0, MessageBoxButtons.YesNo) = Windows.Forms.DialogResult.Yes Then



        '    End If
        'Else


        'End If




        '7afi

        'If MyDll.BranchNumber = 1 Then
        '    Dim getFK_index As String = "select max(TRANSID) FROM IN_ITEMS_LOG"
        '    Dim dt As DataTable = DO_Search(getFK_index, constr)
        '    Dim j As Integer
        '    For j = 0 To destenationM.Count - 1
        '        Dim ins_upc As String = "insert into in_midian(MARKET_ID,FK_INDEX,TBL_NAME) values(" & destenationM(j) & "," & dt.Rows(0).Item(0) & ",'IN_ITEMS')"
        '  Do_SQL(ins_upc, constr)
        '    Next
        'End If
    End Sub
    Private Sub BtnQuery_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnQuery.Click
        If BtnQuery.Enabled = False Then Exit Sub
        If BtnQuery.Visible = False Then Exit Sub
        TXT_BARCODE11.Text = ""
        TabControl1.SelectedTab = TabQuery
    End Sub

    Private Sub BtnSearch_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnSearch.Click
        If BtnSearch.Enabled = False Then Exit Sub
        If BtnSearch.Visible = False Then Exit Sub

        DoSearch()
    End Sub

    Private Sub DoSearch()
        Dim Pr1 As Double = Val(Txt_ITM_PRICE2.Text)
        Dim Pr2 As Double = Val(Txt_ITM_PRICE3.Text)

        Dim MsgBranch As New StringBuilder()
        Dim MsgBarCode As New StringBuilder()
        Dim Bool As Boolean = False
        MsgQ = New StringBuilder()
        MsgQ = MsgQ.Append("1=1")
        MsgBranch = MsgBranch.Append("Select COUNT(*) From In_Branch_Items Where  IB_ITEM=ITM_CODE AND IB_BranchNO=" & MyDll.BranchNumber.ToString())
        MsgBarCode = MsgBarCode.Append("Select COUNT(*) From IN_ITEMS_UPC Where IB_ITEM=ITM_CODE ")

        If Pr1 <> 0 And Pr2 <> 0 Then
            If Pr2 < Pr1 Then
                'Pr2 = Txt_ITM_PRICE2.Text
                Txt_ITM_PRICE3.Text = Pr1.ToString()
                Txt_ITM_PRICE2.Text = Pr2.ToString()
            End If
        End If
        '
        Pr1 = Val(Txt_IC_ITEM_MAXQTYSALE2.Text)
        Pr2 = Val(Txt_IC_ITEM_MAXQTYSALE3.Text)

        If Pr1 <> 0 And Pr2 <> 0 Then
            If Pr2 < Pr1 Then
                'Pr2 = Txt_ITM_PRICE2.Text
                Txt_IC_ITEM_MAXQTYSALE3.Text = Pr1.ToString()
                Txt_IC_ITEM_MAXQTYSALE2.Text = Pr2.ToString()
            End If
        End If

        If Txt_ITM_CODE2.Text.Replace("%", "") <> "" Then
            MsgQ = MsgQ.Append(" AND " & Txt_ITM_CODE2.Tag & " Like '" & Txt_ITM_CODE2.Text & "'")
        End If

        If Txt_ITM_NAME2.Text.Replace("%", "") <> "" Then
            MsgQ = MsgQ.Append(" AND " & Txt_ITM_NAME2.Tag & " Like '" & Txt_ITM_NAME2.Text & "'")
        End If

        If Txt_ITM_NAME_EN2.Text.Replace("%", "") <> "" Then
            MsgQ = MsgQ.Append(" AND " & Txt_ITM_NAME_EN2.Tag & " Like '" & Txt_ITM_NAME_EN2.Text & "'")
        End If

        If Txt_ITM_NAME_SHORT2.Text.Replace("%", "") <> "" Then
            MsgQ = MsgQ.Append(" AND " & Txt_ITM_NAME_SHORT2.Tag & " Like '" & Txt_ITM_NAME_SHORT2.Text & "'")
        End If

        If Txt_ITM_UNIT2.Text <> "" Then
            MsgQ = MsgQ.Append(" AND " & Txt_ITM_UNIT2.Tag & "='" & Txt_ITM_UNIT2.Text & "'")
        End If

        If TXT_ITM_CLASS2.Text <> "" Then
            MsgQ = MsgQ.Append(" AND " & TXT_ITM_CLASS2.Tag & "='" & TXT_ITM_CLASS2.Text & "'")
        End If

        If Txt_ITM_COUNTRY2.Text <> "" Then
            MsgQ = MsgQ.Append(" AND " & Txt_ITM_COUNTRY2.Tag & "='" & Txt_ITM_COUNTRY2.Text & "'")
        End If

        If Val(Txt_ITM_TAX2.Text) <> 0 Then
            MsgQ = MsgQ.Append(" AND " & Txt_ITM_TAX2.Tag & "=" & Txt_ITM_TAX2.Text & "")
        End If

        'If Txt_ITM_CODE2.Text.Replace("%", "") <> "" Then
        '    Bool = True
        '    MsgBranch = MsgBranch.Append(" AND IB_ITEM=ITM_CODE ")
        'End If

        If Val(Txt_ITM_STOP2.Text) <> 0 Then
            Bool = True
            MsgBranch = MsgBranch.Append(" AND IB_ITEMSTOP=" & Txt_ITM_STOP2.Text)
        End If

        If (Val(Txt_ITM_PRICE2.Text) <> 0) And (Val(Txt_ITM_PRICE3.Text) <> 0) Then
            Bool = True
            MsgBranch = MsgBranch.Append(" AND IB_ITEM_PRICE Between " & Txt_ITM_PRICE2.Text & " AND " & Txt_ITM_PRICE3.Text)
        ElseIf (Val(Txt_ITM_PRICE2.Text) <> 0) Then
            Bool = True
            MsgBranch = MsgBranch.Append(" AND IB_ITEM_PRICE=" & Txt_ITM_PRICE2.Text)
        ElseIf (Val(Txt_ITM_PRICE3.Text) <> 0) Then
            Bool = True
            MsgBranch = MsgBranch.Append(" AND IB_ITEM_PRICE=" & Txt_ITM_PRICE3.Text)
        End If

        'If Val(Txt_IC_ITEM_MAXQTYSALE2.Text) <> 0 Then
        'Bool = True
        'MsgBranch = MsgBranch.Append(" AND IB_ITEM_MAXQTYSALE=" & Txt_IC_ITEM_MAXQTYSALE2.Text)
        'End If

        If (Val(Txt_IC_ITEM_MAXQTYSALE2.Text) <> 0) And (Val(Txt_IC_ITEM_MAXQTYSALE3.Text) <> 0) Then
            Bool = True
            MsgBranch = MsgBranch.Append(" AND IB_ITEM_MAXQTYSALE Between " & Txt_IC_ITEM_MAXQTYSALE2.Text & " AND " & Txt_IC_ITEM_MAXQTYSALE3.Text)
        ElseIf (Val(Txt_IC_ITEM_MAXQTYSALE2.Text) <> 0) Then
            Bool = True
            MsgBranch = MsgBranch.Append(" AND IB_ITEM_MAXQTYSALE=" & Txt_IC_ITEM_MAXQTYSALE2.Text)
        ElseIf (Val(Txt_IC_ITEM_MAXQTYSALE3.Text) <> 0) Then
            Bool = True
            MsgBranch = MsgBranch.Append(" AND IB_ITEM_MAXQTYSALE=" & Txt_IC_ITEM_MAXQTYSALE3.Text)
        End If

        '
        '
        If Bool = True Then
            MsgQ = MsgQ.Append(" AND 0 NOT In (" & MsgBranch.ToString() & ")")
        End If

        Bool = False

        If Txt_Barcode.Text.Replace("%", "") <> "" Then
            Bool = True
            MsgBarCode = MsgBarCode.Append(" AND IB_UPC like '" & Txt_Barcode.Text & "'")
        End If

        If Bool = True Then
            MsgQ = MsgQ.Append(" AND 0 NOT in (" & MsgBarCode.ToString() & ")")
        End If

        If Txt_ITM_NOTES2.Text.Replace("%", "") <> "" Then
            MsgQ = MsgQ.Append(" AND " & Txt_ITM_NOTES2.Tag & " Like '" & Txt_ITM_NOTES2.Text & "'")
        End If

        RefList(MsgQ.ToString())
        TabControl1.SelectedTab = TabItems
        TabControl2.SelectedTab = TabItemsList
    End Sub

    'RamiRoosan
    Private Sub DoSearchBarcdoe()

        If Txt_BarcodeSearch.Text <> "" Then


            Dim MsgBranch As New StringBuilder()
            Dim MsgBarCode As New StringBuilder()
            Dim Bool As Boolean = False
            MsgQ = New StringBuilder()
            MsgQ = MsgQ.Append("1=1")
            MsgBranch = MsgBranch.Append("Select COUNT(*) From In_Branch_Items Where  IB_ITEM=ITM_CODE AND IB_BranchNO=" & MyDll.BranchNumber.ToString())
            MsgBarCode = MsgBarCode.Append("Select COUNT(*) From IN_ITEMS_UPC Where IB_ITEM=ITM_CODE ")


            If Txt_BarcodeSearch.Text.Replace("%", "") <> "" Then
                Bool = True
                MsgBarCode = MsgBarCode.Append(" AND IB_UPC like '" & Txt_BarcodeSearch.Text & "'")
            End If

            If Bool = True Then
                MsgQ = MsgQ.Append(" AND 0 NOT in (" & MsgBarCode.ToString() & ")")
            End If


            'If Txt_BarcodeSearch.Text.Replace("%", "") <> "" Then
            '    Bool = True
            '    MsgBarCode = MsgBarCode.Append(" AND IB_UPC like '%' || " & Txt_BarcodeSearch.Text & "|| '%'")
            'End If

            'If Bool = True Then
            '    MsgQ = MsgQ.Append(" AND 0 NOT in (" & MsgBarCode.ToString() & ")")
            'End If



            RefList(MsgQ.ToString())
            TabControl1.SelectedTab = TabItems
            TabControl2.SelectedTab = TabItemsList
        Else
            Frm_wait.Show()
            Frm_wait.Refresh()
            Dim MsgBranch As New StringBuilder()
            Dim MsgBarCode As New StringBuilder()
            Dim Bool As Boolean = False
            MsgQ = New StringBuilder()
            MsgQ = MsgQ.Append("1=1")
            MsgBranch = MsgBranch.Append("Select COUNT(*) From In_Branch_Items Where  IB_ITEM=ITM_CODE AND IB_BranchNO=" & MyDll.BranchNumber.ToString())
            MsgBarCode = MsgBarCode.Append("Select COUNT(*) From IN_ITEMS_UPC Where IB_ITEM=ITM_CODE ")
            RefList(MsgQ.ToString())
            TabControl1.SelectedTab = TabItems
            TabControl2.SelectedTab = TabItemsList
            Frm_wait.Dispose()
        End If

    End Sub
    Private Sub BtnList_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnList.Click
        TXT_BARCODE11.Text = ""
        DisplayList()
    End Sub
    Private Sub DisplayItemStoreQty()
        If TabControl2.SelectedTab.Name.ToUpper = TabItemStoreQTY.Name.ToUpper() Then Exit Sub
        TabControl2.SelectedTab = TabItemStoreQTY
        RefBranch2()
        GetBranchNode2()
        BtnSave.Enabled = False
    End Sub
    Private Sub DisplayList()

        TabControl2.SelectedTab = TabItemsList
        BtnForm.Visible = True
        'BtnList.Visible = False
        BtnSave.Enabled = False

        BtnSearch.Visible = False
        BtnQuery.Visible = True
        BtnReturn.Visible = False
        Btn_cancelFilter.Visible = False
        BtnMainList.Visible = False
    End Sub

    Private Sub BtnForm_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnForm.Click
        'ShowMsg("Ì—ÃÏ «⁄«œ… ﬂ «»… «·»«—ﬂÊœ ·Ã·»  ›«’Ì· «·„«œ… «·„ÕœÀ…", 0)

        TXT_BARCODE11.Text = ""
        TXT_BARCODE11.Enabled = False
        DisplayForm()
        TXT_BARCODE11.Focus()
        TXT_BARCODE11.Enabled = False

    End Sub
    Private Sub DisplayForm()
        Txt_ITM_NAME.Enabled = False
        BtnCartonList.Enabled = False
        BtnCountryList.Enabled = False
        BtnSTOPList.Enabled = False
        BtnCountryList.Enabled = False
        Txt_ITM_NAME_EN.Enabled = False
        Txt_ITM_CODE.Enabled = False
        Txt_ITM_NAME_SHORT.Enabled = False
        Txt_ITM_UNIT.Enabled = False
        Txt_ITM_Carton.Enabled = False
        Txt_ITM_COUNTRY.Enabled = False
        Txt_ITM_STOP.Enabled = False
        Txt_ITM_PRICE.Enabled = False
        Txt_IC_ITEM_MAXQTYSALE.Enabled = True
        Txt_ITM_TAX.Enabled = False


        If BtnForm.Visible = False Then Exit Sub
        If BtnForm.Enabled = False Then Exit Sub


        'Rami Roosan
        'NewITM = True
        NewITM = False
        'Rami Roosan


        If DV1.CurrentRow Is Nothing Then Exit Sub
        'MySave = False
        GetDataFromDataGrid()
        TabControl2.SelectedTab = TabItemsDetails

        BtnSave.Enabled = True
        NavigateToolStrip.Enabled = True

        'If TblBarcodes Is Nothing Then
        '    Exit Sub
        'ElseIf TblBarcodes.Rows.Count = 0 Then

        'End If
        GetUPCs()
        MovePrevStripButton.Enabled = Not (DV1.CurrentCell.RowIndex = 0)
        FirstToolStripButton.Enabled = Not (DV1.CurrentCell.RowIndex = 0)
        NextToolStripButton.Enabled = Not (DV1.CurrentCell.RowIndex = (DV1.Rows.Count - 1))
        LastToolStripButton.Enabled = Not (DV1.CurrentCell.RowIndex = (DV1.Rows.Count - 1))
        txtCurRowToolStrip.Text = (DV1.CurrentCell.RowIndex + 1).ToString()

        Txt_ITM_CODE.Select()





    End Sub

    Private Function DeleteItem() As Boolean
        Dim Bool As Boolean

        If ShowMsg("Â· √‰  „ √ﬂœø", 0, MessageBoxButtons.YesNo) = Windows.Forms.DialogResult.Yes Then


            '            Dim dr As DataRow = TblItems.DefaultView(DV1.CurrentCell.RowIndex).Row
            Bool = RowDeleting()
            If Bool = True Then
                'RamiRoosan
                DeleteUPCs()
                LblStatus.Text = " „ Õ–› «·„«œ…"
            Else
                LblStatus.Text = "·„ Ì „ Õ–› «·„«œ…"
            End If
            LblRecorCount.Text = DVTbl.Count.ToString()
            Return Bool
        End If

    End Function

    Private Sub BtnDelete_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnDelete.Click
        If BtnDelete.Enabled = False Then Exit Sub
        If BtnDelete.Visible = False Then Exit Sub

        'Dim MyDll As New Inventory.Customer()

        MyErrProv.Dispose()
        MyErrProv = New ErrorProvider()
        DeleteItem()
        TabControl2.SelectedTab = TabItemsList
        Exit Sub

        'Select Case TabControl2.SelectedTab.Name.ToUpper()
        '    Case TabItemsList.Name.ToUpper()
        '        DeleteList()
        '    Case TabItemsDetails.Name.ToUpper()
        '        'DV1.Rows.Remove(DV1.CurrentRow) '(dv1.CurrentCell.RowIndex ).
        '        If MessageBox.Show("Â· √‰  „ √ﬂœø", "", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, MessageBoxOptions.RightAlign And MessageBoxOptions.RtlReading, False) = Windows.Forms.DialogResult.Yes Then

        '            Try

        '                Dim dr As DataRow = TblItems.DefaultView(DV1.CurrentCell.RowIndex).Row
        '                If (RowDeleting(dr)) = True Then
        '                    DV1.Rows.Remove(DV1.CurrentRow) '(dv1.CurrentCell.RowIndex ).
        '                    LblStatus.Text = " „ Õ–› «·„«œ…"
        '                Else
        '                    LblStatus.Text = "·„ Ì „ Õ–› «·„«œ…"
        '                End If
        '                TblItems.AcceptChanges()
        '                BtnAdd.Enabled = True
        '                BtnQuery.Enabled = True

        '            Catch ex As Exception
        '                LblStatus.Text = "·„ Ì „ Õ–› «·„«œ…"
        '            End Try
        '        End If
        'End Select
        'RefreshNavigate()
    End Sub

    Private Function RowDeleting() As Boolean
        Dim MyDll As New Inventory.Items
        Dim Bool As Boolean
        ' If (E.HasVersion(DataRowVersion.Original) = False) Then
        'Return (True)
        'End If

        Try

            'Bool = MyDll.Delete(Val(E(Txt_ITM_CODE.Tag) & ""))
            Bool = MyDll.Delete(DV1.CurrentRow.Cells("ITM_CODE").Value & "")
            '  DV1.Rows.Remove(DV1.CurrentRow)
            Return (Bool)
        Catch ex As Exception
            MessageBox.Show("Â‰«ﬂ »Ì«‰«  ›Ì ÃœÊ· ¬Œ—", "", MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1, MessageBoxOptions.RightAlign And MessageBoxOptions.RtlReading, False)
            Return (False)
        End Try

    End Function
    Private Sub Txt_ITM_UNIT_KeyPress(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles Txt_ITM_UNIT.KeyPress
        e.Handled = MyDll.CodeOnly(e.KeyChar, Txt_ITM_UNIT)
    End Sub

    Private Sub Txt_ITM_COUNTRY_KeyPress(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles Txt_ITM_COUNTRY.KeyPress
        e.Handled = MyDll.CodeOnly(e.KeyChar, Txt_ITM_COUNTRY)
    End Sub

    Private Sub Txt_ITM_TAX_KeyPress(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles Txt_ITM_TAX.KeyPress
        e.Handled = MyDll.CodeOnly(e.KeyChar, Txt_ITM_TAX)
    End Sub

    Private Sub Txt_ITM_STOP_KeyPress(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles Txt_ITM_STOP.KeyPress
        e.Handled = MyDll.CodeOnly(e.KeyChar, Txt_ITM_STOP)
    End Sub

    Private Sub FirstToolStripButton_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles FirstToolStripButton.Click

        Txt_ITM_CODE.Focus()
        If CheckPrimary() = False Then
            Exit Sub
        End If

        If DV1.CurrentRow.ErrorText <> "" Then
            Exit Sub
        End If

        'SaveAll()
        If TblItems.HasErrors = True Then
            Exit Sub
            'End If
        End If
        Me.BindingContext(DVTbl).Position = 0
        txtCurRowToolStrip.Text = Me.BindingContext(DVTbl).Position + 1

        MovePrevStripButton.Enabled = Not (Me.BindingContext(DVTbl).Position = 0)
        FirstToolStripButton.Enabled = Not (Me.BindingContext(DVTbl).Position = 0)

        GetDataFromDataGrid()
    End Sub

    Private Function CheckUPCs() As Boolean
        Dim MyBool As Boolean = False
        Dim MyDLL As New Items.ItemsUPC()
        Dim Dr As DataRow '= TblBarcodes.Rows(DV.Index) 'TblBarcodes.DefaultView(DV.Index).Row
        Dim Tbl As DataTable
        Dim RRFound() As DataRow
        Dim ITM_CODE As String = DV1.Item("ITM_CODE", DV1.CurrentCell.RowIndex).Value
        Dim Ser As Int32
        Dim IB_UPC As String = ""
        MyBool = False

        RRFound = TblBarcodes.Select("MAX(IB_Serial)>=IB_Serial", "IB_Serial DESC")
        If RRFound.Length = 0 Then
            MyBool = True
        Else
            MyBool = False
        End If

        If MyBool = True Then


            For i As Int32 = 0 To TblBarcodes.Rows.Count - 1
                Dim RR As DataRow = TblBarcodes.Rows(i)
                Ser = RR("IB_SERIAL")
                IB_UPC = RR("IB_UPC")

                Dim MyFilter As String = "IB_SERIAL<>" & Ser.ToString() & " AND IB_UPC='" & IB_UPC & "'"

                RRFound = TblBarcodes.Select(MyFilter)
                If RRFound.Length = 0 Then
                    Tbl = MyDLL.SelectUPC("Select Count(*) from IN_ITEMS_UPC Where IB_ITEM<>'" & ITM_CODE & "' AND IB_UPC='" & IB_UPC & "'")
                    MyBool = (Tbl.Rows(0)(0) = 0)
                Else
                    MyBool = False
                End If

                If MyBool = False Then
                    Exit For
                End If
            Next

        End If

        If MyBool = False Then
            DVUPC.CurrentRow.ErrorText = " √ﬂœ „‰ «·»Ì«‰« "
        Else
            DVUPC.CurrentRow.ErrorText = ""
        End If

        Return (MyBool)
    End Function
    Private Function CheckPrimaryOld(ByVal DV As DataGridViewRow) As Boolean
        Dim MyBool As Boolean = True
        Dim Dr As DataRow

        MyErrProv.Dispose()
        MyErrProv = New ErrorProvider()

        Try
            Dr = TblItems.DefaultView(DV.Index).Row
        Catch ex As Exception
            Return False
        End Try


        If (Dr(Txt_ITM_CODE.Tag).ToString() + "" = "") Then

            Dr.SetColumnError(Txt_ITM_CODE.Tag, "ÌÃ» ≈œŒ«· «·—„“")
            MyErrProv.SetError(Txt_ITM_CODE, "ÌÃ» ≈œŒ«· «·—„“")
            MyBool = False

        Else
            Dr.SetColumnError(Txt_ITM_CODE.Tag, "")
        End If

        If (Dr(Txt_ITM_NAME.Tag).ToString() + "" = "") Then

            Dr.SetColumnError(Txt_ITM_NAME.Tag, "ÌÃ» ≈œŒ«· «·«”„")
            MyErrProv.SetError(Txt_ITM_NAME, "ÌÃ» ≈œŒ«· «·«”„")
            MyBool = False
        Else
            Dr.SetColumnError(Txt_ITM_NAME.Tag, "")
        End If

        If (Dr(Txt_ITM_COUNTRY.Tag).ToString() + "" = "") Then
            Dr.SetColumnError(Txt_ITM_COUNTRY.Tag, "ÌÃ» ≈œŒ«· »·œ «·„‰‘√")
            MyErrProv.SetError(TableLayoutPanelCountry, "ÌÃ» ≈œŒ«· »·œ «·„‰‘√")
            MyBool = False
        Else
            Dr.SetColumnError(Txt_ITM_COUNTRY.Tag, "")
        End If
        If Lbl_ITM_Country.Text = "" Then
            Dr.SetColumnError(Lbl_ITM_Country.Tag, "ÌÃ» ≈œŒ«· »·œ «·„‰‘√")
            MyErrProv.SetError(TableLayoutPanelCountry, "ÌÃ» ≈œŒ«· »·œ «·„‰‘√")
            MyBool = False
        Else
            Dr.SetColumnError(Txt_ITM_COUNTRY.Tag, "")
        End If

        'If (Dr(Lbl_ITM_Country.Tag).ToString() + "" = "") Then
        '    Dr.SetColumnError(Lbl_ITM_Country.Tag, "ÌÃ» ≈œŒ«· »·œ «·„‰‘√")
        '    MyErrProv.SetError(TableLayoutPanelCountry, "ÌÃ» ≈œŒ«· »·œ «·„‰‘√")
        '    MyBool = False
        'Else
        '    Dr.SetColumnError(Txt_ITM_COUNTRY.Tag, "")
        'End If

        If (Dr(Txt_ITM_UNIT.Tag).ToString() + "" = "") Then
            Dr.SetColumnError(Txt_ITM_UNIT.Tag, "ÌÃ» ≈œŒ«· «·ÊÕœ… «·—∆Ì”ÌÂ")
            MyErrProv.SetError(TableLayoutPanelUnits, "ÌÃ» ≈œŒ«· «·ÊÕœ… «·—∆Ì”ÌÂ")
            MyBool = False
        Else
            Dr.SetColumnError(Txt_ITM_UNIT.Tag, "")
        End If

        If (Dr(TXT_ITM_CLASS.Tag).ToString() + "" = "") Then
            Dr.SetColumnError(TXT_ITM_CLASS.Tag, "ÌÃ» ≈œŒ«· ’‰› «·„«œ…")
            MyErrProv.SetError(TableLayoutPanelClass, "ÌÃ» ≈œŒ«· ’‰› «·„«œ…")
            MyBool = False
        Else
            Dr.SetColumnError(TXT_ITM_CLASS.Tag, "")
        End If

        If (Dr(Txt_ITM_STOP.Tag).ToString() + "" = "") Then
            Dr.SetColumnError(Txt_ITM_STOP.Tag, "ÌÃ» ≈œŒ«· Õ«·… «·„«œÂ")
            MyErrProv.SetError(TableLayoutPanel6, "ÌÃ» ≈œŒ«· Õ«·… «·„«œ…")
            MyBool = False
        Else
            Dr.SetColumnError(Txt_ITM_STOP.Tag, "")
        End If

        If MyBool = False Then
            LblStatus.Text = "Â‰«ﬂ »⁄÷ «·ﬁÌ„ ÌÃ» «œŒ«·Â«."
        End If

        If MyBool = False Then
            DV1.CurrentRow.ErrorText = " √ﬂœ „‰ «·»Ì«‰« "
        Else
            DV1.CurrentRow.ErrorText = ""
        End If

        If MyBool = True Then
            MyBool = SaveUPCs()
        End If

        Return (MyBool)
    End Function
    Private Function CheckPrimary() As Boolean
        Dim MyBool As Boolean = True

        MyErrProv.Dispose()
        MyErrProv = New ErrorProvider()

        If (Txt_ITM_CODE.Text.Trim = "") Then

            MyErrProv.SetError(Txt_ITM_CODE, "ÌÃ» ≈œŒ«· «·—„“")
            Txt_ITM_CODE.Focus()
            MyBool = False

        Else

        End If

        If (Txt_ITM_NAME.Text = "") Then

            MyErrProv.SetError(Txt_ITM_NAME, "ÌÃ» ≈œŒ«· «·«”„")
            Txt_ITM_NAME.Focus()
            MyBool = False
        Else

        End If

        If (Txt_ITM_COUNTRY.Text = "") Then
            MyErrProv.SetError(TableLayoutPanelCountry, "ÌÃ» ≈œŒ«· »·œ «·„‰‘√")
            MyBool = False
            Txt_ITM_COUNTRY.Focus()
        Else

        End If

        If Lbl_ITM_Country.Text = "" Then
            Txt_ITM_COUNTRY.Focus()
            MyErrProv.SetError(TableLayoutPanelCountry, "ÌÃ» ≈œŒ«· »·œ «·„‰‘√")
            MyBool = False
        Else
        End If


        If (Txt_ITM_UNIT.Text = "") Then
            MyErrProv.SetError(TableLayoutPanelUnits, "ÌÃ» ≈œŒ«· «·ÊÕœ… «·—∆Ì”ÌÂ")
            Txt_ITM_UNIT.Focus()
            MyBool = False
        Else

        End If

        If (TXT_ITM_CLASS.Text = "") Then
            TXT_ITM_CLASS.Focus()
            MyErrProv.SetError(TableLayoutPanelClass, "ÌÃ» ≈œŒ«· ’‰› «·„«œ…")
            MyBool = False
        Else

        End If

        If (Txt_ITM_STOP.Text = "") Then
            Txt_ITM_STOP.Focus()
            MyErrProv.SetError(TableLayoutPanel6, "ÌÃ» ≈œŒ«· Õ«·… «·„«œ…")
            MyBool = False
        Else
        End If

        If (Txt_ITM_STOP.Text = "") Then
            Txt_ITM_STOP.Focus()
            MyErrProv.SetError(TableLayoutPanel6, "ÌÃ» ≈œŒ«· Õ«·… «·„«œ…")
            MyBool = False
        Else
        End If

        If MyBool = False Then
            LblStatus.Text = "Â‰«ﬂ »⁄÷ «·ﬁÌ„ ÌÃ» «œŒ«·Â«."
        End If

        If Val(Txt_ITM_PRICE.Text) = 0 Then
            Txt_ITM_PRICE.Focus()
            MyErrProv.SetError(Txt_ITM_PRICE, "ÌÃ» ≈œŒ«· Õ«·… «·„«œ…")
            MyBool = False
        End If

        If Val(Txt_ITM_TAX.Text) = 0 Then
            Txt_ITM_TAX.Text = "0"
        End If
        Return (MyBool)
    End Function
    Private Sub Txt_ITM_CODE_KeyPress(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyPressEventArgs)
        e.Handled = MyDll.CodeOnly(e.KeyChar, Txt_ITM_CODE)
    End Sub

    Private Sub MovePrevStripButton_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MovePrevStripButton.Click
        txtCurRowToolStrip.Focus()
        Txt_ITM_CODE.Focus()

        'txtCurRowToolStrip.Text = Me.BindingContext(TblItems).Position
        'If CheckPrimary(DV1.Rows(Me.BindingContext(TblItems).Position)) = False Then
        '    Exit Sub
        'End If
        If DV1.CurrentRow.ErrorText <> "" Then
            Exit Sub
        End If

        If TblItems.HasErrors = True Then
            Exit Sub
        End If

        'SaveAll()

        Me.BindingContext(DVTbl).Position -= 1
        txtCurRowToolStrip.Text = Me.BindingContext(DVTbl).Position + 1

        MovePrevStripButton.Enabled = Not (Me.BindingContext(DVTbl).Position = 0)
        FirstToolStripButton.Enabled = Not (Me.BindingContext(DVTbl).Position = 0)

        GetDataFromDataGrid()
    End Sub

    Private Sub NextToolStripButton_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles NextToolStripButton.Click
        txtCurRowToolStrip.Focus()
        Txt_ITM_CODE.Focus()
        If DV1.CurrentRow Is Nothing Then Exit Sub
        'If CheckPrimary(DV1.Rows(Me.BindingContext(TblItems).Position)) = False Then
        'Exit Sub
        'End If
        If DV1.CurrentRow.ErrorText <> "" Then
            Exit Sub
        End If
        'SaveAll()
        If TblItems.HasErrors = True Then
            Exit Sub
            'End If
        End If
        Dim CurRow As Int32 = Val(txtCurRowToolStrip.Text) + 1

        Me.BindingContext(DVTbl).Position += 1
        txtCurRowToolStrip.Text = Me.BindingContext(DVTbl).Position + 1
        'CurRow = Val(txtCurRowToolStrip.Text)
        'DV1.CurrentCell = DV1.Item("ITM_CODE", CurRow - 1)
        GetDataFromDataGrid()
        Exit Sub

        DV1.CurrentCell = DV1.Item("ITM_CODE", CurRow)
        txtCurRowToolStrip.Text = CurRow  'Me.BindingContext(TblItems).Position + 1


    End Sub

    Private Sub LastToolStripButton_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles LastToolStripButton.Click
        txtCurRowToolStrip.Focus()
        Txt_ITM_CODE.Focus()
        If DV1.CurrentRow Is Nothing Then Exit Sub
        'If CheckPrimary(DV1.Rows(Me.BindingContext(TblItems).Position)) = False Then
        'Exit Sub
        'End If
        If DV1.CurrentRow.ErrorText <> "" Then
            Exit Sub
        End If
        'SaveAll()
        If TblItems.HasErrors = True Then
            Exit Sub
            'End If
        End If
        Me.BindingContext(DVTbl).Position = Me.BindingContext(DVTbl).Count - 1
        txtCurRowToolStrip.Text = Me.BindingContext(DVTbl).Position + 1
        'CurRow = Val(txtCurRowToolStrip.Text)
        'DV1.CurrentCell = DV1.Item("ITM_CODE", CurRow - 1)
        GetDataFromDataGrid()
    End Sub

    Private Sub txtCurRowToolStrip_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)


    End Sub

    Private Sub GotoRecord()
        Dim CurRow As Int32

        If TblItems Is Nothing Then Exit Sub
        If DV1.CurrentRow Is Nothing Then Exit Sub
        If DV1.CurrentRow.ErrorText <> "" Then
            Exit Sub
        End If

        CurRow = Val(txtCurRowToolStrip.Text) 'Me.BindingContext(Tbl).Position + 1
        If Me.BindingContext(DVTbl).Position = (CurRow - 1) Then
            Exit Sub
        ElseIf (CurRow = 0) And (Me.BindingContext(DVTbl).Count > 0) Then
            txtCurRowToolStrip.Text = 1
            Exit Sub
        ElseIf CurRow > Me.BindingContext(DVTbl).Count Then
            txtCurRowToolStrip.Text = Me.BindingContext(DVTbl).Count ' Tbl.Rows.Count
            Exit Sub
        End If

        CurRow = Val(txtCurRowToolStrip.Text)

        LastToolStripButton.Enabled = (CurRow < Me.BindingContext(DVTbl).Count)
        NextToolStripButton.Enabled = (CurRow < Me.BindingContext(DVTbl).Count)
        FirstToolStripButton.Enabled = (CurRow > 1)
        MovePrevStripButton.Enabled = (CurRow > 1)
        If Me.BindingContext(DVTbl).Position <> (CurRow - 1) Then
            Me.BindingContext(DVTbl).Position = CurRow - 1
        End If

    End Sub

    Private Sub txtCurRowToolStrip_KeyPress(ByVal sender As Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles txtCurRowToolStrip.KeyPress
        If Asc(e.KeyChar) = 13 Then
            GotoRecord()
        End If
        e.Handled = MyDll.CodeOnly(e.KeyChar, txtCurRowToolStrip)
    End Sub

    Private Sub TxtItmUPC_KeyPress(ByVal sender As Object, ByVal e As System.Windows.Forms.KeyPressEventArgs)
        Select Case DVUPC.CurrentCell.ColumnIndex
            Case DVUPC.Columns("IB_UPC").Index
                e.Handled = MyDll.CodeOnly(e.KeyChar, TxtItmUPC)
                Exit Sub
        End Select
    End Sub

    Private Sub TxtItmCode_KeyPress(ByVal sender As Object, ByVal e As System.Windows.Forms.KeyPressEventArgs)
        Select Case DV1.CurrentCell.ColumnIndex
            Case DV1.Columns(Txt_ITM_CODE.Tag).Index
                e.Handled = MyDll.CodeOnly(e.KeyChar, TxtItmCode)
                Exit Sub
        End Select
    End Sub

    Private Sub TxtItmCountry_KeyPress(ByVal sender As Object, ByVal e As System.Windows.Forms.KeyPressEventArgs)
        Select Case DV1.CurrentCell.ColumnIndex
            Case DV1.Columns(Txt_ITM_COUNTRY.Tag).Index
                e.Handled = MyDll.CodeOnly(e.KeyChar, TxtItmCountry)
                Exit Sub
        End Select
    End Sub

    Private Sub DV1_CellDoubleClick(ByVal sender As Object, ByVal e As System.Windows.Forms.DataGridViewCellEventArgs) Handles DV1.CellDoubleClick
        Dim RR As DataRow = DVTbl(DV1.CurrentCell.RowIndex).Row
        Dim Dr As DataGridViewRow = DV1.CurrentRow

        'ShowMsg("View " & RR("ITM_CODE") & vbNewLine & "View " & Dr.Cells("ITM_CODE").Value & "" & vbNewLine & "OOOO" & DV1.Rows(DV1.CurrentCell.RowIndex).Cells("ITM_CODE").Value, 0, MessageBoxButtons.OK, MySounds.None)


    End Sub

    Private Sub DV1_EditingControlShowing(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewEditingControlShowingEventArgs) Handles DV1.EditingControlShowing
        Select Case DV1.Columns(DV1.CurrentCell.ColumnIndex).Name.ToUpper()
            Case UCase(Txt_ITM_CODE.Tag)
                If TxtItmCode Is Nothing Then
                    TxtItmCode = e.Control
                    AddHandler TxtItmCode.KeyPress, AddressOf TxtItmCode_KeyPress
                End If
            Case UCase(Txt_ITM_COUNTRY.Tag)
                If TxtItmCountry Is Nothing Then
                    TxtItmCountry = e.Control
                    AddHandler TxtItmCountry.KeyPress, AddressOf TxtItmCountry_KeyPress
                End If

        End Select

    End Sub

    Private Sub DV1_RowEnter(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewCellEventArgs) Handles DV1.RowEnter
        'Dim Mydll As New Inventory.Customer
        If TblItems Is Nothing Then Exit Sub
        Dim dr As DataRow
        If e.RowIndex = DV1.NewRowIndex Then
            ' DV1.Item(Txt_ITM_CODE.Tag, DV1.NewRowIndex).Value = Mydll.GetMAXCusCode(1) + 1
            BtnAdd.Enabled = False
            BtnSave.Enabled = False
        Else

            If Not (DV1.CurrentCell Is Nothing) Then
                If DV1.CurrentRow.IsNewRow = True Then
                    BtnAdd.Enabled = False
                    BtnSave.Enabled = False

                Else
                    Try

                        dr = TblItems.DefaultView(DV1.CurrentCell.RowIndex).Row

                        If dr.HasVersion(DataRowVersion.Original) = True Then
                            BtnAdd.Enabled = True
                        End If
                    Catch ex As Exception

                    End Try

                End If
            End If
            'If Val(DV1.Item(Txt_ITM_CODE.Tag, e.RowIndex).Value & "") <> 0 Then
            '    BtnAdd.Enabled = True
            'End If
            'BtnSave.Enabled = True

        End If

        RefreshNavigate()
        'GetUPCs()
    End Sub

    Private Function CheckUPCsSaved() As Boolean
        Dim Tbl As DataTable
        Tbl = TblBarcodes.GetChanges()
        If Not (Tbl Is Nothing) Then
            If MessageBox.Show("Â· √‰  „ √ﬂœø ”Ê› Ì „ Õ›Ÿ  ⁄œÌ·«  «·»«—ﬂÊœ.", "", MessageBoxButtons.YesNo, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, MessageBoxOptions.RightAlign And MessageBoxOptions.RtlReading, False) = Windows.Forms.DialogResult.Yes Then
                SaveUPCs()
            End If
        End If
    End Function
    Private Sub GetUPCs()
        Dim MyDll As New Inventory.Items.ItemsUPC()

        If TblItems Is Nothing Then Exit Sub
        If DV1.CurrentRow Is Nothing Then Exit Sub
        If DV1.CurrentRow.IsNewRow = True Then Exit Sub
        Dim Dr As DataRow = DVTbl(DV1.CurrentRow.Index).Row
        If Not (TblBarcodes Is Nothing) Then
            TblBarcodes.Rows.Clear()
        End If

        If Dr.HasVersion(DataRowVersion.Original) = True Then
            TblBarcodes = MyDll.SelectUPCs("IB_ITEM='" & Dr("ITM_CODE", DataRowVersion.Original) & "'")
        Else
            TblBarcodes = MyDll.SelectUPCs("IB_ITEM='" & Dr("ITM_CODE") & "'")
        End If
        DVUPC.AutoGenerateColumns = False
        DVUPC.DataSource = TblBarcodes
    End Sub
    Private Function InsertDataItem() As Boolean
        Dim MyDll2 As Inventory.Items
        Dim Dr As DataRow = DVTbl(DV1.CurrentCell.RowIndex).Row
        '  Dim MyF As New MyInterface.Inventory()
        Dim Msg As String

        If Txt_ITM_UNIT.Text = "" Then
            Txt_ITM_UNIT.Text = "1"
        End If

        Try
            'MyDll.GeneralDef.Cus_Address = dr("Cus_Address") & ""
            'MyDll.GeneralDef.Cus_Bel = dr("Cus_Bel") & ""
            'MyDll.GeneralDef.Cus_Bel2 = dr("Cus_Bel2") & ""
            Dr("ITM_CODE") = Txt_ITM_CODE.Text.Trim
            Dr("ITM_NAME") = Txt_ITM_NAME.Text
            Dr("ITM_CLASS") = TXT_ITM_CLASS.Text
            Dr("ITM_UNIT") = Txt_ITM_UNIT.Text
            Dr("ITM_COUNTRY") = Txt_ITM_COUNTRY.Text
            Dr("ITM_STOP") = Val(Txt_ITM_STOP.Text)
            Dr("ITM_DISCOUNT") = 0
            Dr("ITM_TAX") = Val(Txt_ITM_TAX.Text)
            Dr("ITM_NAME_EN") = Txt_ITM_NAME_EN.Text
            Dr("ITM_NAME_SHORT") = Txt_ITM_NAME_SHORT.Text
            Dr("ITM_NOTES") = Txt_ITM_NOTES.Text
            Dr("ITM_PRICE") = Val(Txt_ITM_PRICE.Text)

            MyDll2 = New Items(Dr("ITM_CODE") & "", Dr("ITM_NAME") & "", Dr("ITM_CLASS") & "", Dr("ITM_UNIT") & "", Dr("ITM_COUNTRY") & "", Val(Dr("ITM_STOP") & ""), Val(Dr("ITM_DISCOUNT") & ""), Val(Dr("ITM_TAX") & ""), Dr("ITM_NAME_EN") & "", Dr("ITM_NAME_SHORT") & "", Dr("ITM_NOTES") & "")
            Dr("Created_Date") = MyDll2.GeneralDef.Created_Date
            Dr("Created_User") = MyDll2.GeneralDef.Created_User
            Dr.EndEdit()
            ' Dr.AcceptChanges()
            Return True
        Catch ex As Exception
            Return False
        End Try

    End Function

    Private Function UpdateDataItem() As Boolean
        Dim MyDll As Inventory.Items

        Dim PK As String
        Dim MyBool As Boolean
        Dim ChNotChange As Boolean = True


        Dim Dr As DataRow = DVTbl(DV1.CurrentCell.RowIndex).Row
        Dim RR As DataGridViewRow = DV1.Rows(DV1.CurrentCell.RowIndex)

        'RR.Cells("").row()
        'RAMIROOSAN
        If (Dr.HasVersion(DataRowVersion.Original) = False) Then
            'Return (False)
            'PK = Dr(Txt_ITM_CODE.Tag).ToString()
            PK = ITMCODE_OLD
        Else
            PK = Dr(Txt_ITM_CODE.Tag, DataRowVersion.Original).ToString()
        End If

        If Txt_ITM_UNIT.Text = "" Then
            Txt_ITM_UNIT.Text = "1"
        End If

        ''Dr("ITM_CODE") = Txt_ITM_CODE.Text.Trim.Trim
        ''Dr("ITM_NAME") = Txt_ITM_NAME.Text
        ''Dr("ITM_CLASS") = TXT_ITM_CLASS.Text
        ''Dr("ITM_UNIT") = Txt_ITM_UNIT.Text
        ''Dr("ITM_COUNTRY") = Txt_ITM_COUNTRY.Text
        ''Dr("ITM_STOP") = Val(Txt_ITM_STOP.Text)
        ''Dr("ITM_DISCOUNT") = 0
        ''Dr("ITM_Carton") = Val(Txt_ITM_Carton.Text)
        ''Dr("ITM_TAX") = Val(Txt_ITM_TAX.Text)
        ''Dr("ITM_NAME_EN") = Txt_ITM_NAME_EN.Text
        ''Dr("ITM_NAME_SHORT") = Txt_ITM_NAME_SHORT.Text
        ''Dr("ITM_NOTES") = Txt_ITM_NOTES.Text
        ''Dr("ITM_PRICE") = Val(Txt_ITM_PRICE.Text)



        'RAMIROOSAN
        ''If (Dr.HasVersion(DataRowVersion.Original) = True) Then

        ''    For i As Integer = 0 To Dr.Table.Columns.Count - 1

        ''        Dim Col As String = Dr.Table.Columns(i).ColumnName
        ''        If ((Dr(Col, DataRowVersion.Original) & "") <> (Dr(Col) & "")) Then
        ''            ChNotChange = False
        ''        End If
        ''    Next i

        ''    If (ChNotChange = True) Then
        ''        Return True
        ''    End If
        ''End If
        Dim msg As String = ""

        MyDll = New Inventory.Items()

        Try

            If ITMCODE_BYUPC <> "0" Then
                MyDll.GeneralDef.ITM_PK_OLD = ITMCODE_BYUPC
            ElseIf ITMCODE_BYITMCODE <> "0" Then
                MyDll.GeneralDef.ITM_PK_OLD = ITMCODE_BYITMCODE
            Else
                MyDll.GeneralDef.ITM_PK_OLD = PK
            End If




            MyDll.GeneralDef.ITM_CLASS = TXT_ITM_CLASS.Text
            MyDll.GeneralDef.ITM_CODE = Txt_ITM_CODE.Text.Trim.Trim
            MyDll.GeneralDef.ITM_COUNTRY = Txt_ITM_COUNTRY.Text
            MyDll.GeneralDef.ITM_DISCOUNT = 0
            MyDll.GeneralDef.ITM_NAME = Txt_ITM_NAME.Text
            MyDll.GeneralDef.ITM_NAME_EN = Txt_ITM_NAME_EN.Text
            MyDll.GeneralDef.ITM_NAME_SHORT = Txt_ITM_NAME_SHORT.Text
            MyDll.GeneralDef.ITM_NOTES = Txt_ITM_NOTES.Text
            MyDll.GeneralDef.ITM_STOP = Val(Txt_ITM_STOP.Text)
            MyDll.GeneralDef.ITM_TAX = Val(Txt_ITM_TAX.Text)
            MyDll.GeneralDef.ITM_UNIT = Txt_ITM_UNIT.Text
            MyDll.GeneralDef.ITM_Carton = Val(Txt_ITM_Carton.Text)



            ''MyDll.GeneralDef.ITM_CLASS = Dr("ITM_CLASS") & ""
            ''MyDll.GeneralDef.ITM_CODE = Dr("ITM_CODE") & ""
            ''MyDll.GeneralDef.ITM_COUNTRY = Dr("ITM_COUNTRY") & ""
            ''MyDll.GeneralDef.ITM_DISCOUNT = Dr("ITM_DISCOUNT") & ""
            ''MyDll.GeneralDef.ITM_NAME = Dr("ITM_NAME") & ""
            ''MyDll.GeneralDef.ITM_NAME_EN = Dr("ITM_NAME_EN") & ""
            ''MyDll.GeneralDef.ITM_NAME_SHORT = Dr("ITM_NAME_SHORT") & ""
            ''MyDll.GeneralDef.ITM_NOTES = Dr("ITM_NOTES") & ""
            ''MyDll.GeneralDef.ITM_STOP = (Txt_ITM_STOP.Text)
            ''MyDll.GeneralDef.ITM_TAX = Dr("ITM_TAX") & ""
            ''MyDll.GeneralDef.ITM_UNIT = Dr("ITM_UNIT") & ""
            ''MyDll.GeneralDef.ITM_Carton = Val(Dr("ITM_Carton") & "")
            BtnAdd.Enabled = True
            BtnQuery.Enabled = True

            MyBool = MyDll.SaveChanges()
            LblStatus.Text = " „  ⁄œÌ· «·»Ì«‰« ."


            Return (MyBool)
        Catch ex As Exception
            LblStatus.Text = "ÕœÀ Œÿ√ »«· ⁄œÌ·. «·—Ã«¡ «· √ﬂœ „‰ —ﬁ„ «·„«œ… ."
            MessageBox.Show("ÕœÀ Œÿ√ »«· ⁄œÌ·. «·—Ã«¡ «· √ﬂœ „‰ —ﬁ„ «·„«œ… .", "", MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1, MessageBoxOptions.RightAlign And MessageBoxOptions.RtlReading, False)
            Return (False)
        End Try

    End Function
    Private Sub SaveBranchDetail()
        Dim Msg As String
        Dim Cou As Int64
        Dim ItmCode As String
        Dim Dr As DataRow = DVTbl(DV1.CurrentCell.RowIndex).Row

        If Dr.HasVersion(DataRowVersion.Original) = True Then
            ItmCode = Dr("ITM_CODE", DataRowVersion.Original)
        Else
            ItmCode = Dr("ITM_CODE")
        End If

        Msg = "Select Count(*) From In_Branch_Items Where IB_ITEM='" & ItmCode & "' AND IB_BranchNO=" & MyDll.BranchNumber.ToString()
        Cou = MyDll.GetCountInventory(Msg)
        If Cou = 0 Then
            InsertBranchDetails()
        Else
            UpdateBranchDetails()
        End If

    End Sub
    Private Sub UpdateBranchDetails()

        Dim MsgUpdate As New StringBuilder("Update In_Branch_Items Set ")
        Dim Msg As String = ""

        'GetInitial()

        'DVTbl = TblItems.DefaultView
        'DV1.DataSource = DVTbl 'TblItems


        'DVTbl = New DataView(TblItems)
        'DV1.DataSource = DVTbl
        'DV1.Refresh()
        ''DVTbl.RowFilter = "ITM_CODE  Like '%' " + Txt_ITM_CODE.Text.Trim.Trim + "'%'"
        'DVTbl.RowFilter = ""
        'Dim Dr As DataRow = DVTbl(DV1.CurrentCell.RowIndex).Row


        Dim Dr As DataRow = DVTbl(Me.BindingContext(DVTbl).Position).Row



        Dim Itm_Code As String

        If Dr.HasVersion(DataRowVersion.Original) = True Then
            If ITMCODE_OLD = "0" Then
                Itm_Code = Dr("ITM_CODE", DataRowVersion.Original)
            Else
                Itm_Code = ITMCODE_OLD
            End If



        Else

            ' Itm_Code = Dr("ITM_CODE") & ""
            Itm_Code = ITMCODE_OLD & ""

        End If
        MsgUpdate = MsgUpdate.Append(" IB_BranchNO=" + MyDll.BranchNumber.ToString() + "")
        'MsgUpdate = MsgUpdate.Append(", IB_ITEMSTOP=" & Val(Dr("ITM_STOP") & "").ToString & "")
        MsgUpdate = MsgUpdate.Append(", IB_ITEMDISCOUNT=" & Val(Dr("ITM_DISCOUNT") & "") & "")
        'MsgUpdate = MsgUpdate.Append(", IB_ITEM_PRICE=" & Txt_ITM_PRICE.Text & "")
        If Txt_IC_ITEM_MAXQTYSALE.Text.Length = 0 Then
            Txt_IC_ITEM_MAXQTYSALE.Text = 0
        End If

        MsgUpdate = MsgUpdate.Append(", IB_ITEM_MAXQTYSALE=" & Txt_IC_ITEM_MAXQTYSALE.Text & "")
        If Itm_Code <> Txt_ITM_CODE.Text.Trim.Trim Then
            MsgUpdate = MsgUpdate.Append(",IB_ITEM='" + Txt_ITM_CODE.Text.Trim.Trim + "'")
        End If
        MsgUpdate = MsgUpdate.Append(" Where IB_ITEM='" & Itm_Code & "' AND IB_BranchNO=" & MyDll.BranchNumber.ToString())
        Msg = MsgUpdate.ToString()

        MyDll.DoCommandInventory(MyDll.UserName, Msg)
    End Sub

    Dim xx As Integer
    'RamiRoosan
    Private Sub UpdateItemsDetails(ByVal IB_UPC As DataTable)
        Dim SelectFilter As String
        Dim DT As DataTable

        Dim Msg As String = ""
        For xx = 0 To IB_UPC.Rows.Count - 1
            Dim MsgUpdate As New StringBuilder("UPDATE ORION.IN_ITEMS Set ")
            DT = GetFromTrade(IB_UPC.Rows(xx)("IB_UPC"))
            '·”Êﬁ «·⁄ﬁ»… »„« ÌŒ’ ”⁄— «·„«œ…
            Dim Price As Double

            If BranchNo = "507" Then
                Price = DT.Rows(0)("ITEM_PRICE2").ToString()
            Else
                Price = DT.Rows(0)("ITEM_PRICE1").ToString()
            End If
            '·”Êﬁ «·⁄ﬁ»… »„« ÌŒ’ ”⁄— «·„«œ…





            Dim l As String = DT(0)("RF1_STNO")
            MsgUpdate = MsgUpdate.Append(" ITM_CODE ='" & l & "" & "'")
            MsgUpdate = MsgUpdate.Append(", ITM_NAME='" & DT(0)("SYS_DESC") & "" & "'")
            MsgUpdate = MsgUpdate.Append(", ITM_NAME_SHORT='" & DT(0)("SYS_DESCE") & "" & "'")
            MsgUpdate = MsgUpdate.Append(", ITM_STOP = 0")
            MsgUpdate = MsgUpdate.Append(", ITM_PRICE=" & Price & "")
            MsgUpdate = MsgUpdate.Append(", ITM_COST=" & Val(DT(0)("RF1_COST") & "") & "")
            'MsgUpdate = MsgUpdate.Append(", ITM_NAME_SHORT=" & Val(DT(0)("SYS_ABBREV") & "") & "")

            SelectFilter = " Where ITM_CODE= ( SELECT IN_ITEMS.ITM_CODE FROM  IN_ITEMS_STATUS RIGHT OUTER JOIN IN_BRANCH_ITEMS ON IN_ITEMS_STATUS.IS_CODE = IN_BRANCH_ITEMS.IB_ITEMSTOP RIGHT OUTER JOIN IN_ITEMS ON IN_BRANCH_ITEMS.IB_ITEM = IN_ITEMS.ITM_CODE RIGHT OUTER JOIN IN_ITEMS_UPC ON IN_ITEMS_UPC.IB_ITEM	 = IN_ITEMS.ITM_CODE  Where IN_BRANCH_ITEMS.IB_BRANCHNO=" & BranchNo & " AND IN_BRANCH_ITEMS.IB_ITEMSTOP=5 and  IN_ITEMS_UPC.IB_UPC= '" + IB_UPC.Rows(xx)("IB_UPC") + "')"

            MsgUpdate = MsgUpdate.Append(SelectFilter)
            Msg = MsgUpdate.ToString()

            MyDll.DoCommandInventory(MyDll.UserName, Msg)
            DT.Clear()
            MsgUpdate.Clear()
            SelectFilter = ""
            Msg = ""
        Next
    End Sub
    Private Sub UpdateBranchDetails(ByVal IB_UPC As DataTable)
        Dim DT As DataTable
        Dim SelectFilter As String
        Dim Msg As String = ""
        For xx = 0 To IB_UPC.Rows.Count - 1

            DT = GetFromTrade(IB_UPC.Rows(xx)("IB_UPC"))


            '·”Êﬁ «·⁄ﬁ»… »„« ÌŒ’ ”⁄— «·„«œ…
            Dim Price As Double

            If BranchNo = "507" Then
                Price = DT.Rows(0)("ITEM_PRICE2").ToString()
            Else
                Price = DT.Rows(0)("ITEM_PRICE1").ToString()
            End If
            '·”Êﬁ «·⁄ﬁ»… »„« ÌŒ’ ”⁄— «·„«œ…


            Dim MsgUpdate As New StringBuilder("Update In_Branch_Items Set ")


            MsgUpdate = MsgUpdate.Append(" IB_ITEM ='" & DT(0)("RF1_STNO") & "" & "'")
            MsgUpdate = MsgUpdate.Append(", IB_ITEMSTOP=0")
            MsgUpdate = MsgUpdate.Append(", IB_ITEM_PRICE=" & Price & "")
            MsgUpdate = MsgUpdate.Append(", IB_ITEMDISCOUNT=0")
            MsgUpdate = MsgUpdate.Append(", IB_BranchNO=" + MyDll.BranchNumber.ToString() + "")
            MsgUpdate = MsgUpdate.Append(", IB_ITEM_MAXQTYSALE=0")

            SelectFilter = " Where IB_ITEM='" + IB_UPC.Rows(xx)("ITM_CODE") + "'"

            MsgUpdate = MsgUpdate.Append(SelectFilter)
            Msg = MsgUpdate.ToString()

            MyDll.DoCommandInventory(MyDll.UserName, Msg)
            DT.Clear()
            MsgUpdate.Clear()
            SelectFilter = ""
            Msg = ""
        Next
    End Sub
    Private Sub GetUPCsFrom22(ByVal UPCs As DataTable)
        Dim MyDll As New Inventory.Items.ItemsUPC()
        Dim i As Integer
        If TblItems Is Nothing Then Exit Sub
        If DV1.CurrentRow Is Nothing Then Exit Sub
        If DV1.CurrentRow.IsNewRow = True Then Exit Sub

        Dim Dr As DataRow = DVTbl(DV1.CurrentRow.Index).Row

        If Not (TblBarcodes Is Nothing) Then
            TblBarcodes.Rows.Clear()
        End If
        If UPCs.Rows.Count > 0 Then
            TblBarcodes = UPCs
        End If
    End Sub
    Private Function UpdateUPCs(ByVal IB_UPC As DataTable)
        'Dim MyDll As New Inventory.Items.ItemsUPC()
        Dim Itm As String = ""
        'Dim RR As DataRow
        'Dim Dr As DataRow
        'Dim Rs As DataRowView = DVTbl(DV1.CurrentCell.RowIndex)

        If IB_UPC Is Nothing Then
            Return False
        End If

        Dim DT As DataTable
        Dim SelectFilter As String
        Dim Msg As String = ""
        For xx = 0 To IB_UPC.Rows.Count - 1

            DT = GetFromTrade(IB_UPC.Rows(xx)("IB_UPC"))

            Dim MsgUpdate As New StringBuilder("Update IN_ITEMS_UPC Set ")


            MsgUpdate = MsgUpdate.Append(" IB_ITEM ='" & DT(0)("RF1_STNO") & "" & "'")

            SelectFilter = " Where IB_UPC ='" + IB_UPC.Rows(xx)("IB_UPC") + "'"

            MsgUpdate = MsgUpdate.Append(SelectFilter)
            Msg = MsgUpdate.ToString()

            MyDll.DoCommandInventory(MyDll.UserName, Msg)
            DT.Clear()
            MsgUpdate.Clear()
            SelectFilter = ""
            Msg = ""

        Next

    End Function
    'RamiRoosan
    Private Sub InsertBranchDetails()
        Dim Dr As DataRow = DVTbl(DV1.CurrentCell.RowIndex).Row
        Dim MsgInsert As New StringBuilder("Insert Into In_Branch_Items(")
        Dim MsgValues As New StringBuilder(" Values(")
        Dim Msg As String = ""

        MsgInsert = MsgInsert.Append("IB_ITEM")
        MsgValues = MsgValues.Append("'" + Txt_ITM_CODE.Text.Trim.Trim + "'")

        MsgInsert = MsgInsert.Append(", IB_BranchNO ")
        MsgValues = MsgValues.Append("," & MyDll.BranchNumber.ToString())

        MsgInsert = MsgInsert.Append(", IB_ITEMSTOP ")
        MsgValues = MsgValues.Append("," & Val(Txt_ITM_STOP.Text).ToString() & "")

        MsgInsert = MsgInsert.Append(", IB_ITEMDISCOUNT")
        MsgValues = MsgValues.Append(",0")

        MsgInsert = MsgInsert.Append(", IB_ITEM_PRICE")
        MsgValues = MsgValues.Append("," + Val(Txt_ITM_PRICE.Text).ToString() + "")

        If Txt_IC_ITEM_MAXQTYSALE.Text.Length = 0 Then
            Txt_IC_ITEM_MAXQTYSALE.Text = 0
        End If
        MsgInsert = MsgInsert.Append(", IB_ITEM_MAXQTYSALE ")
        MsgValues = MsgValues.Append("," + Val(Txt_IC_ITEM_MAXQTYSALE.Text).ToString() + "")


        MsgInsert = MsgInsert.Append(") ")
        MsgValues = MsgValues.Append(")")
        Msg = MsgInsert.ToString() & MsgValues.ToString()

        MyDll.DoCommandInventory(MyDll.UserName, Msg)
    End Sub

    Private Function SaveUPCs() As Boolean
        Dim MyDll As New Inventory.Items.ItemsUPC()
        Dim Itm As String = ""
        Dim RR As DataRow
        Dim Dr As DataRow
        Dim Rs As DataRowView = DVTbl(DV1.CurrentCell.RowIndex)

        If TblBarcodes Is Nothing Then
            Return False
        End If


        RowValidatedUPCYes = True
        If Rs.Row.HasVersion(DataRowVersion.Original) = True Then
            Dr = Rs.Row
            ' Itm = Dr("ITM_CODE", DataRowVersion.Original) ' Dr.Row("ITM_CODE") ', DV1.CurrentRow.Index).Value
            Itm = Txt_ITM_CODE.Text.Trim  'Dr("ITM_CODE")
        Else
            Dr = Rs.Row
            Itm = Txt_ITM_CODE.Text.Trim  'Dr("ITM_CODE")
        End If

        Try

            For i As Int32 = 0 To TblBarcodes.Rows.Count
                RR = TblBarcodes.Rows(i)
                If RR.RowState = DataRowState.Deleted Then
                    Try
                        MyDll.Delete(Itm, RR("IB_UPC", DataRowVersion.Original))
                    Catch ex As Exception

                    End Try

                ElseIf RR.RowState = DataRowState.Added Then
                    Try
                        MyDll = New Items.ItemsUPC(Itm, RR("IB_UPC"))
                        RR("IB_UPC") = MyDll.GeneralDef.IB_SERIAL
                        RR.EndEdit()
                    Catch ex As Exception

                    End Try


                    '7afi

                    'Dim getFK_index As String = "select max(TRANSID) FROM IN_ITEMS_UPC_LOG"
                    'Dim dt As DataTable = DO_Search(getFK_index, constr)
                    'If Trim(dt.Rows(0).Item(0).ToString) = "" Then GoTo a
                    'Dim j As Integer

                    'For j = 0 To destenationM.Count - 1
                    '    Dim ins_upc As String = "insert into in_midian(MARKET_ID,FK_INDEX,TBL_NAME) values(" & destenationM(j) & "," & dt.Rows(0).Item(0) & ",'IN_ITEMS_UPC')"
                    '    Do_SQL(ins_upc, constr)
                    'Next
                ElseIf RR.RowState = DataRowState.Unchanged Then
                    Try
                        MyDll = New Items.ItemsUPC(Itm, RR("IB_UPC"))
                        RR("IB_UPC") = MyDll.GeneralDef.IB_SERIAL
                        RR.EndEdit()
                    Catch ex As Exception

                    End Try


                ElseIf RR.RowState = DataRowState.Modified Then
                    Try
                        MyDll = New Items.ItemsUPC()
                        MyDll.GeneralDef.IB_ITEM = Txt_ITM_CODE.Text.Trim
                        MyDll.GeneralDef.IB_ITEM_OLD = Itm 'Dr("ITM_CODE", DataRowVersion.Original)
                        MyDll.GeneralDef.IB_UPC = RR("IB_UPC")
                        MyDll.GeneralDef.IB_SERIAL = RR("IB_SERIAL")
                        MyDll.SaveChanges()
                    Catch ex As Exception

                    End Try


                End If

a:          Next

            Dim Tbl As DataTable = TblBarcodes.GetChanges()
            If Not (Tbl Is Nothing) Then
                TblBarcodes.AcceptChanges()
            End If
        Catch ex As Exception

        End Try
        RowValidatedUPCYes = False
        'Me.DVUPC.Refresh()
        Return True
    End Function

    Private Function UpdateUPCs() As Boolean
        Dim MyDll2 As New Inventory.Items.ItemsUPC()
        Dim Itm As String = ""
        Dim RR As DataRow
        Dim Dr As DataRow
        Dim Rs As DataRowView = DVTbl(DV1.CurrentCell.RowIndex)

        If TblBarcodes Is Nothing Then
            Return False
        End If


        RowValidatedUPCYes = True

        Dr = Rs.Row

        If Dr.HasVersion(DataRowVersion.Original) = True Then
            If ITMCODE_OLD = "0" Then
                Itm = Dr("ITM_CODE", DataRowVersion.Original)
            Else
                Itm = ITMCODE_OLD
            End If
        Else
            ' Itm_Code = Dr("ITM_CODE") & ""
            Itm = ITMCODE_OLD & ""

        End If

        Dim dt As DataTable

        '›Ì Õ«· ﬂ«‰  «·„«œ… „ÊÃÊœ… Ê·ﬂ‰ Œÿ√ ›Ì —ﬁ„ «·„«œ…

        Dim Sql = "SELECT 
                        IB_ITEM, IB_UPC, IB_SERIAL, 
                        CREATED_DATE, MODIFIED_DATE, CREATED_USER, 
                        MODIFIED_USER
                        FROM ORION.IN_ITEMS_UPC Where IB_ITEM = '" + ITMCODE_OLD.ToString() + "'"

        dt = MyDll.GetDataInventory(MyDll.UserName, Sql, "SerialUPCs")

        GetUPCsFrom22(dt)


        Try

            For i As Int32 = 0 To TblBarcodes.Rows.Count
                RR = TblBarcodes.Rows(i)

                MyDll2 = New Items.ItemsUPC()
                MyDll2.GeneralDef.IB_ITEM = Txt_ITM_CODE.Text.Trim
                MyDll2.GeneralDef.IB_ITEM_OLD = Itm 'Dr("ITM_CODE", DataRowVersion.Original)
                MyDll2.GeneralDef.IB_UPC = RR("IB_UPC")
                MyDll2.GeneralDef.IB_SERIAL = RR("IB_SERIAL")
                MyDll2.SaveChanges()
            Next

            Dim Tbl As DataTable = TblBarcodes.GetChanges()
            If Not (Tbl Is Nothing) Then
                TblBarcodes.AcceptChanges()
            End If
        Catch ex As Exception

        End Try
        RowValidatedUPCYes = False
        Me.DVUPC.Refresh()
        Return True
    End Function


    Private Function DeleteUPCs() As Boolean
        Dim MyDll As New Inventory.Items.ItemsUPC()
        Dim Itm As String = ""
        Dim RR As DataRow
        ' Dim Dr As DataRow
        ' Dim Rs As DataRowView = DVTbl(DV1.CurrentCell.RowIndex)

        'If TblBarcodes Is Nothing Then
        '    Return False
        'End If


        RowValidatedUPCYes = True
        'If Rs.Row.HasVersion(DataRowVersion.Original) = True Then
        '    Dr = Rs.Row
        'Itm = Dr("ITM_CODE", DataRowVersion.Original) ' Dr.Row("ITM_CODE") ', DV1.CurrentRow.Index).Value
        'Else
        'Dr = Rs.Row

        If Txt_ITM_CODE.Text = "" Then

            Itm = DV1.CurrentRow.Cells("ITM_CODE").Value.ToString()
            DV1.Rows.Remove(DV1.CurrentRow)
        Else
            Itm = Txt_ITM_CODE.Text.Trim  'Dr("ITM_CODE")
        End If
        ' End If

        Try

            For i As Int32 = 0 To TblBarcodes.Rows.Count
                RR = TblBarcodes.Rows(i)

                MyDll.Delete(Itm, RR("IB_UPC", DataRowVersion.Original))

a:          Next

            Dim Tbl As DataTable = TblBarcodes.GetChanges()
            If Not (Tbl Is Nothing) Then
                TblBarcodes.AcceptChanges()
            End If
        Catch ex As Exception

        End Try
        RowValidatedUPCYes = False
        Me.DVUPC.Refresh()
        Return True
    End Function

    'Private Function SaveData(ByVal DV As DataGridViewRow) As Boolean
    '    Dim MyBool As Boolean = False
    '    Dim Dr As DataRow = TblItems.DefaultView(DV.Index).Row

    '    'If (Dr.HasVersion(DataRowVersion.Original) = False) Then
    '    If Dr.HasVersion(DataRowVersion.Original) = False Then
    '        If MessageBox.Show("Â· √‰  „ √ﬂœø ”Ê› Ì „ «÷«›… «·„«œÂ.", "", MessageBoxButtons.YesNo, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, MessageBoxOptions.RightAlign And MessageBoxOptions.RtlReading, False) = Windows.Forms.DialogResult.Yes Then

    '            MyBool = InsertData(Dr)

    '            If MyBool = True Then
    '                SaveUPCs()
    '                LblStatus.Text = " „ Õ›Ÿ «·»Ì«‰« ."
    '                'MessageBox.Show(" „ «÷«›… «·»Ì«‰« .", "", MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, MessageBoxOptions.RightAlign And MessageBoxOptions.RtlReading, False)
    '                BtnAdd.Enabled = True
    '                BtnQuery.Enabled = True
    '            Else
    '                LblStatus.Text = "·„ Ì „ Õ›Ÿ «·»Ì«‰« ."
    '                'MessageBox.Show("·„ Ì „ «÷«›… «·»Ì«‰« .", "", MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, MessageBoxOptions.RightAlign And MessageBoxOptions.RtlReading, False)
    '            End If

    '            Return (MyBool)
    '        Else
    '            Return False
    '        End If

    '    Else

    '        MyBool = UpdateData(Dr)
    '        SaveUPCs()

    '        Return (MyBool)

    '    End If

    'End Function
    Private Function CheckUPC(ByVal DV As DataGridViewRow) As Boolean
        Try


            Dim MyBool As Boolean = False
            Dim MyDLL As New Items.ItemsUPC()
            'Dim Dr As DataRow '= TblBarcodes.Rows(DV.Index) 'TblBarcodes.DefaultView(DV.Index).Row
            Dim Tbl As DataTable
            Dim RRFound() As DataRow
            'Dim Dr As DataRow '= DVTbl(Me.BindingContext(DVTbl).Position)
            Dim ITM_CODE As String = Txt_ITM_CODE.Text.Trim ' DV1.Item("ITM_CODE", DV1.CurrentCell.RowIndex).Value
            Dim Ser As Int32
            Dim IB_UPC As String = ""
            Dim MyMsg As StringBuilder
            MyMsg = New StringBuilder("«·»«—ﬂÊœ „ﬂ—— ··„«œ…")
            'DVTbl(Me.BindingContext(DVTbl).Position)(0)
            If DVUPC.CurrentRow.IsNewRow = True Then
                Return True
            ElseIf IsDBNull(DV.Cells("IB_UPC").Value) = True Then
                Return True
                'RamiRoosan
            ElseIf IsDBNull(DV.Cells("IB_UPC").Value) = False Then
                Return True

            End If

            Ser = Val(DV.Cells("IB_Serial").Value & "")
            ''old
            'IB_UPC = DVUPC.Item("IB_UPC", DV.Index).Value
            IB_UPC = TXT_BARCODE11.Text

            Dim MyFilter As String = "IB_SERIAL<>" & Ser.ToString() & " AND IB_UPC='" & IB_UPC & "'"

            RRFound = TblBarcodes.Select(MyFilter)
            If RRFound.Length = 0 Then

                Tbl = MyDLL.SelectUPC("Select Count(*),IN_ITEMS.ITM_CODE ,IN_ITEMS.ITM_NAME from IN_ITEMS_UPC,IN_ITEMS Where IN_ITEMS_UPC.IB_ITEM=IN_ITEMS.ITM_CODE AND IB_ITEM<>'" & ITM_CODE & "' AND IB_UPC='" & IB_UPC & "' gROUP BY IN_ITEMS.ITM_CODE ,IN_ITEMS.ITM_NAME")
                MyBool = (Tbl.Rows.Count = 0)

                If MyBool = False Then
                    MyMsg = MyMsg.Append(vbNewLine & "—„“ «·„«œ… ")
                    MyMsg = MyMsg.Append(Tbl.Rows(0)("ITM_CODE").ToString())
                    MyMsg = MyMsg.Append(vbNewLine & "≈”„ «·„«œ… ")
                    MyMsg = MyMsg.Append(Tbl.Rows(0)("ITM_NAME").ToString())
                    ShowMsg(MyMsg.ToString(), 0)
                End If
            Else
                MyBool = False
                'RamiRoosan
                'ShowMsg(" √ﬂœ „‰ ≈œŒ«· «·»«—ﬂ‹‹Êœ.", 0)
            End If
            'RamiRoosan
            'If MyBool = False Then
            '    DVUPC.CurrentRow.ErrorText = " √ﬂœ „‰ «·»Ì«‰« "
            'Else
            '    DVUPC.CurrentRow.ErrorText = ""
            'End If

            Return (MyBool)
        Catch ex As Exception
            Return True
        End Try
    End Function


    Private Sub DV1_UserDeletingRow(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewRowCancelEventArgs) Handles DV1.UserDeletingRow
        'If MessageBox.Show("Â· √‰  „ √ﬂœø", "", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, MessageBoxOptions.RightAlign And MessageBoxOptions.RtlReading, False) = Windows.Forms.DialogResult.Yes Then

        '    Try

        '        Dim dr As DataRow = TblItems.DefaultView(DV1.CurrentCell.RowIndex).Row
        '        e.Cancel = Not (RowDeleting(dr))
        '        If e.Cancel = False Then
        '            LblStatus.Text = " „ Õ–› «·„«œ…"
        '        End If
        '    Catch ex As Exception
        '        LblStatus.Text = "·„ Ì „ Õ–› «·„«œ…"
        '        e.Cancel = False
        '    End Try

        'Else
        '    e.Cancel = True
        'End If
        'LblRecorCount.Text = TblItems.Rows.Count.ToString()
    End Sub

    Private Sub DV1_UserDeletedRow(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewRowEventArgs) Handles DV1.UserDeletedRow
        RefreshNavigate()
        BtnQuery.Enabled = True
    End Sub

    'Private Sub DV1_RowsAdded(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewRowsAddedEventArgs) Handles DV1.RowsAdded
    '    BtnSave.Enabled = False
    '    If newRowNeeded Then
    '        newRowNeeded = False
    '        numberOfRows = numberOfRows + 1
    '    End If
    'End Sub

#Region "data store maintance"
    Const initialValue As Integer = -1

    Private Sub DV1_CellValueNeeded(ByVal sender As Object,
        ByVal e As DataGridViewCellValueEventArgs) _
        Handles DV1.CellValueNeeded

        If store.ContainsKey(e.RowIndex) Then
            ' Use the store if the e value has been modified 
            ' and stored.
            e.Value = store(e.RowIndex)
        ElseIf newRowNeeded AndAlso e.RowIndex = numberOfRows Then
            If DV1.IsCurrentCellInEditMode Then
                e.Value = initialValue
            Else
                ' Show a blank value if the cursor is just resting
                ' on the last row.
                e.Value = String.Empty
            End If
        Else
            e.Value = e.RowIndex
        End If
    End Sub
    Dim store As System.Collections.Generic.Dictionary(Of Integer, Integer) = New Dictionary(Of Integer, Integer)

    Private Sub dataGridView1_CellValuePushed(ByVal sender As Object,
        ByVal e As DataGridViewCellValueEventArgs) _
        Handles DV1.CellValuePushed

        store.Add(e.RowIndex, CInt(e.Value))

    End Sub
#End Region
    Private Function GetCountryDescr(ByVal CurVal As String) As String
        Dim Msg As String = ""
        Dim RR() As DataRow
        RR = TblCountry.Select("Cou_Code='" & Val(CurVal) & "'")
        If RR.Length <> 0 Then
            Msg = RR(0)("Cou_Descr").ToString()
        End If

        Return Msg
    End Function

    Private Function GetClassDescr(ByVal CurVal As String) As String
        Dim Msg As String = ""
        Dim RR() As DataRow
        RR = TblClasses.Select("Class_Code='" & CurVal & "'")
        If RR.Length <> 0 Then
            Msg = RR(0)(Lbl_ITM_Class.Tag).ToString()
        End If

        Return Msg
    End Function

    Private Function GetUnitDescr(ByVal CurVal As String) As String
        Dim Msg As String = ""
        Dim RR() As DataRow
        RR = TblUnits.Select("Uni_Code='" & Val(CurVal) & "'")
        If RR.Length <> 0 Then
            Msg = RR(0)(Lbl_ITM_UNIT.Tag).ToString()
        End If

        Return Msg
    End Function

    Private Function GetStopDescr(ByVal CurVal As String) As String
        Dim Msg As String = ""
        Dim RR() As DataRow
        RR = TblStopStatus.Select("IS_CODE=" & Val(CurVal) & "")
        If RR.Length <> 0 Then
            Msg = RR(0)(Lbl_ITM_STOP.Tag).ToString()
        End If

        Return Msg
    End Function

    'Private Sub DV1_CellValidating(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewCellValidatingEventArgs) Handles DV1.CellValidating
    '    Dim Col, Row As Int32
    '    Exit Sub
    '    Me.DV1.Rows(e.RowIndex).ErrorText = ""
    '    Dim newInteger As Integer

    '    ' Don't try to validate the 'new row' until finished 
    '    ' editing since there
    '    ' is not any point in validating its initial value.
    '    If DV1.Rows(e.RowIndex).IsNewRow Then Return
    '    If Not Integer.TryParse(e.FormattedValue.ToString(), newInteger) _
    '        OrElse newInteger < 0 Then

    '        'e.Cancel = True
    '        'Me.DV1.Rows(e.RowIndex).ErrorText = "the value must be a non-negative integer"

    '    End If

    '    Exit Sub
    '    Select Case e.ColumnIndex
    '        Case DV1.Columns(Txt_ITM_COUNTRY.Tag).Index
    '            Col = DV1.CurrentCell.ColumnIndex
    '            Row = DV1.CurrentCell.RowIndex
    '            DV1.Item(Lbl_ITM_Country.Tag, Row).Value = GetCountryDescr(e.FormattedValue)
    '            DV1.Item(Txt_ITM_COUNTRY.Tag, Row).Value = e.FormattedValue
    '        Case DV1.Columns(TXT_ITM_CLASS.Tag).Index
    '            Col = DV1.CurrentCell.ColumnIndex
    '            Row = DV1.CurrentCell.RowIndex
    '            DV1.Item(TXT_ITM_CLASS.Tag, Row).Value = e.FormattedValue
    '            DV1.Item(Lbl_ITM_Class.Tag, Row).Value = GetClassDescr(e.FormattedValue)
    '        Case DV1.Columns(Txt_ITM_UNIT.Tag).Index
    '            Col = DV1.CurrentCell.ColumnIndex
    '            Row = DV1.CurrentCell.RowIndex
    '            DV1.Item(Txt_ITM_UNIT.Tag, Row).Value = e.FormattedValue
    '            DV1.Item(Lbl_ITM_UNIT.Tag, Row).Value = GetUnitDescr(e.FormattedValue)
    '        Case DV1.Columns(Txt_ITM_STOP.Tag).Index
    '            Col = DV1.CurrentCell.ColumnIndex
    '            Row = DV1.CurrentCell.RowIndex
    '            DV1.Item(Txt_ITM_STOP.Tag, Row).Value = e.FormattedValue
    '            DV1.Item(Lbl_ITM_STOP.Tag, Row).Value = GetStopDescr(e.FormattedValue)
    '    End Select

    'End Sub

    Private Sub DV1_DataError(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewDataErrorEventArgs) Handles DV1.DataError
        e.Cancel = True
    End Sub

    Private Sub BtnClose_Click_1(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnClose.Click
        'Me.Close()
        DisplayList()
        Me.Hide()
    End Sub

    Private Sub Txt_ITM_COUNTRY_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Txt_ITM_COUNTRY.TextChanged
        Lbl_ITM_Country.Text = GetCountryDescr(Txt_ITM_COUNTRY.Text)
    End Sub

    Private Sub Txt_ITM_UNIT_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Txt_ITM_UNIT.TextChanged
        Lbl_ITM_UNIT.Text = GetUnitDescr(Txt_ITM_UNIT.Text)
    End Sub

    Private Sub TXT_ITM_CLASS_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles TXT_ITM_CLASS.TextChanged
        Lbl_ITM_Class.Text = GetClassDescr(TXT_ITM_CLASS.Text)
    End Sub

    Private Sub Txt_ITM_STOP_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Txt_ITM_STOP.TextChanged
        Lbl_ITM_STOP.Text = GetStopDescr(Txt_ITM_STOP.Text)
    End Sub

    Private Sub TabControl2_Selected(ByVal sender As System.Object, ByVal e As System.Windows.Forms.TabControlEventArgs) Handles TabControl2.Selected
        Static CurTab As Int16
        'Exit Sub
        Select Case e.TabPage.Name.ToUpper()
            Case TabItemsDetails.Name.ToUpper()
                Txt_ITM_CODE.Select()
                Txt_ITM_CODE.Focus()
                'BtnForm.Visible = False
                BtnForm.Visible = True
                BtnList.Visible = True
                ''BtnDelete.Enabled = True
                ' 'BtnSave.Enabled = True
                DV1.Refresh()
                BtnQuery.Visible = True
                BtnSearch.Visible = False
                BtnList.Enabled = True
                ' 'BtnForm.Enabled = True
                DV1.Visible = False
                ' ' BtnSave.Enabled = True
                CurTab = TabControl1.SelectedIndex
                DisplayIndex = TabControl1.SelectedIndex
            Case TabItemsList.Name.ToUpper()
                DV1.Select()
                BtnForm.Visible = True
                'BtnList.Visible = False
                ''BtnDelete.Enabled = True
                '' BtnSave.Enabled = True
                BtnQuery.Visible = True
                BtnSearch.Visible = False
                BtnList.Enabled = True
                '' BtnForm.Enabled = True
                DV1.Visible = True
                BtnSave.Enabled = False
                CurTab = TabControl1.SelectedIndex
                DisplayIndex = TabControl1.SelectedIndex
            Case TabQuery.Name.ToUpper()
                ''BtnDelete.Enabled = False
                '' BtnSave.Enabled = False
                BtnQuery.Visible = False
                BtnSearch.Visible = True
                DV1.Visible = False
                MyErrProv.Dispose()
                MyErrProv = New ErrorProvider()
                DisplayIndex = CurTab
                BtnForm.Visible = True

                BtnList.Visible = True

                'txt_Cus_CodeQ.Focus()
                'txt_Cus_CodeQ.Select()
                'txt_Cus_CodeQ.Focus()

        End Select

    End Sub

    Private Sub IN_FrmItems_Resize(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Resize

    End Sub

    Private Sub DV1_RowErrorTextChanged(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewRowEventArgs) Handles DV1.RowErrorTextChanged
        If e.Row.ErrorText = "" Then
            BtnAdd.Enabled = True
        Else
            BtnAdd.Enabled = False
        End If
    End Sub

    Private Sub BtnClassList_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnClassList.Click
        Dim Frm As New IN_FrmClassifications
        Frm.ShowSelectValue()
        Frm.ShowDialog(Me)
        RefClasses()
        If Frm.DialogResult = Windows.Forms.DialogResult.Yes Then

            TXT_ITM_CLASS.Text = Frm.ReturnField1
            Lbl_ITM_Class.Text = Frm.ReturnField2
        End If
        Frm.Dispose()
    End Sub

    Private Sub ToolStripButton3_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)

        If TblBarcodes Is Nothing Then
            Exit Sub
        ElseIf TblBarcodes.Rows.Count = 0 Then
            GetUPCs()
        End If


    End Sub

    Private Sub DVUPC_RowValidating(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewCellCancelEventArgs) Handles DVUPC.RowValidating
        Dim MyBool As Boolean

        If (e.RowIndex = DVUPC.NewRowIndex) Then
            Exit Sub
        End If

        If RowValidatedUPCYes = True Then
            Exit Sub
        End If
        'LblUPCCount.Text = TblBarcodes.Rows.Count.ToString()
        'MsgBox(DVUPC.Rows(e.RowIndex).GetState(e.RowIndex))
        MyBool = Not (CheckUPC(DVUPC.CurrentRow))
        BtnSave.Enabled = Not (MyBool)
        e.Cancel = MyBool
        If MyBool = True Then

            'MessageBox.Show(" √ﬂœ „‰ ≈œŒ«· «·»«—ﬂ‹‹Êœ.", "", MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1, MessageBoxOptions.RightAlign And MessageBoxOptions.RtlReading, False)
        Else
            Dim MM As String = Txt_ITM_CODE.Text.Trim
            'Txt_ITM_CODE.Text.trim = MM & " Re"
            'Txt_ITM_CODE.Text.trim = MM
            'DV1.BeginEdit(False)
            'DV1.Item("ITM_CODE", DV1.CurrentRow.Index).Value = DV1.Item("ITM_CODE", DV1.CurrentRow.Index).Value
        End If

    End Sub

    Private Sub txtCurRowToolStrip_TextChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles txtCurRowToolStrip.TextChanged
        If TblItems Is Nothing Then Exit Sub
        If DV1.CurrentCell Is Nothing Then Exit Sub
        MovePrevStripButton.Enabled = Not (DV1.CurrentCell.RowIndex = 0)
        FirstToolStripButton.Enabled = Not (DV1.CurrentCell.RowIndex = 0)
        NextToolStripButton.Enabled = Not (DV1.CurrentCell.RowIndex = (DV1.Rows.Count - 1))
        LastToolStripButton.Enabled = Not (DV1.CurrentCell.RowIndex = (DV1.Rows.Count - 1))
        txtCurRowToolStrip.Text = (DV1.CurrentCell.RowIndex + 1).ToString()
        Me.NavigateToolStrip.Visible = True
        'GetDataFromDataGrid()
    End Sub

    Private Sub GetDataFromDataGrid()
        Dim MyInd As Integer = DV1.CurrentCell.RowIndex  'Val(txtCurRowToolStrip.Text)
        Dim RR As DataRow = DVTbl(MyInd).Row
        Dim Dr As DataGridViewRow = DV1.Rows(MyInd)
        Dim Rec As DataRow
        Dim BranchTbl As DataTable
        Dim Msg As String


        Txt_ITM_CODE.Text = Dr.Cells(Txt_ITM_CODE.Tag.ToString()).Value & "" ' RR(Txt_ITM_CODE.Tag) & ""
        Txt_ITM_NAME.Text = Dr.Cells(Txt_ITM_NAME.Tag.ToString()).Value & "" 'RR(Txt_ITM_NAME.Tag) & ""
        Txt_ITM_NAME_EN.Text = Dr.Cells(Txt_ITM_NAME_EN.Tag.ToString()).Value & "" ' RR(Txt_ITM_NAME_EN.Tag) & ""
        Txt_ITM_NAME_SHORT.Text = Dr.Cells(Txt_ITM_NAME_SHORT.Tag.ToString()).Value & "" ' RR(Txt_ITM_NAME_SHORT.Tag) & ""
        Txt_ITM_UNIT.Text = Dr.Cells(Txt_ITM_UNIT.Tag.ToString()).Value & "" ' RR(Txt_ITM_UNIT.Tag) & ""
        TXT_ITM_CLASS.Text = Dr.Cells(TXT_ITM_CLASS.Tag.ToString()).Value & "" ' RR(TXT_ITM_CLASS.Tag) & ""
        Txt_ITM_COUNTRY.Text = Dr.Cells(Txt_ITM_COUNTRY.Tag.ToString()).Value & "" ' RR(Txt_ITM_COUNTRY.Tag) & ""
        Txt_ITM_TAX.Text = Val(Dr.Cells(Txt_ITM_TAX.Tag.ToString()).Value & "") 'Val(RR(Txt_ITM_TAX.Tag) & "")
        Txt_ITM_NOTES.Text = Dr.Cells(Txt_ITM_NOTES.Tag.ToString()).Value & ""  'RR(Txt_ITM_NOTES.Tag) & ""
        Txt_ITM_Carton.Text = Dr.Cells(Txt_ITM_Carton.Tag.ToString()).Value & ""  ' RR(Txt_ITM_Carton.Tag) & ""
        Lbl_ITM_QTY.Text = Dr.Cells(Lbl_ITM_QTY.Tag.ToString()).Value & ""  ' RR(Txt_ITM_Carton.Tag) & ""
        LBL_ITM_QTYONHAND.Text = Dr.Cells(LBL_ITM_QTYONHAND.Tag.ToString()).Value & ""  ' RR(Txt_ITM_Carton.Tag) & ""
        'Msg = "Select * from In_Branch_Items Where IB_ITEM='" & RR(Txt_ITM_CODE.Tag) & "' AND IB_BranchNO=" & MyDll.BranchNumber.ToString()
        Msg = "Select * from In_Branch_Items Where IB_ITEM='" & Dr.Cells(Txt_ITM_CODE.Tag.ToString()).Value & "" & "' AND IB_BranchNO=" & MyDll.BranchNumber.ToString()
        BranchTbl = MyDll.GetDataInventory(MyDll.UserName, Msg, "In_Branch_Items")
        If BranchTbl.Rows.Count = 0 Then
            Txt_IC_ITEM_MAXQTYSALE.Text = "0.000"
            Txt_ITM_PRICE.Text = "0.000"
            Txt_ITM_STOP.Text = "0"
        Else
            Rec = BranchTbl.Rows(0)
            Txt_IC_ITEM_MAXQTYSALE.Text = Format(Val(Rec("IB_ITEM_MAXQTYSALE") & ""), "0.000")
            Txt_ITM_PRICE.Text = Format(Val(Rec("IB_ITEM_PRICE") & ""), "0.000")
            Txt_ITM_STOP.Text = Val(Rec("IB_ITEMSTOP") & "")
            TXT_BARCODE11.Text = ""
        End If
        GetUPCs()
    End Sub



    Private Sub DVUPC_UserAddedRow(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewRowEventArgs) Handles DVUPC.UserAddedRow
        Dim RRFound() As DataRow
        Dim Ser As Int32
        'Dim IB_UPC As String = ""

        RRFound = TblBarcodes.Select("MAX(IB_Serial)>=IB_Serial and not(IB_Serial is null)", "IB_Serial DESC")
        If RRFound.Length = 0 Then
            'DVUPC.Item("IB_Serial", DV.Index).Value = 1 'MyDLL.GetMAXSerialID(ITM_CODE) + 1
            Ser = 1 'MyDLL.GetMAXSerialID(ITM_CODE) + 1
            'DVUPC.Item("IB_Serial", DV.Index).Value = Ser
            DVUPC.Item("IB_Serial", e.Row.Index - 1).Value = Ser
        Else
            DVUPC.Item("IB_Serial", e.Row.Index - 1).Value = RRFound(0)("IB_Serial") + 1
            'TblBarcodes.Rows(e.Row.Index - 1)("IB_Serial") = RRFound(0)("IB_Serial") + 1
        End If
        'DVUPC.Item("IB_Serial", e.Row.Index - 1).Value = 444
    End Sub

    Private Sub DVUPC_UserDeletingRow(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewRowCancelEventArgs) Handles DVUPC.UserDeletingRow

    End Sub

    Private Sub DV1_UserAddedRow(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewRowEventArgs) Handles DV1.UserAddedRow
        LblRecorCount.Text = DVTbl.Count.ToString()
    End Sub

    Private Sub IN_FrmItems_BindingContextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.BindingContextChanged

    End Sub



    Private Sub DVUPC_EditingControlShowing(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewEditingControlShowingEventArgs) Handles DVUPC.EditingControlShowing
        Select Case DVUPC.Columns(DVUPC.CurrentCell.ColumnIndex).Name.ToUpper()
            Case UCase("IB_UPC")
                If TxtItmUPC Is Nothing Then
                    TxtItmUPC = e.Control
                    AddHandler TxtItmUPC.KeyPress, AddressOf TxtItmUPC_KeyPress
                End If
        End Select

    End Sub

    Private Sub ChangeTreeFindColour(ByVal PNod As TreeNode)
        Dim Nod As TreeNode
        For Each Nod In PNod.Nodes
            Nod.ForeColor = Tv1.Nodes(0).ForeColor
            ChangeTreeFindColour(Nod)
        Next
    End Sub
    Private Sub NewQueryBranch()
        Btn_SearchNext.Visible = False
        BtnSearchBranch.Visible = True
        Tv1.SelectedNode = Tv1.Nodes(0)
        Tv1.CollapseAll()
        ChangeTreeFindColour(Tv1.Nodes(0))
    End Sub
    Private Sub TxtSearch_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles TxtSearch.TextChanged
        NewQueryBranch()
    End Sub

    Private Sub Tv1_AfterSelect(ByVal sender As System.Object, ByVal e As System.Windows.Forms.TreeViewEventArgs) Handles Tv1.AfterSelect
        Dim MyParent As New NodeClass
        Dim MyPath() As String

        MyParent = e.Node

        If (MyParent.Any_Level_Number) = 0 Then
            RefListQTY("")
        Else
            RefListQTY(MyParent.Any_FullPath)
        End If
    End Sub

    Private Sub RefListQTY(Optional ByVal MyFilter As String = "")
        Dim Tbl As DataTable
        Dim Msg As String = ""
        Dim RR As DataRow
        Dim Dr As DataGridViewRow = DV1.CurrentRow
        Dim Itm_Code As String = DV1.Item("Itm_Code", Dr.Index).Value.ToString()
        Dim Lst As ListViewItem

        'AND Sys_BRANCH.Bra_Main=1
        If MyFilter = "" Then
            Msg = "Select In_Stores_Items_Units.IU_Unit ,sum(In_Stores_Items_Units.IU_ITEMQTY) QTY, IN_Units.Uni_Descr  From In_Stores_Items_Units,IN_Units Where In_Stores_Items_Units.IU_Unit=IN_Units.Uni_Code  AND In_Stores_Items_Units.IU_Store  IN (SELECT Bra_Code FROM Sys_BRANCH WHERE Sys_BRANCH.Bra_Code=In_Stores_Items_Units.IU_Store ) AND IU_ITEM='" & Itm_Code & "' Group By In_Stores_Items_Units.IU_Unit , IN_Units.Uni_Descr "
        Else
            Msg = "Select In_Stores_Items_Units.IU_Unit ,sum(In_Stores_Items_Units.IU_ITEMQTY) QTY, IN_Units.Uni_Descr  From In_Stores_Items_Units,IN_Units Where In_Stores_Items_Units.IU_Unit=IN_Units.Uni_Code  AND In_Stores_Items_Units.IU_Store  IN (SELECT Bra_Code FROM Sys_BRANCH WHERE Sys_BRANCH.Bra_Code=In_Stores_Items_Units.IU_Store ) And (IU_Store='" & MyFilter & "' OR IU_Store like '" & MyFilter & ".%')  AND IU_ITEM='" & Itm_Code & "' Group By In_Stores_Items_Units.IU_Unit , IN_Units.Uni_Descr "
        End If

        Tbl = MyDll.GetDataInventory(MyDll.UserName, Msg, "In_Stores_Items_Units")
        LVQTY.Items.Clear()
        Try
            For i As Int32 = 0 To Tbl.Rows.Count - 1
                RR = Tbl.Rows(i)
                Lst = New ListViewItem((i + 1).ToString())
                Lst.SubItems(0).Text = 1
                Lst.SubItems.Add(RR("IU_Unit"))
                Lst.SubItems.Add(RR("Uni_Descr"))
                If RR("QTY") < 0 Then
                    Lst.SubItems.Add("( " & RR("QTY").ToString() & " )")
                Else
                    Lst.SubItems.Add(RR("QTY").ToString())
                End If

                'Lst.SubItems(1).Text = 1
                'Lst.SubItems(2).Text = 1
                LVQTY.Items.Add(Lst)
            Next
        Catch
        End Try
    End Sub

    Private Sub RefStore(Optional ByVal Num As String = "1")
        Dim Nod As NodeClass
        Dim MyTbl As DataTable = MyBranchDll.SelectBranch("Bra_Level=" & Num)
        Dim RR As DataRow
        TreeTbl = MyBranchDll.SelectBranch("2=1").Copy
        For i As Integer = 0 To MyTbl.Rows.Count - 1
            RR = MyTbl.Rows(i)
            Nod = New NodeClass
            Nod.Any_Level_Number = RR("Bra_Level")
            Nod.Any_ParentPath = RR("Bra_Parent") & ""
            Nod.Any_FullPath = RR("Bra_Code") & ""
            Nod.Any_Number = RR("Bra_Number")
            Nod.Name = RR("Bra_Code")
            Nod.Text = RR("Bra_Descr") & ""
            Tv1.Nodes(0).Nodes.Add(Nod)
            TreeTbl.ImportRow(RR)
            AddChild(Nod)
        Next
    End Sub
    Private Sub RefStoreQTY(Optional ByVal Num As String = "1")
        Dim Nod As NodeClass
        Dim MyTbl As DataTable = MyBranchDll.SelectBranch("Bra_Level=" & Num)
        Dim RR As DataRow
        TreeTblQty = MyBranchDll.SelectBranch("2=1").Copy
        For i As Integer = 0 To MyTbl.Rows.Count - 1
            RR = MyTbl.Rows(i)
            Nod = New NodeClass
            Nod.Any_Level_Number = RR("Bra_Level")
            Nod.Any_ParentPath = RR("Bra_Parent") & ""
            Nod.Any_FullPath = RR("Bra_Code") & ""
            Nod.Any_Number = RR("Bra_Number")
            Nod.Name = RR("Bra_Code")
            Nod.Text = RR("Bra_Descr") & ""
            TV2.Nodes(0).Nodes.Add(Nod)
            TreeTblQty.ImportRow(RR)
            AddChildQty(Nod)
        Next
    End Sub
    Private Sub AddChildQty(ByVal MyParent As NodeClass)
        Dim Nod As NodeClass
        Dim MyTbl As DataTable = MyBranchDll.SelectBranch("Bra_Parent='" & MyParent.Any_FullPath & "'")

        Dim RR As DataRow

        For i As Integer = 0 To MyTbl.Rows.Count - 1
            RR = MyTbl.Rows(i)
            Nod = New NodeClass
            Nod.Any_Level_Number = RR("Bra_Level")
            Nod.Any_ParentPath = RR("Bra_Parent") & ""
            Nod.Any_FullPath = RR("Bra_Code") & ""
            Nod.Any_Number = RR("Bra_Number")
            Nod.Name = RR("Bra_Code")
            Nod.Text = RR("Bra_Descr") & ""
            MyParent.Nodes.Add(Nod)
            TreeTblQty.ImportRow(RR)
            AddChildQty(Nod)
        Next
    End Sub
    Private Sub AddChild(ByVal MyParent As NodeClass)
        Dim Nod As NodeClass
        Dim MyTbl As DataTable = MyBranchDll.SelectBranch("Bra_Parent='" & MyParent.Any_FullPath & "'")

        Dim RR As DataRow

        For i As Integer = 0 To MyTbl.Rows.Count - 1
            RR = MyTbl.Rows(i)
            Nod = New NodeClass
            Nod.Any_Level_Number = RR("Bra_Level")
            Nod.Any_ParentPath = RR("Bra_Parent") & ""
            Nod.Any_FullPath = RR("Bra_Code") & ""
            Nod.Any_Number = RR("Bra_Number")
            Nod.Name = RR("Bra_Code")
            Nod.Text = RR("Bra_Descr") & ""
            MyParent.Nodes.Add(Nod)
            TreeTbl.ImportRow(RR)
            AddChild(Nod)
        Next
    End Sub

    Private Sub ToolStripButton1_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles ToolStripQuantities.Click
        If TblItems Is Nothing Then Exit Sub
        If DV1.CurrentRow Is Nothing Then Exit Sub
        Dim Dr As DataGridViewRow = DV1.CurrentRow
        If Dr.IsNewRow = True Then Exit Sub

        TabControl2.SelectedTab = TabItemsQTY
        RefBranch()
        GetBranchNode()
    End Sub

    Private Sub DoBranchSearch()
        RRFindBranch = TreeTbl.Select("Bra_Descr Like '" & TxtSearch.Text & "'")
        Btn_SearchNext.Enabled = Not (RRFindBranch.Length = 0)
        Btn_SearchNext.Visible = True
        BtnSearchBranch.Visible = False
        RowFoundBranchNumber = 0
        If (RRFindBranch.Length > 0) Then
            FindNextBranch()
        End If
    End Sub

    Private Sub GetBranchNode()
        Dim PK As String
        Dim BranchNo As String = MyDll.BranchNumber.ToString()
        Dim RRFind() As DataRow = TreeTbl.Select("Bra_Number=" & BranchNo & " AND Bra_LEVEL=1")
        Dim NodFind() As TreeNode
        Dim CurNod As TreeNode

        If (RRFind.Length > 0) Then
            PK = RRFind(0)("Bra_Code") 'MyVal
            NodFind = Tv1.Nodes(0).Nodes.Find(PK, True)
            For j As Integer = 0 To NodFind.Length - 1
                CurNod = NodFind(j)
                CurNod.Expand()
                CurNod.ExpandAll()
                CurNod.EnsureVisible()
                CurNod.ForeColor = Color.Red
                Tv1.SelectedNode = CurNod
                Tv1.Focus()
                Exit For
            Next j
        End If

    End Sub
    Private Sub GetBranchNode2()
        Dim PK As String
        Dim BranchNo As String = MyDll.BranchNumber.ToString()
        Dim RRFind() As DataRow = TreeTblQty.Select("Bra_Number=" & BranchNo & " AND Bra_LEVEL=1")
        Dim NodFind() As TreeNode
        Dim CurNod As TreeNode

        If (RRFind.Length > 0) Then
            PK = RRFind(0)("Bra_Code") 'MyVal
            NodFind = TV2.Nodes(0).Nodes.Find(PK, True)
            For j As Integer = 0 To NodFind.Length - 1
                CurNod = NodFind(j)
                CurNod.Expand()
                CurNod.ExpandAll()
                CurNod.EnsureVisible()
                CurNod.ForeColor = Color.Red
                TV2.SelectedNode = CurNod
                TV2.Focus()
                Exit For
            Next j
        End If

    End Sub
    Private Function FindNextBranch() As Boolean
        Dim PK As String
        Dim NodFind() As TreeNode
        Dim CurNod As TreeNode

        PK = RRFindBranch(RowFoundBranchNumber)("Bra_Code") 'MyVal
        NodFind = Tv1.Nodes(0).Nodes.Find(PK, True)
        For j As Integer = 0 To NodFind.Length - 1
            CurNod = NodFind(j)
            CurNod.Expand()
            CurNod.ExpandAll()
            CurNod.EnsureVisible()
            CurNod.ForeColor = Color.Red

            Tv1.SelectedNode = CurNod
            Tv1.Focus()
            Exit For
        Next j
        If RowFoundBranchNumber = (RRFindBranch.Length - 1) Then
            Btn_SearchNext.Enabled = False
            Return False
        Else
            RowFoundBranchNumber += 1
            Btn_SearchNext.Enabled = True
            Return True
        End If

    End Function

    Private Sub ToolStripButton2_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnSearchBranch.Click
        DoBranchSearch()
    End Sub

    Private Sub Btn_SearchNext_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Btn_SearchNext.Click
        FindNextBranch()
    End Sub



    Private Sub Txt_ITM_CODE_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles Txt_ITM_CODE.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub Txt_ITM_NAME_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles Txt_ITM_NAME.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub Txt_ITM_NAME_EN_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles Txt_ITM_NAME_EN.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub Txt_ITM_NAME_SHORT_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles Txt_ITM_NAME_SHORT.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub Txt_ITM_UNIT_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles Txt_ITM_UNIT.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub TXT_ITM_CLASS_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles TXT_ITM_CLASS.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub Txt_ITM_COUNTRY_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles Txt_ITM_COUNTRY.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub Txt_ITM_TAX_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles Txt_ITM_TAX.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub Txt_ITM_STOP_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles Txt_ITM_STOP.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub Txt_ITM_PRICE_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles Txt_ITM_PRICE.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub Txt_ITM_NOTES_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles Txt_ITM_NOTES.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub Txt_IC_ITEM_MAXQTYSALE_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles Txt_IC_ITEM_MAXQTYSALE.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub BtnCancel_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnCancel.Click
        If DV1.CurrentRow Is Nothing Then Exit Sub
        Dim DR As DataGridViewRow = DV1.Rows(DV1.CurrentRow.Index)
        Dim Rec As DataRow = DVTbl(DV1.CurrentCell.RowIndex).Row
        Dim Tbl As DataTable = TblItems.GetChanges(DataRowState.Added)
        TXT_BARCODE11.Text = ""
        If Rec.HasVersion(DataRowVersion.Original) = False Then
            'If (DV1.Item("ITM_CODE", DR.Index).Value & "") = "" Then
            DV1.Rows.RemoveAt(DR.Index)
            TabControl2.SelectedTab = TabItemsList
            TblItems.AcceptChanges()
            BtnCancel.Visible = False
            BtnForm.Enabled = False
            BtnSave.Enabled = False
            Btn_BranchPrice.Enabled = True
            Btn_Item_StoreQTY.Enabled = True
            ToolStripQuantities.Enabled = True
            BtnQuery.Enabled = True
            'End If
        End If


        Exit Sub
        If (Tbl Is Nothing) = False Then
            'Tbl.Rows(0).Delete()
            TblItems.Rows.Remove(TblItems.Rows(DV1.CurrentRow.Index))
            TblItems.AcceptChanges()
            TabControl2.SelectedTab = TabItemsList
        Else
            TblItems.RejectChanges()

        End If

        'DV1.Rows.Remove(DR)
        'If TblItems.Rows(DR.Index).RowState = DataRowState.Added Then
        '    TblItems.Rows.Remove(TblItems.Rows(DR.Index))
        '    TblItems.AcceptChanges()
        'End If

        BtnAdd.Enabled = True
        BtnSave.Enabled = False
        BtnForm.Enabled = False
        Me.NavigateToolStrip.Enabled = True
        BtnCancel.Visible = False

    End Sub

    Private Sub Panel1_Paint(ByVal sender As System.Object, ByVal e As System.Windows.Forms.PaintEventArgs) Handles Panel1.Paint

    End Sub

    Private Sub Btn_BranchPrice_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Btn_BranchPrice.Click
        If TblItems Is Nothing Then Exit Sub
        If DV1.CurrentRow Is Nothing Then Exit Sub
        Dim Dr As DataGridViewRow = DV1.CurrentRow
        If Dr.IsNewRow = True Then Exit Sub
        GetPriceItem()
        SetColumnVisible()
        TabControl2.SelectedTab = TabItemsPrice

    End Sub

    Private Sub GetPriceItem()
        Dim Dr As DataRow = DVTbl(Me.BindingContext(DVTbl).Position).Row
        Dim BranchNo As String = MyDll.BranchNumber.ToString()
        Dim Msg As String = "Select IB_ITEM,IB_BranchNO , IB_ITEMSTOP , IB_ITEMCOST ,IB_ITEMQTY , IB_ITEMDISCOUNT , IB_ITEM_PRICE , IB_ITEM_QTYDamage , IB_ITEM_MAXQTYSALE,Sys_BRANCH.Bra_Descr, In_Branch_Items.IB_ITEMSTOP , IN_ITEMS_Status.IS_Descr From In_Branch_Items,Sys_BRANCH,IN_ITEMS_Status Where In_Branch_Items.IB_ITEMSTOP=IN_ITEMS_Status.IS_Code AND In_Branch_Items.IB_BranchNO=Sys_BRANCH.Bra_Number AND IB_ITEM='" & Dr("ITM_CODE") & "' AND IB_BranchNO=" & BranchNo & " AND Bra_Number=" & BranchNo & " AND Bra_LEVEL=1"
        Dim Tbl As DataTable = MyDll.GetDataInventory(MyDll.UserName, Msg, "In_Branch_Items")
        DVBranchPrice.DataSource = Tbl
    End Sub
    Private Sub SetColumnVisible()
        Dim Bool As Boolean = False
        Dim i As Integer = 0
        Dim ColName As String
        For j As Int16 = 0 To DVBranchPrice.ColumnCount - 1

            DVBranchPrice.Columns(j).Visible = False

        Next

        For i = 0 To UBound(MYColumn)
            ColName = MYColumn(i, 0)
            If MYColumn(i, 1) = "True" Then
                DVBranchPrice.Columns(ColName).Visible = True
            Else
                DVBranchPrice.Columns(ColName).Visible = False
            End If
            DVBranchPrice.Columns(ColName).DisplayIndex = i + 1
            'DV1.Refresh()
        Next

    End Sub
    Private Sub GetColumnVisible()
        If Not (MYColumn Is Nothing) Then Exit Sub
        'If UBound(MYColumn) > 0 Then Exit Sub
        ReDim MYColumn(DVBranchPrice.Columns.Count - 1, 2)
        For j As Int16 = 0 To DVBranchPrice.Columns.Count - 1
            MYColumn(j, 0) = DVBranchPrice.Columns(j).Name.ToUpper()
            MYColumn(j, 1) = DVBranchPrice.Columns(j).Visible
        Next
    End Sub

    Private Sub BtnQuery_Click_1(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnQuery.Click
        If BtnQuery.Enabled = False Then Exit Sub
        If BtnQuery.Visible = False Then Exit Sub

        TabControl1.SelectedTab = TabQuery
        'NewQuery()
        Txt_ITM_CODE.Focus()
        BtnSearch.Visible = True
        BtnQuery.Visible = False
        BtnReturn.Visible = True
        Btn_cancelFilter.Visible = True
        BtnMainList.Visible = True
        ToolStrip1.Visible = True
    End Sub
    Private Sub NewQuery()
        Txt_ITM_CODE2.Text = ""

        Txt_ITM_NAME2.Text = ""

        Txt_ITM_NAME_EN2.Text = ""

        Txt_ITM_NAME_SHORT2.Text = ""

        Txt_ITM_UNIT2.Text = ""

        TXT_ITM_CLASS2.Text = ""

        Txt_ITM_COUNTRY2.Text = ""

        Txt_ITM_TAX2.Text = ""

        Txt_ITM_CODE2.Text = ""

        Txt_ITM_STOP2.Text = ""

        Txt_ITM_PRICE2.Text = ""

        Txt_ITM_PRICE3.Text = ""

        Txt_IC_ITEM_MAXQTYSALE2.Text = ""

        Txt_IC_ITEM_MAXQTYSALE3.Text = ""

        Txt_Barcode.Text = ""

        Txt_ITM_NOTES2.Text = ""

    End Sub

    Private Sub BtnSearch_Click_1(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnSearch.Click
        If BtnSearch.Enabled = False Then Exit Sub
        If BtnSearch.Visible = False Then Exit Sub

        DoSearch()
        BtnSearch.Visible = False
        BtnQuery.Visible = True
        BtnReturn.Visible = False
        Btn_cancelFilter.Visible = False
        BtnMainList.Visible = False
    End Sub

    Private Sub BtnUnitList_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnUnitList.Click

    End Sub

    Private Sub BtnClassList2_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnClassList2.Click
        Dim Frm As New IN_FrmClassifications
        Frm.ShowSelectValue()
        Frm.ShowDialog(Me)
        RefClasses()
        If Frm.DialogResult = Windows.Forms.DialogResult.Yes Then

            TXT_ITM_CLASS2.Text = Frm.ReturnField1
            Lbl_ITM_Class2.Text = Frm.ReturnField2
        End If
        Frm.Dispose()
    End Sub

    Private Sub BtnSTOPList_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnSTOPList.Click

    End Sub

    Private Sub BtnCartonList_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnCartonList.Click
        Dim Frm As New IN_FrmItemsCarton
        Dim Dr As DataRow = TblItems.Rows(Me.BindingContext(TblItems).Position)
        If Dr.HasVersion(DataRowVersion.Original) = False Then
            Frm.ItmCode = Txt_ITM_CODE.Text.Trim
        Else
            Frm.ItmCode = Dr.Item(Txt_ITM_CODE.Tag).ToString()
        End If
        Frm.RefCartoon()
        Frm.ShowDialog(Me)

        If Frm.DialogResult = Windows.Forms.DialogResult.Yes Then
            Txt_ITM_Carton.Text = Frm.ReturnField1
            Lbl_ITM_Carton.Text = Frm.ReturnField2

        End If
        Frm.Dispose()
        Txt_ITM_Carton.Focus()
        Txt_ITM_Carton.SelectAll()
    End Sub

    Private Sub Txt_ITM_Carton_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Txt_ITM_Carton.TextChanged
        Lbl_ITM_Carton.Text = GetCartonDescr(Txt_ITM_Carton.Text)
    End Sub
    Private Function GetCartonDescr(ByVal CurVal As String) As String
        Dim Msg As String = ""
        Dim RR() As DataRow
        RR = TblCartons.Select("IC_Code=" & Val(CurVal).ToString() & "")
        If RR.Length <> 0 Then
            Msg = RR(0)(Lbl_ITM_Carton.Tag).ToString()
        End If

        Return Msg
    End Function

    Private Sub Btn_Item_StoreQTY_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Btn_Item_StoreQTY.Click
        DisplayItemStoreQty()
    End Sub

    Private Sub TV2_AfterSelect(ByVal sender As System.Object, ByVal e As System.Windows.Forms.TreeViewEventArgs) Handles TV2.AfterSelect
        Dim MyParent As New NodeClass
        Dim MyPath() As String
        'If MsgQ.ToString() = "" Then
        'Exit Sub
        'End If
        MyParent = e.Node

        If (MyParent.Any_Level_Number) = 0 Then
            RefListItemsStoresQTY("")

        Else
            RefListItemsStoresQTY(MyParent.Any_FullPath)
        End If
    End Sub
    Private Function GetBranchNo(ByVal MyStore As String) As String
        Dim MyArr() As String = Split(MyStore, ".", , CompareMethod.Text)
        Return (MyArr(0))
    End Function

    Private Sub RefListItemsStoresQTY(Optional ByVal MyFilter As String = "")
        Dim Tbl As DataTable
        Dim Msg As String = ""
        Dim MsgB As String = ""
        Dim RR As DataRow
        Dim Lst As ListViewItem
        Dim TblStore, TblBranch As DataTable
        Dim MyDS As New GlobalDS

        'If MsgQ.ToString() = "" Then
        'Exit Sub
        'End If

        '  AND Sys_BRANCH.Bra_Main=1
        If MyFilter = "" Then
            If MsgQ.ToString() <> "" Then
                Msg = "Select IU_ITEM ITM_CODE,In_Items.ITM_NAME,sum(In_Stores_Items_Units.IU_ITEMQTY) ITM_QTYONHAND , In_Branch_Items.IB_ITEM_PRICE ITM_PRICE From In_Stores_Items_Units , In_Branch_Items ,In_Items Where  In_Branch_Items.IB_BranchNO=GetBranchNo(In_Stores_Items_Units.IU_Store) AND In_Branch_Items.IB_ITEM=In_Stores_Items_Units.IU_ITEM AND In_Stores_Items_Units.IU_ITEM=In_Items.ITM_CODE AND In_Stores_Items_Units.IU_Store NOT IN (SELECT Bra_Code FROM Sys_BRANCH WHERE Sys_BRANCH.Bra_Code=In_Stores_Items_Units.IU_Store ) AND IU_ITEM in (select ITM_CODE From In_Items Where " & MsgQ.ToString() & " ) Group By In_Stores_Items_Units.IU_ITEM ,In_Items.ITM_NAME , In_Branch_Items.IB_ITEM_PRICE  Having sum(In_Stores_Items_Units.IU_ITEMQTY)<>0 "
                'MsgB = "Select IB_ITEM ITM_CODE,IB_ITEM_PRICE ITM_PRICE From In_Branch_Items Where IB_ITEM in (select ITM_CODE From In_Items Where " & MsgQ.ToString() & " ) Order By In_Branch_Items.IB_ITEM "
            Else
                Msg = "Select IU_ITEM ITM_CODE,In_Items.ITM_NAME,sum(In_Stores_Items_Units.IU_ITEMQTY) ITM_QTYONHAND , In_Branch_Items.IB_ITEM_PRICE ITM_PRICE   From In_Stores_Items_Units , In_Branch_Items , In_Items Where In_Branch_Items.IB_BranchNO=GetBranchNo(In_Stores_Items_Units.IU_Store) AND In_Branch_Items.IB_ITEM=In_Stores_Items_Units.IU_ITEM AND In_Stores_Items_Units.IU_ITEM=In_Items.ITM_CODE AND In_Stores_Items_Units.IU_Store NOT IN (SELECT Bra_Code FROM Sys_BRANCH WHERE Sys_BRANCH.Bra_Code=In_Stores_Items_Units.IU_Store) and  IU_ITEM in (select ITM_CODE From In_Items) Group By In_Stores_Items_Units.IU_ITEM ,In_Items.ITM_NAME , In_Branch_Items.IB_ITEM_PRICE  Having sum(In_Stores_Items_Units.IU_ITEMQTY)<>0"
                'MsgB = "Select IB_ITEM ITM_CODE,IB_ITEM_PRICE ITM_PRICE From In_Branch_Items Where IB_ITEM in (select ITM_CODE From In_Items) Order By In_Branch_Items.IB_ITEM "
            End If
        Else
            'Msg = "Select In_Stores_Items_Units.IU_Unit ,sum(In_Stores_Items_Units.IU_ITEMQTY) QTY, IN_Units.Uni_Descr  From In_Stores_Items_Units,IN_Units Where In_Stores_Items_Units.IU_Unit=IN_Units.Uni_Code And (IU_Store='" & MyFilter & "' OR IU_Store like '" & MyFilter & ".%')  AND IU_ITEM='" & Itm_Code & "' Group By In_Stores_Items_Units.IU_Unit , IN_Units.Uni_Descr "
            If MsgQ.ToString() <> "" Then
                Msg = "Select IU_ITEM ITM_CODE,In_Items.ITM_NAME,sum(In_Stores_Items_Units.IU_ITEMQTY) ITM_QTYONHAND ,In_Branch_Items.IB_ITEM_PRICE ITM_PRICE  From In_Branch_Items,In_Stores_Items_Units , IN_ITEMS Where  In_Branch_Items.IB_BranchNO=GetBranchNo(In_Stores_Items_Units.IU_Store) AND In_Branch_Items.IB_ITEM=In_Stores_Items_Units.IU_ITEM AND In_Stores_Items_Units.IU_ITEM=In_Items.ITM_CODE AND (IU_Store='" & MyFilter & "' OR IU_Store like '" & MyFilter & ".%') AND In_Stores_Items_Units.IU_Store  IN (SELECT Bra_Code FROM Sys_BRANCH WHERE Sys_BRANCH.Bra_Code=In_Stores_Items_Units.IU_Store) AND IU_ITEM in (select ITM_CODE From In_Items Where " & MsgQ.ToString() & " ) Group By In_Stores_Items_Units.IU_ITEM ,In_Items.ITM_NAME , In_Branch_Items.IB_ITEM_PRICE  Having sum(In_Stores_Items_Units.IU_ITEMQTY)<>0"
                'MsgB = "Select IB_ITEM ITM_CODE,In_Items.ITM_NAME , IB_ITEM_PRICE ITM_PRICE From IN_ITEMS,In_Branch_Items Where In_Branch_Items.IB_ITEM=In_Items.ITM_CODE AND IB_BranchNO=" & GetBranchNo(MyFilter) & " AND IB_ITEM  in (select ITM_CODE From In_Items Where " & MsgQ.ToString() & " )  Order By In_Branch_Items.IB_ITEM "
            Else
                Msg = "Select IU_ITEM ITM_CODE,In_Items.ITM_NAME,sum(In_Stores_Items_Units.IU_ITEMQTY) ITM_QTYONHAND , In_Branch_Items.IB_ITEM_PRICE ITM_PRICE From IN_BRANCH_ITEMS,In_Stores_Items_Units , IN_ITEMS Where  In_Branch_Items.IB_BranchNO=GetBranchNo(In_Stores_Items_Units.IU_Store) AND In_Branch_Items.IB_ITEM=In_Stores_Items_Units.IU_ITEM AND In_Stores_Items_Units.IU_ITEM=In_Items.ITM_CODE AND (IU_Store='" & MyFilter & "' OR IU_Store like '" & MyFilter & ".%') AND In_Stores_Items_Units.IU_Store  IN (SELECT Bra_Code FROM Sys_BRANCH WHERE Sys_BRANCH.Bra_Code=In_Stores_Items_Units.IU_Store) AND IU_ITEM in (select ITM_CODE From In_Items ) Group By In_Stores_Items_Units.IU_ITEM ,In_Items.ITM_NAME,In_Branch_Items.IB_ITEM_PRICE Having sum(In_Stores_Items_Units.IU_ITEMQTY)<>0.000"
                'MsgB = "Select IB_ITEM ITM_CODE,In_Items.ITM_NAME , IB_ITEM_PRICE ITM_PRICE From IN_ITEMS,In_Branch_Items Where In_Branch_Items.IB_ITEM=In_Items.ITM_CODE AND IB_BranchNO=" & GetBranchNo(MyFilter) & " AND IB_ITEM  in (select ITM_CODE From In_Items )  Order By In_Branch_Items.IB_ITEM "

            End If
        End If

        '  TblStore = MyDS.Tables("IN_ITEMS_QUERY").Clone
        'TblBranch = MyDS.Tables("IN_ITEMS_QUERY").Clone

        ' TblStore.Merge(MyDll.GetDataInventory(MyDll.UserName,Msg, "In_Stores_Items_Units"))

        TblStore = MyDll.GetDataInventory(MyDll.UserName, Msg, "In_Stores_Items_Units")
        'TblBranch.Merge(MyDll.GetDataInventory(MyDll.UserName,MyDll.UserName, MsgB, "In_Branch_Items", False))
        'Tbl = MyDS.Tables("IN_ITEMS_QUERY").Clone ' TblItems.Clone
        'Tbl.Columns("ITM_QTYONHAND").DataType = System.Type.GetType("System.Double")
        Dim MyCol() As String = {"ITM_CODE", "ITM_NAME"}
        Tbl = DVTbl.ToTable(False, MyCol) 'TblItems.Clone
        'Tbl.Merge(DVTbl.ToTable(False, MyCol))
        Dim Col As DataColumn
Ret:
        For I As Integer = 0 To Tbl.Columns.Count - 1
            Col = Tbl.Columns(I)

            Select Case Tbl.Columns(I).ColumnName.ToUpper()
                Case "ITM_CODE", "ITM_NAME" ', "ITM_QTYONHAND", "ITM_PRICE"
                Case Else
                    Tbl.Columns.Remove(Col)
                    GoTo Ret
            End Select
        Next

        Dim colQty As DataColumn = New DataColumn("ITM_QTYONHAND")
        colQty.DataType = System.Type.GetType("System.Double")
        colQty.Namespace = "ITM_QTYONHAND"
        colQty.ColumnName = "ITM_QTYONHAND"
        Tbl.Columns.Add(colQty)

        Dim colPrice As DataColumn = New DataColumn("ITM_PRICE")
        colPrice.DataType = System.Type.GetType("System.Decimal")
        colPrice.Namespace = "ITM_PRICE"
        colPrice.ColumnName = "ITM_PRICE"
        Tbl.Columns.Add(colPrice)

        'TblStore.Merge(Tbl)
        'TblStore.Merge(TblBranch)
        'TblStore.Merge(TblBranch)
        'TblStore.Merge(TblBranch)
        'MsgBox(TblStore.Columns("ITM_PRICE").DataType.ToString)
        'Tbl.Merge(TblStore)
        'Tbl.Merge(TblBranch)

        'TblStore.Merge(Tbl)
        'TblStore.Merge(TblBranch)

        'TblBranch.Merge(Tbl)
        'Tbl.Merge(TblStore)

        DV2.DataSource = TblStore
    End Sub

    'Private Sub DV1_NewRowNeeded(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewRowEventArgs) Handles DV1.NewRowNeeded
    '    newRowNeeded = True
    'End Sub

    Private Sub Txt_SearchItem_GotFocus(ByVal sender As Object, ByVal e As System.EventArgs) Handles Txt_SearchItem.GotFocus
        If (Txt_SearchItem.Text.StartsWith("%") = True) And (Txt_SearchItem.Text.EndsWith("%") = True) Then
            Txt_SearchItem.Select(1, 0)
        End If
    End Sub

    Private Sub Txt_SearchItem_TextChanged(ByVal sender As Object, ByVal e As System.EventArgs) Handles Txt_SearchItem.TextChanged
        Dim MyFilter As String
        Dim I As Int32 = 0
        Dim DGCol As DataGridViewColumn = DV1.SortedColumn
        If DGCol Is Nothing Then Exit Sub
        Dim ColName As String = DGCol.Name
        Dim InPos As Int32 = 0

        If Txt_SearchItem.Text = "" Then
            DVTbl.RowFilter = ""
            If DV1.Rows.Count <> 0 Then

                DV1.CurrentCell = DV1.Item(ColName.ToString, 0)
                Exit Sub
            End If
        End If
        Select Case ColName.ToUpper
            Case "ITM_CODE", "ITM_NAME", "ITM_NOTES"
                MyFilter = DGCol.Name & "  Like '" & Txt_SearchItem.Text & "'"

            Case "ITM_QTYONHAND", "ITM_PRICE", "TotalPrice".ToUpper
                MyFilter = DGCol.Name & "=" & Txt_SearchItem.Text
        End Select

        Try
            DVTbl.RowFilter = MyFilter 'DGCol.Name & "=" & Txt_SearchItem.Text
            LblRecorCount.Text = DVTbl.Count.ToString()
        Catch ex As Exception
            ShowMsg("«·«œŒ«· Œ«ÿ∆.«·—Ã«¡ «· √ﬂœ „‰ «·»ÕÀ.", 0, MessageBoxButtons.OK, MySounds.None)
        End Try


        Exit Sub
        For I = DV1.CurrentCell.RowIndex To DV1.Rows.Count - 1
            InPos = InStr(DV1.Rows(I).Cells(DGCol.Name).Value & "", Txt_SearchItem.Text, CompareMethod.Text)
            If InPos > 0 Then
                DV1.CurrentCell = DV1.Item(ColName.ToString, I)
                Exit For
            End If
        Next

    End Sub

    Private Sub ToolStrip3_ItemClicked(ByVal sender As System.Object, ByVal e As System.Windows.Forms.ToolStripItemClickedEventArgs) Handles ToolStrip3.ItemClicked

    End Sub

    Private Sub Txt_SearchItem_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Txt_SearchItem.Click

    End Sub


    Private Sub DV1_CellContentClick(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewCellEventArgs) Handles DV1.CellContentClick

    End Sub

    Private Sub DV1_Sorted(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles DV1.Sorted
        Dim MyFilter As String
        Dim I As Int32 = 0
        Dim DGCol As DataGridViewColumn = DV1.SortedColumn
        If DGCol Is Nothing Then Exit Sub
        Dim ColName As String = DGCol.Name
        Dim InPos As Int32 = 0

        Select Case ColName.ToUpper
            Case "ITM_CODE", "ITM_NAME", "ITM_NOTES"

                Txt_SearchItem.Text = "%%"
                Txt_SearchItem.Focus()

            Case "ITM_QTYONHAND", "ITM_PRICE", "TotalPrice".ToUpper
                Txt_SearchItem.Text = ""
                Txt_SearchItem.Focus()
        End Select

    End Sub

    Private Sub Txt_ITM_PRICE2_KeyPress(ByVal sender As Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles Txt_ITM_PRICE2.KeyPress
        ' e.Handled = MyDll.CodeOnly(e.KeyChar, Txt_ITM_PRICE2)
    End Sub

    Private Sub Txt_ITM_PRICE3_KeyPress(ByVal sender As Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles Txt_ITM_PRICE3.KeyPress
        '  e.Handled = MyDll.CodeOnly(e.KeyChar, Txt_ITM_PRICE3)
    End Sub
    Private Sub BtnReturn_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnReturn.Click
        If BtnSearch.Enabled = False Then Exit Sub
        If BtnSearch.Visible = False Then Exit Sub

        TabControl1.SelectedTab = TabItems
        TabControl2.SelectedTab = TabItemsList

        BtnSearch.Visible = False
        BtnQuery.Visible = True
        BtnReturn.Visible = False
        Btn_cancelFilter.Visible = False
        NewQuery()
    End Sub

    Private Sub Btn_cancelFilter_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Btn_cancelFilter.Click
        NewQuery()
    End Sub

    Private Sub ToolStripButton3_Click_1(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles ToolStripButton3.Click
        TransQuery()
    End Sub
    Private Sub TransQuery()
        '"009,010"
        If TblItems Is Nothing Then Exit Sub
        If DV1.CurrentRow Is Nothing Then Exit Sub
        Dim Dr As DataGridViewRow = DV1.CurrentRow
        Dim Msg As String
        Dim Tbl As DataTable
        Dim RRFound() As DataRow
        Dim ITM_CODE As String = ""

        If Dr.IsNewRow = True Then Exit Sub
        ITM_CODE = Dr.Cells("ITM_CODE").Value & ""
        'SetColumnVisible()
        Msg = "SELECT IN_VCHHDR_TRANS.VCHT_TYPE, IN_VCHHDR_TRANS.VCHT_SERIAL, IN_VCHHDR_TRANS.VCHT_STATUS, " &
              " IN_VCHHDR_TRANS.VCHT_CURRENTDATE, IN_VCHHDR_TRANS.VCHT_NOTES, IN_VCHHDR_TRANS.VCHT_BY, SYS_VCHSTATUS.SVS_DESCR, " &
            " IN_VCHDTL_TRANS.VDTT_ITMCODE, IN_ITEMS.ITM_NAME ,  IN_VCHDTL_TRANS.VDTT_QTY , IN_VCHDTL_TRANS.VDTT_QTY ," &
            " IN_VCHDTL_TRANS.VDTT_PRICE , IN_VCHDTL_TRANS.VDTT_Old_PRICE , IN_VCHDTL_TRANS.VDTT_PRICE_difference ,  " &
            " IN_VCHDTL_TRANS.VDTT_TotalRow , IN_VCHHDR_TRANS.VCHT_TELEGRAM ,IN_VCHTYPE.VCH_DESCR ," &
            " IN_VCHHDR_TRANS.VCHT_INVOICE_DATE , IN_VCHHDR_TRANS.VCHT_Branch_INVOICE_NO,IN_VCHDTL_TRANS.VDTT_Current_UPC, IN_VCHDTL_TRANS.VDTT_New_UPC  " &
            " FROM IN_VCHHDR_TRANS " &
            " INNER JOIN SYS_VCHSTATUS ON IN_VCHHDR_TRANS.VCHT_STATUS = SYS_VCHSTATUS.SVS_NUMBER " &
            " INNER JOIN IN_VCHDTL_TRANS ON IN_VCHHDR_TRANS.VCHT_TYPE = IN_VCHDTL_TRANS.VDTT_TYPE AND " &
            " IN_VCHHDR_TRANS.VCHT_YEAR = IN_VCHDTL_TRANS.VDTT_YEAR And " &
            " IN_VCHHDR_TRANS.VCHT_SERIAL = IN_VCHDTL_TRANS.VDTT_NUMBER AND " &
            " IN_VCHHDR_TRANS.VCHT_BRANCHNO = IN_VCHDTL_TRANS.VDTT_BRANCHNO INNER JOIN " &
            " IN_ITEMS ON IN_VCHDTL_TRANS.VDTT_ITMCODE = IN_ITEMS.ITM_CODE " &
            " INNER JOIN IN_VCHTYPE ON IN_VCHHDR_TRANS.VCHT_TYPE = IN_VCHTYPE.VCH_CODE " &
            " WHERE  (IN_VCHHDR_TRANS.VCHT_TYPE = '" & CmbTrnType.SelectedValue & "'  " &
            " And IN_VCHDTL_TRANS.VDTT_ITMCODE='" & ITM_CODE & "' And VCHT_YEAR = " & txtYear.Text & " )" &
            " ORDER BY IN_VCHHDR_TRANS.VCHT_CURRENTDATE "

        ' " WHERE  (IN_VCHHDR_TRANS.VCHT_TYPE IN ('006','007','008','009','010','011','012','013','015','016','017','018') " & 
        DVItemLife.AutoGenerateColumns = False

        'mezo
        'Tbl = MyDll.GetDataInventory(MyDll.UserName,Msg, "IN_VCHDTL_TRANS")
        Tbl = MyDll.GetDataInventory(MyDll.UserName, Msg, "IN_VCHDTL_TRANS")

        RRFound = Tbl.Select("VCHT_TYPE='008' AND VCHT_STATUS in(1,2)", "VCHT_CURRENTDATE")

        If RRFound.Length > 0 Then
            Txt_FirstDate_Received.Text = Format(CDate(RRFound(0)("VCHT_CURRENTDATE")), "dd/MM/yyyy")
        End If

        Msg = "Select Max(CurDateTime) From IN_POSRECEIPT ,IN_POSRECEIPTDTL Where " &
        " IN_POSRECEIPT.CURYear=IN_POSRECEIPTDTL.CURYear AND " &
        " IN_POSRECEIPT.BranchNo=IN_POSRECEIPTDTL.BranchNo AND " &
        " IN_POSRECEIPT.POSNO=IN_POSRECEIPTDTL.POSNO AND " &
        " IN_POSRECEIPT.RECEIPTno=IN_POSRECEIPTDTL.RECEIPTno AND " &
        " IN_POSRECEIPT.POS_Status in (1,2) AND IN_POSRECEIPT.receiptType=1 AND " &
        " IN_POSRECEIPTDTL.itemno='" & ITM_CODE & "'"
        '   Msg = "Select IB_ITEM from IN_BRANCH_ITEMS where IB_ITEM='" & ITM_CODE & "' and IB_BRANCHNO=" & MyRemote.BranchNumber.ToString
        Dim Dates As DateTime = MyDll.GetDateInventory(Msg)
        tXT_LastDate_Sale.Text = Format(Dates, "dd/MM/yyyy")

        DVItemLife.DataSource = Tbl
        TabControl2.SelectedTab = TabItemLife

        'Msg = "Select Sum(itemQty) From IN_POSRECEIPT ,IN_POSRECEIPTDTL Where " & _
        '" IN_POSRECEIPT.CURYear=IN_POSRECEIPTDTL.CURYear AND " & _
        '" IN_POSRECEIPT.BranchNo=IN_POSRECEIPTDTL.BranchNo AND " & _
        '" IN_POSRECEIPT.POSNO=IN_POSRECEIPTDTL.POSNO AND " & _
        '" IN_POSRECEIPT.RECEIPTno=IN_POSRECEIPTDTL.RECEIPTno AND " & _
        '" IN_POSRECEIPT.POS_Status in (1,2) AND IN_POSRECEIPT.receiptType=1 AND " & _
        '" IN_POSRECEIPTDTL.itemno='" & ITM_CODE & "'"
        Msg = "Select nvl(IB_ITEM_SALESQTY,0) from IN_BRANCH_ITEMS where IB_ITEM='" & ITM_CODE & "' and IB_BRANCHNO=" & MyRemote.BranchNumber.ToString
        Dim Sale_Item As Double = MyDll.GetDoubleInventory(Msg)
        'Msg = "Select Sum(itemQty) From IN_POSRECEIPT ,IN_POSRECEIPTDTL Where " & _
        '        " IN_POSRECEIPT.CURYear=IN_POSRECEIPTDTL.CURYear AND " & _
        '        " IN_POSRECEIPT.BranchNo=IN_POSRECEIPTDTL.BranchNo AND " & _
        '        " IN_POSRECEIPT.POSNO=IN_POSRECEIPTDTL.POSNO AND " & _
        '        " IN_POSRECEIPT.RECEIPTno=IN_POSRECEIPTDTL.RECEIPTno AND " & _
        '        " IN_POSRECEIPT.POS_Status in (1,2) AND IN_POSRECEIPT.receiptType=2 AND " & _
        '        " IN_POSRECEIPTDTL.itemno='" & ITM_CODE & "'"

        Msg = "Select nvl(IB_ITEM_RETURNQTY,0) from IN_BRANCH_ITEMS where IB_ITEM='" & ITM_CODE & "' and IB_BRANCHNO=" & MyRemote.BranchNumber.ToString
        Dim Return_Item As Double = MyDll.GetDoubleInventory(Msg)
        Txt_Sales_Items.Text = (Sale_Item - Return_Item).ToString()
    End Sub

    Private Sub ToolStripButton4_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Btn_ItemsNotes.Click
        GetItemsNotes()
    End Sub

    Private Sub GetItemsNotes()
        If TblItems Is Nothing Then Exit Sub
        If DV1.CurrentRow Is Nothing Then Exit Sub
        If DV1.CurrentRow.IsNewRow = True Then Exit Sub
        Dim Dr As DataRow = DVTbl(DV1.CurrentRow.Index).Row
        Dim Msg As String = "Select * from In_Branch_Items_Notes Where IBN_ITEM='" & Dr("ITM_CODE") & "' AND IBN_BranchNO=" & MyDll.BranchNumber.ToString()
        If Not (TblNotes Is Nothing) Then
            TblNotes.Rows.Clear()
        End If
        DVItemsNotes.AutoGenerateColumns = False
        TblNotes = MyDll.GetDataInventory(MyDll.UserName, Msg, "In_Branch_Items_Notes")
        DVItemsNotes.DataSource = TblNotes.DefaultView
        TabControl2.SelectedTab = TabItemsNotes
    End Sub

    Private Sub DVItemsNotes_CellEndEdit(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewCellEventArgs) Handles DVItemsNotes.CellEndEdit
        BtnSaveNotes.Enabled = True
    End Sub

    Private Sub DVItemsNotes_CellValidating(ByVal sender As Object, ByVal e As System.Windows.Forms.DataGridViewCellValidatingEventArgs) Handles DVItemsNotes.CellValidating
        Select Case e.ColumnIndex
            Case DVItemsNotes.Columns("IBN_DATE").Index
                e.Cancel = Not (IsDate(e.FormattedValue))
                If e.Cancel = True Then
                    ShowMsg(" √ﬂœ „‰ «· «—ÌŒ «·„œŒ·.", 0, MessageBoxButtons.OK)
                End If
            Case Else
                e.Cancel = False
        End Select


    End Sub

    Private Sub DVItemsNotes_UserAddedRow(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewRowEventArgs) Handles DVItemsNotes.UserAddedRow
        DVItemsNotes.Item("IBN_SERIAL", e.Row.Index - 1).Value = GETMaxSerialNotes()
    End Sub

    Private Function GETMaxSerialNotes() As Int32
        If TblNotes Is Nothing Then Exit Function


        Dim DRFound() As DataRow = TblNotes.Select("1=1", "IBN_SERIAL", DataViewRowState.CurrentRows)

        If DRFound.Length = 0 Then
            Return 1

        Else

            Return (DRFound(DRFound.Length - 1)("IBN_SERIAL") + 1)
        End If

    End Function

    Private Sub DVItemsNotes_RowValidating(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewCellCancelEventArgs) Handles DVItemsNotes.RowValidating
        If DVItemsNotes.Tag = "0" Then
            e.Cancel = True
        End If
    End Sub

    Private Sub DVItemsNotes_RowsAdded(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewRowsAddedEventArgs) Handles DVItemsNotes.RowsAdded

    End Sub

    Private Sub BtnNew_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnNew.Click
        DVItemsNotes.AllowUserToAddRows = True
        Dim RR As DataRow = TblNotes.NewRow
        RR("IBN_SERIAL") = GETMaxSerialNotes()
        TblNotes.Rows.Add(RR)
        DVItemsNotes.AllowUserToAddRows = False
        DVItemsNotes.Tag = 0
        BtnNew.Enabled = False
        BtnSaveNotes.Enabled = True
        BtnDeleteNotes.Enabled = True
    End Sub

    Private Sub BtnSaveNotes_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnSaveNotes.Click
        BtnNew.Enabled = True
        BtnSaveNotes.Enabled = False
        DVItemsNotes.EndEdit()
        DVItemsNotes.Tag = "1"
        SaveAllNotes()
    End Sub

    Private Function SaveAllNotes() As Boolean
        Dim Itm As String = ""
        Dim RR As DataRow
        Dim Dr As DataRow
        Dim Rs As DataRowView = DVTbl(DV1.CurrentCell.RowIndex)

        If TblNotes Is Nothing Then
            Return False
        End If


        If Rs.Row.HasVersion(DataRowVersion.Original) = True Then
            Dr = Rs.Row
            Itm = Dr("ITM_CODE", DataRowVersion.Original) ' Dr.Row("ITM_CODE") ', DV1.CurrentRow.Index).Value
            Dr.EndEdit()
        Else
            Dr = Rs.Row
            Itm = Txt_ITM_CODE.Text.Trim  'Dr("ITM_CODE")
        End If

        Try

            For i As Int32 = 0 To TblNotes.Rows.Count - 1
                RR = TblNotes.Rows(i)
                If RR.RowState = DataRowState.Deleted Then
                    DeleteNotes(RR)
                ElseIf RR.RowState = DataRowState.Added Then
                    RR.EndEdit()
                    AddNotes(RR)
                Else 'If RR.RowState = DataRowState.Modified Then
                    RR.EndEdit()
                    UpdateNotes(RR)
                End If
            Next
            Dim Tbl As DataTable = TblNotes.GetChanges()
            If Not (Tbl Is Nothing) Then
                TblNotes.AcceptChanges()
            End If
        Catch ex As Exception

        End Try
        Return True
    End Function

    Private Function AddNotes(ByVal RR As DataRow) As Boolean
        Dim Msg As New StringBuilder("Insert Into In_Branch_Items_Notes(IBN_ITEM,IBN_BranchNO,IBN_SERIAL,IBN_DATE,IBN_Note) Values(")
        If RR.HasVersion(DataRowVersion.Original) = True Then
            Return False
        End If
        Dim Dr As DataRow = DVTbl(DV1.CurrentRow.Index).Row

        Msg = Msg.Append("'" & Dr("ITM_CODE") & "'")

        Msg = Msg.Append("," & MyDll.BranchNumber.ToString() & "")

        Msg = Msg.Append("," & RR("IBN_SERIAL") & "")

        Msg = Msg.Append(",TO_DATE('" & RR("IBN_DATE") & "','dd/mm/yyyy')")

        Msg = Msg.Append(",'" & RR("IBN_Note") & "'")

        Msg = Msg.Append(")")

        MyDll.DoCommandInventory(MyDll.UserName, Msg.ToString())

        Return True
    End Function
    Private Function UpdateNotes(ByVal RR As DataRow) As Boolean
        Dim Msg As New StringBuilder("Update In_Branch_Items_Notes Set ")
        Dim ColName As String = ""
        Dim DoUpdate As Boolean = False
        '(IBN_ITEM,IBN_BranchNO,IBN_SERIAL,IBN_DATE,IBN_Note) Values(")
        If RR.HasVersion(DataRowVersion.Original) = False Then
            Return False
        End If
        Dim Dr As DataRow = DVTbl(DV1.CurrentRow.Index).Row
        For i As Int32 = 0 To TblNotes.Columns.Count - 1
            ColName = TblNotes.Columns(i).ColumnName
            If RR(ColName, DataRowVersion.Original) & "" <> RR(ColName) & "" Then
                DoUpdate = True
                Exit For
            End If
        Next

        If DoUpdate = False Then
            Return True
        End If

        Msg = Msg.Append("IBN_ITEM='" & Dr("ITM_CODE") & "'")

        Msg = Msg.Append(",IBN_BranchNO=" & MyDll.BranchNumber.ToString() & "")

        Msg = Msg.Append(",IBN_SERIAL=" & RR("IBN_SERIAL") & "")

        Msg = Msg.Append(",IBN_DATE=TO_DATE('" & RR("IBN_DATE") & "','dd/mm/yyyy')")

        Msg = Msg.Append(",IBN_Note='" & RR("IBN_Note") & "'")

        Msg = Msg.Append(" Where IBN_ITEM='" & RR("IBN_ITEM", DataRowVersion.Original) & "' AND IBN_BranchNO=" & MyDll.BranchNumber.ToString() & " AND IBN_SERIAL=" & RR("IBN_SERIAL", DataRowVersion.Original) & "")

        MyDll.DoCommandInventory(MyDll.UserName, Msg.ToString())

        Return True
    End Function
    Private Function DeleteNotes(ByVal RR As DataRow) As Boolean
        Dim Msg As New StringBuilder("Delete In_Branch_Items_Notes ")
        If RR.HasVersion(DataRowVersion.Original) = False Then
            Return False
        End If
        If ShowMsg("Â· «‰  „ √ﬂœ „‰ Õ–› «·„·«ÕŸÂø", 0, MessageBoxButtons.YesNo, MySounds.None) <> Windows.Forms.DialogResult.Yes Then
            Return False
        End If

        Msg = Msg.Append(" Where IBN_ITEM='" & RR("IBN_ITEM", DataRowVersion.Original) & "" & "' AND IBN_BranchNO=" & MyDll.BranchNumber.ToString())
        MyDll.DoCommandInventory(MyDll.UserName, Msg.ToString())

        Return True
    End Function

    Private Sub BtnDeleteNotes_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnDeleteNotes.Click
        If ShowMsg("Â· √‰  „ √ﬂœ „‰ Õ–› «·„·«ÕŸÂ.", 0, MessageBoxButtons.YesNo, MySounds.None) <> Windows.Forms.DialogResult.Yes Then Exit Sub

        SaveAllNotes()
    End Sub

    Private Sub DVItemsNotes_UserDeletingRow(ByVal sender As System.Object, ByVal e As System.Windows.Forms.DataGridViewRowCancelEventArgs) Handles DVItemsNotes.UserDeletingRow
        If ShowMsg("Â· √‰  „ √ﬂœ „‰ Õ–› «·„·«ÕŸÂ.", 0, MessageBoxButtons.YesNo, MySounds.None) <> Windows.Forms.DialogResult.Yes Then
            e.Cancel = True
        Else
            e.Cancel = False
        End If


    End Sub

    Private Sub DVItemsNotes_UserDeletedRow(ByVal sender As Object, ByVal e As System.Windows.Forms.DataGridViewRowEventArgs) Handles DVItemsNotes.UserDeletedRow
        SaveAllNotes()
    End Sub

    Private Function SaveNotes() As Boolean
        Dim Msg As New StringBuilder("Update In_Branch_Items_Notes Set ")
        Dim ColName As String = ""
        Dim DoUpdate As Boolean = False
        Dim Itm As String = ""
        Dim RR As DataRow
        Dim Dr As DataRow
        Dim Rs As DataRowView = DVTbl(DV1.CurrentCell.RowIndex)

        If TblNotes Is Nothing Then
            Return False
        End If


        If Rs.Row.HasVersion(DataRowVersion.Original) = True Then
            Dr = Rs.Row
            Itm = Dr("ITM_CODE", DataRowVersion.Original) ' Dr.Row("ITM_CODE") ', DV1.CurrentRow.Index).Value
            Dr.EndEdit()
        Else
            Dr = Rs.Row
            Itm = Txt_ITM_CODE.Text.Trim  'Dr("ITM_CODE")
        End If

        '(IBN_ITEM,IBN_BranchNO,IBN_SERIAL,IBN_DATE,IBN_Note) Values(")

        Msg = Msg.Append("IBN_ITEM='" & Txt_ITM_CODE.Text.Trim & "'")

        Msg = Msg.Append(",IBN_BranchNO=" & MyDll.BranchNumber.ToString() & "")

        Msg = Msg.Append(" Where IBN_ITEM='" & Itm & "' AND IBN_BranchNO=" & MyDll.BranchNumber.ToString())

        MyDll.DoCommandInventory(MyDll.UserName, Msg.ToString())
        '7afi

        'Dim getFK_index As String = "select max(TRANSID) FROM In_Branch_Items_Notes_LOG"
        'Dim dt As DataTable = DO_Search(getFK_index, constr)
        'Dim j As Integer
        'For j = 0 To destenationM.Count - 1
        '    Dim ins_upc As String = "insert into in_midian(MARKET_ID,FK_INDEX,TBL_NAME) values(" & destenationM(j) & "," & dt.Rows(0).Item(0) & ",'In_Branch_Items_Notes')"
        '    Do_SQL(ins_upc, constr)
        'Next
    End Function
    Private Sub Txt_ITM_Carton_KeyDown(ByVal sender As System.Object, ByVal e As System.Windows.Forms.KeyEventArgs) Handles Txt_ITM_Carton.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub TextBox1_KeyDown(sender As Object, e As KeyEventArgs) Handles TextBox1.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub TextBox2_KeyDown(sender As Object, e As KeyEventArgs) Handles TextBox2.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub
    '0869050649903
    Dim ITMCODE_BYUPC As String = "0"
    Dim ITMCODE_BYITMCODE As String = "0"
    Dim Count_ITMCODE_BYUPC As Int32 = 0
    Dim ITMCODE_OLD As Int32 = 0
    Dim Count_UPC As Int32 = 0

    Private Sub TXT_BARCODE11_Validating(sender As Object, e As System.ComponentModel.CancelEventArgs)


    End Sub

    Private Sub Txt_ITM_CODE_Validating(sender As Object, e As System.ComponentModel.CancelEventArgs) Handles Txt_ITM_CODE.Validating
        Dim RR As DataRow
        Dim Mas As Long

        If Txt_ITM_CODE.Text = "" Then
            Exit Sub
        End If
        If DV1.CurrentCell Is Nothing Then
            Exit Sub
        End If

        If TabControl2.SelectedTab.Name.ToUpper() <> TabItemsDetails.Name.ToUpper() Then
            Exit Sub
        End If
        'If (DV1.Item("ITM_CODE", DV1.CurrentCell.RowIndex).Value & "" = "") Then
        'If (DVTbl(DV1.CurrentCell.RowIndex).RowVersion = DataRowVersion.Original) Then '.Item("ITM_CODE", DV1.CurrentCell.RowIndex).Value & "" = "") Then
        '    'RR = TblItems.Rows(DV1.CurrentRow.Index)
        '    Mas = MyDll.GetCountInventory("Select Count(*) from IN_ITEMS Where ITM_CODE='" & Txt_ITM_CODE.Text.Trim & "'") ' AND ITM_CODE<>'" & RR("ITM_CODE", DataRowVersion.Original) & "'")
        'Else
        '    'RR = TblItems.Rows(DV1.CurrentRow.Index)
        '    DVTbl(DV1.CurrentCell.RowIndex).EndEdit()
        '    Mas = MyDll.GetCountInventory("Select Count(*) from IN_ITEMS Where ITM_CODE='" & Txt_ITM_CODE.Text.Trim & "'  AND ITM_CODE<>'" & DV1.Item("ITM_CODE", DV1.CurrentCell.RowIndex).Value & "'")
        'End If

        If NewITM = True Then '.Item("ITM_CODE", DV1.CurrentCell.RowIndex).Value & "" = "") Then
            'RR = TblItems.Rows(DV1.CurrentRow.Index)
            Mas = MyDll.GetCountInventory("Select Count(*) from IN_ITEMS Where ITM_CODE='" & Txt_ITM_CODE.Text.Trim & "' ") '  AND ITM_CODE<>'" & DV1.Item("ITM_CODE", DV1.CurrentCell.RowIndex).Value & "' ")
        Else
            'RR = TblItems.Rows(DV1.CurrentRow.Index)
            DVTbl(DV1.CurrentCell.RowIndex).EndEdit()
            Mas = MyDll.GetCountInventory("Select Count(*) from IN_ITEMS Where ITM_CODE='" & Txt_ITM_CODE.Text.Trim & "'  AND ITM_CODE<>'" & DV1.Item("ITM_CODE", DV1.CurrentCell.RowIndex).Value & "'")
        End If

        Dim dt_ITM_NAME As DataTable
        Dim str As String = "SELECT ITM_NAME FROM ORION.IN_ITEMS " &
                            " Where ITM_CODE='" & Txt_ITM_CODE.Text.Trim & "' "

        dt_ITM_NAME = MyDll.GetDataInventory(MyDll.UserName, str, "ITM_NAME")
        Dim msg As String
        If Mas > 0 Then
            If ValidateItem = True Then
                msg = "—ﬁ‹„ «·„‹«œ…  " & Txt_ITM_CODE.Text.Trim & " „ÊÃÊœ „”»ﬁ« " & vbCrLf & dt_ITM_NAME.Rows(0).Item(0) & " "
                ShowMsg(msg, 0)
                e.Cancel = True
                Txt_ITM_CODE.Text = ""
                Txt_ITM_CODE.Focus()
            End If
        End If
    End Sub

    Private Sub TXT_BARCODE11_KeyDown(sender As Object, e As KeyEventArgs) Handles TXT_BARCODE11.KeyDown
        If e.KeyCode = Keys.Enter Then

            Dim RR As DataRow
            Dim Mas As Long
            Txt_ITM_CODE.Text = ""
            If TXT_BARCODE11.Text = "" Then
                Exit Sub
            End If
            If DV1.CurrentCell Is Nothing Then
                Exit Sub
            End If

            If TabControl2.SelectedTab.Name.ToUpper() <> TabItemsDetails.Name.ToUpper() Then
                Exit Sub
            End If

            '·”Êﬁ «·⁄ﬁ»… »„« ÌŒ’ ”⁄— «·„«œ…
            Dim Price As Double


            Dim CodeAqaba As String
            If BranchNo = "507" Then
                CodeAqaba = "33"
            Else
                CodeAqaba = "77"
            End If
            '·”Êﬁ «·⁄ﬁ»… »„« ÌŒ’ ”⁄— «·„«œ…



            Dim msg As String



            ''ToGetDataForUpdate Ã·» «·„Ê«œ „‰ «·÷»Êÿ«  
            Dim dt As DataTable
            If AshDll.OpenConnWithStr(IpStr) = 0 Then
                AshDll.OpenConn()
                Dim sql As String = "Select * From MARKETSPOS.VOCHERPRICE WHERE  ITEM_BAR LIKE '%' || " + TXT_BARCODE11.Text + " || '%'"

                '"Select DISTINCT  ARMYINV.GET_ITEM_PRICE  (RF1_STNO," + CodeAqaba + ") ITEM_PRICE,
                '                         DECODE(RF1_COST,'999.999' ,RF1_PRICE,RF1_COST) RF1_COST,
                '                         RF1_ENTER_DATE,
                '                         RF1_LINKNO,
                '                         RF1_STNO ,
                '                         REQ_SUPPLIER,
                '                            SYS_DESC,
                '                            SYS_DESCE,
                '                ITEM_BAR,
                '                GET_DESC1(130,REQ_SUPPLIER) DESC_SUPPLIER,SYS_ABBREV

                '                            FROM   ARMYINV.REQ_FOLLOW1 RF ,
                '                                   ARMYINV.MASTER_REQ,
                '                                   ARMYGEN.SYSTEMF,
                '                                   VOUCHER.ITEM_BARCODE VW
                '                            WHERE  SYS_MAJOR        = 100
                '                            AND    TO_CHAR(VW.FLAG) = '1' 
                '                            AND    RF1_LINKNO       = REQ_LINKNO
                '                            AND    VW.ITEM_NO       = RF1_STNO
                '                            AND    SYS_MINOR        = RF1_STNO
                '                            AND    RF1_LINKNO       = (SELECT DISTINCT MAX( RF1_LINKNO) FROM ARMYINV.REQ_FOLLOW1 WHERE RF1_STNO = RF.RF1_STNO)
                '                            AND    RF1_STNO           IN (SELECT ITEM_NO FROM VOUCHER.ITEM_BARCODE WHERE  ITEM_BAR LIKE '%' || " + TXT_BARCODE11.Text + " || '%' AND ITEM_NO=RF.RF1_STNO )"

                dt = AshDll.GetOledDt(sql, "TT")
                ''ToGetDataForUpdate Ã·» «·„Ê«œ „‰ «·÷»Êÿ«  


                Try
                    '·”Êﬁ «·⁄ﬁ»… »„« ÌŒ’ ”⁄— «·„«œ…

                    If BranchNo = "507" Then
                        Price = dt.Rows(0)("ITEM_PRICE2").ToString()
                    Else
                        Price = dt.Rows(0)("ITEM_PRICE1").ToString()
                    End If
                    '·”Êﬁ «·⁄ﬁ»… »„« ÌŒ’ ”⁄— «·„«œ…


                    Try
                        ITMCODE_BYUPC = MyDll.GetCountInventory("Select IB_ITEM,IB_UPC,IB_SERIAL,Created_Date,Modified_Date,Created_User,Modified_User  From IN_ITEMS_UPC Where 1=1  AND IB_UPC like '%'||" + TXT_BARCODE11.Text.Trim + "||'%' Order by IB_UPC ").ToString().Trim()
                    Catch ex As Exception
                        ITMCODE_BYUPC = ""

                    End Try
                    Try
                        ITMCODE_BYITMCODE = MyDll.GetCountInventory("SELECT ITM_CODE FROM ORION.IN_ITEMS Where 1=1  AND ITM_CODE like '%'||" + dt.Rows(0)("RF1_STNO").ToString() + "||'%' ").ToString().Trim()
                    Catch ex As Exception
                        ITMCODE_BYITMCODE = ""
                    End Try
                    Count_UPC = dt.Rows.Count
                    Dim i As Int16
                    Count_ITMCODE_BYUPC = 0
                    ITMCODE_OLD = 0
                    For i = 0 To dt.Rows.Count
                        Dim itmcodelocal As Int32 = MyDll.GetIntegerInventory("Select IB_ITEM,IB_UPC,IB_SERIAL,Created_Date,Modified_Date,Created_User,Modified_User  From IN_ITEMS_UPC Where 1=1  AND IB_UPC like '%'||" + dt.Rows(i)("ITEM_BAR").ToString() + "||'%' Order by IB_UPC ")
                        If itmcodelocal > 0 Then
                            Count_ITMCODE_BYUPC = Count_ITMCODE_BYUPC + 1
                            If itmcodelocal <> dt.Rows(0)("RF1_STNO").ToString() Then
                                ITMCODE_OLD = itmcodelocal
                            End If

                        End If
                    Next
                Catch ex As Exception

                End Try


                ' Ash »ÕÀ ⁄‰ «·„«œ… œ«Œ· «·”Êﬁ „‰ Œ·«· «·»«—ﬂÊœ Ê«·—ﬁ„ «·„«œ…
                If NewITM = True Then '.Item("ITM_CODE", DV1.CurrentCell.RowIndex).Value & "" = "") Then
                    'RR = TblItems.Rows(DV1.CurrentRow.Index)

I:                  If ITMCODE_BYUPC <> "0" Then
                        Txt_ITM_CODE.Text = ITMCODE_BYUPC
                    ElseIf ITMCODE_BYITMCODE <> "0" Then
                        Txt_ITM_CODE.Text = ITMCODE_BYITMCODE
                    End If


                    'Txt_ITM_CODE.Text = MyDll.GetCountInventory("Select IB_ITEM,IB_UPC,IB_SERIAL,Created_Date,Modified_Date,Created_User,Modified_User  From IN_ITEMS_UPC Where 1=1  AND IB_UPC like '%'||" + TXT_BARCODE11.Text.Trim + "||'%' Order by IB_UPC ").ToString()
                    Mas = MyDll.GetCountInventory("Select Count(*) from IN_ITEMS Where ITM_CODE='" & Txt_ITM_CODE.Text.Trim & "' ") '  AND ITM_CODE<>'" & DV1.Item("ITM_CODE", DV1.CurrentCell.RowIndex).Value & "' ")
                Else
                    GoTo I
                    'If ITMCODE_BYUPC <> "0" Then
                    '    Txt_ITM_CODE.Text = ITMCODE_BYUPC
                    'ElseIf ITMCODE_BYITMCODE <> "0" Then
                    '    Txt_ITM_CODE.Text = ITMCODE_BYITMCODE
                    'End If

                    ''RR = TblItems.Rows(DV1.CurrentRow.Index)
                    'DVTbl(DV1.CurrentCell.RowIndex).EndEdit()
                    'Mas = MyDll.GetCountInventory("Select Count(*) from IN_ITEMS Where ITM_CODE='" & Txt_ITM_CODE.Text.Trim & "'") '  AND ITM_CODE<>'" & DV1.Item("ITM_CODE", DV1.CurrentCell.RowIndex).Value & "'")
                End If
                ' Ash »ÕÀ ⁄‰ «·„«œ… œ«Œ· «·”Êﬁ „‰ Œ·«· «·»«—ﬂÊœ Ê«·—ﬁ„ «·„«œ…




                '·Ã·» «”„ «·„«œ…
                Dim dt_ITM_NAME As DataTable
                Dim str As String = "SELECT ITM_NAME FROM ORION.IN_ITEMS " &
                                        " Where ITM_CODE='" & Txt_ITM_CODE.Text.Trim & "' "

                dt_ITM_NAME = MyDll.GetDataInventory(MyDll.UserName, str, "ITM_NAME")
                '·Ã·» «”„ «·„«œ…


                '«· «ﬂœ „‰ «·„«œ… „œŒ·… „”»ﬁ« ⁄«·”Êﬁ «„ ·«
                If Mas > 0 Then

                    'If ValidateItem = True Then
                    msg = "»«—ﬂÊœ —ﬁ„ " & TXT_BARCODE11.Text.Trim & " „ÊÃ‹Êœ " & vbCrLf & dt_ITM_NAME.Rows(0).Item(0) & " ·„«œ… —ﬁ„ " & Txt_ITM_CODE.Text.Trim & ""
                    ShowMsg(msg, 0)
                    'a.Cancel = True


                    If Txt_ITM_CODE.Text.Trim <> dt.Rows(0)("RF1_STNO").ToString() Then

                        msg = "Â–« «·»«—ﬂÊœ „⁄—› ⁄·Ï „«œ… „Œ ·›… Ì—ÃÏ «·⁄„· ⁄·Ï ‰ﬁ· «·»«—ﬂÊœ «Ê  Õ—Ì—Â ·  „ﬂ‰ „‰ ⁄„·Ì… «·«œŒ«· , Â·  —Ìœ ‰ﬁ· «·»«—ﬂÊœøø"
                        If ShowMsgYesNo(msg, 0) = DialogResult.Yes Then
                            Me.Dispose()
                            With IN_FrmMemos_Barcodes_LIST_LOCAL
                                .MdiParent = MDIForm
                                .Parent = MDIForm.FrmPanel
                                .Location = New Point(((MDIForm.FrmPanel.Width) - .Width) / 2, ((MDIForm.FrmPanel.Height) - .Height) / 2)
                                .Show()
                            End With

                        End If
                    Else
                        GoTo A
                    End If

                Else
A:
                    If dt.Rows.Count = 0 Then
                        msg = "»«—ﬂÊœ  " & TXT_BARCODE11.Text.Trim & " €Ì— „ÊÃÊœ ›Ì ﬁÊ«⁄œ «·»Ì«‰«  «· Ã«—Ì Ì—ÃÏ „—«Ã⁄… «·‘⁄»… «· Ã«—Ì… ﬁ”„ «·»«—ﬂÊœ "
                        ShowMsg(msg, 0)
                    Else
                        Try




                            Txt_ITM_NAME.Text = dt.Rows(0)("SYS_DESC").ToString()
                            Txt_ITM_NAME_SHORT.Text = dt.Rows(0)("SYS_DESC").ToString()
                            Txt_Barcode.Text = dt.Rows(0)("ITEM_BAR").ToString()
                            Txt_ITM_CODE.Text = dt.Rows(0)("RF1_STNO").ToString()
                            Txt_ITM_PRICE.Text = Price   'dt.Rows(0)("ITEM_PRICE").ToString()



                            'sql = "SELECT ITEM_BAR as IB_UPC              
                            'FROM   ARMYINV.REQ_FOLLOW1 RF ,
                            '       ARMYINV.MASTER_REQ,
                            '       ARMYGEN.SYSTEMF,
                            '       VOUCHER.ITEM_BARCODE VW
                            'WHERE  SYS_MAJOR        = 100
                            'AND    TO_CHAR(VW.FLAG) = '1' 
                            'AND    RF1_LINKNO       = REQ_LINKNO
                            'AND    VW.ITEM_NO       = RF1_STNO
                            'AND    SYS_MINOR        = RF1_STNO
                            'AND    RF1_LINKNO       = (SELECT DISTINCT MAX( RF1_LINKNO) FROM ARMYINV.REQ_FOLLOW1 WHERE RF1_STNO = RF.RF1_STNO)
                            'AND    RF1_STNO           IN (SELECT ITEM_NO FROM VOUCHER.ITEM_BARCODE WHERE  RF1_STNO LIKE '%' || " + Txt_ITM_CODE.Text + " || '%' AND ITEM_NO=RF.RF1_STNO )"

                            sql = "Select ITEM_BAR as IB_UPC  From MARKETSPOS.VOCHERPRICE WHERE  RF1_STNO LIKE '%' || " + Txt_ITM_CODE.Text + " || '%'"
                            dt.Rows.Clear()
                            ' MyDll.GetDataInventory(MyDll.UserName,sql, "TTT")
                            dt = AshDll.GetOledDt(sql, "TTT")




                            ''··„ﬁ«—‰… »Ì‰ «·»«—ﬂÊœ«  «·„ÊÃÊœ… „”»ﬁ« „⁄ «·»«—ﬂÊœ«  «·ÃœÌœ…

                            'Dim DropUPC As New DataTable
                            'Dim MIN, MAX As Integer
                            'If dt.Rows.Count >= DropUPC.Rows.Count - 1 Then
                            '    MAX = dt.Rows.Count
                            '    MIN = DropUPC.Rows.Count - 1
                            'Else
                            '    MIN = dt.Rows.Count
                            '    MAX = DropUPC.Rows.Count - 1
                            'End If
                            ''··„ﬁ«—‰… »Ì‰ «·»«—ﬂÊœ«  «·„ÊÃÊœ… „”»ﬁ« „⁄ «·»«—ﬂÊœ«  «·ÃœÌœ…


                            'DropUPC.Columns.Add("IB_UPC", GetType(String))
                            'For a As Int32 = 0 To MAX
                            '    For b As Int32 = 0 To MIN
                            '        Try
                            '            If dt.Rows(b)(0).ToString() <> DVUPC.Rows(a).Cells("IB_UPC").Value.ToString() Then
                            '                DropUPC.Rows.Add(DVUPC.Rows(a).Cells("IB_UPC").Value)
                            '            End If
                            '        Catch ex As Exception

                            '        End Try
                            '    Next

                            'Next

                            ''··„ﬁ«—‰… »Ì‰ «·»«—ﬂÊœ«  «·„ÊÃÊœ… „”»ﬁ« „⁄ «·»«—ﬂÊœ«  «·ÃœÌœ…


                            DVUPC.AutoGenerateColumns = False
                            DVUPC.DataSource = dt
                            GetUPCsFrom22(dt)


                        Catch ex As Exception

                        End Try
                    End If

                End If


                'End If
                'End If
            Else

                Dim dt2 As DataTable
                Try
                    If AshDll.OpenConnWithStr(IpStr) = 0 Then
                        AshDll.OpenConn()


                        '    Dim sql As String = "SELECT DISTINCT  ARMYINV.GET_ITEM_PRICE  (RF1_STNO," + CodeAqaba + ") ITEM_PRICE,
                        '         DECODE(RF1_COST,'999.999' ,RF1_PRICE,RF1_COST) RF1_COST,
                        '         RF1_ENTER_DATE,
                        '         RF1_LINKNO,
                        '         RF1_STNO ,
                        '         REQ_SUPPLIER,
                        '            SYS_DESC,
                        '            SYS_DESCE,
                        'ITEM_BAR,
                        'GET_DESC1(130,REQ_SUPPLIER) DESC_SUPPLIER,SYS_ABBREV

                        '            FROM   ARMYINV.REQ_FOLLOW1 RF ,
                        '                   ARMYINV.MASTER_REQ,
                        '                   ARMYGEN.SYSTEMF,
                        '                   VOUCHER.ITEM_BARCODE VW
                        '            WHERE  SYS_MAJOR        = 100
                        '            AND    TO_CHAR(VW.FLAG) = '1' 
                        '            AND    RF1_LINKNO       = REQ_LINKNO
                        '            AND    VW.ITEM_NO       = RF1_STNO
                        '            AND    SYS_MINOR        = RF1_STNO
                        '            AND    RF1_LINKNO       = (SELECT DISTINCT MAX( RF1_LINKNO) FROM ARMYINV.REQ_FOLLOW1 WHERE RF1_STNO = RF.RF1_STNO)
                        '            AND    RF1_STNO           IN (SELECT ITEM_NO FROM VOUCHER.ITEM_BARCODE WHERE  ITEM_BAR LIKE '%' || " + TXT_BARCODE11.Text + " || '%' AND ITEM_NO=RF.RF1_STNO )"

                        Dim sql As String = "Select * From MARKETSPOS.VOCHERPRICE WHERE  ITEM_BAR LIKE '%' || " + TXT_BARCODE11.Text + " || '%'"

                        dt2 = AshDll.GetOledDt(sql, "TT")

                        '·”Êﬁ «·⁄ﬁ»… »„« ÌŒ’ ”⁄— «·„«œ…

                        If BranchNo = "507" Then
                            Price = dt.Rows(0)("ITEM_PRICE2").ToString()
                        Else
                            Price = dt.Rows(0)("ITEM_PRICE1").ToString()
                        End If
                        '·”Êﬁ «·⁄ﬁ»… »„« ÌŒ’ ”⁄— «·„«œ…


                        If dt2.Rows(0)("ITEM_PRICE").ToString() = "0" Then
                            msg = "»«—ﬂÊœ  " & TXT_BARCODE11.Text.Trim & " €Ì— „ÊÃÊœ ›Ì ﬁÊ«⁄œ «·»Ì«‰«   Ì—ÃÏ „—«Ã⁄… «·‘⁄»… «· Ã«—Ì… ﬁ”„ «·»«—ﬂÊœ "
                            ShowMsg(msg, 0)
                            TXT_BARCODE11.Text = ""
                        Else
                            Txt_ITM_NAME.Text = dt2.Rows(0)("SYS_DESC").ToString()
                            Txt_ITM_NAME_SHORT.Text = dt2.Rows(0)("SYS_DESC").ToString()
                            Txt_Barcode.Text = dt2.Rows(0)("ITEM_BAR").ToString()
                            Txt_ITM_CODE.Text = dt2.Rows(0)("RF1_STNO").ToString()
                            Txt_ITM_PRICE.Text = Price 'dt2.Rows(0)("ITEM_PRICE").ToString()





                            '         sql = "SELECT ITEM_BAR as IB_UPC              
                            'FROM   ARMYINV.REQ_FOLLOW1 RF ,
                            '       ARMYINV.MASTER_REQ,
                            '       ARMYGEN.SYSTEMF,
                            '       VOUCHER.ITEM_BARCODE VW
                            'WHERE  SYS_MAJOR        = 100
                            'AND    TO_CHAR(VW.FLAG) = '1' 
                            'AND    RF1_LINKNO       = REQ_LINKNO
                            'AND    VW.ITEM_NO       = RF1_STNO
                            'AND    SYS_MINOR        = RF1_STNO
                            'AND    RF1_LINKNO       = (SELECT DISTINCT MAX( RF1_LINKNO) FROM ARMYINV.REQ_FOLLOW1 WHERE RF1_STNO = RF.RF1_STNO)
                            'AND    RF1_STNO           IN (SELECT ITEM_NO FROM VOUCHER.ITEM_BARCODE WHERE  RF1_STNO LIKE '%' || " + Txt_ITM_CODE.Text + " || '%' AND ITEM_NO=RF.RF1_STNO )"

                            sql = "Select ITEM_BAR as IB_UPC  From MARKETSPOS.VOCHERPRICE WHERE  RF1_STNO LIKE '%' || " + Txt_ITM_CODE.Text + " || '%'"

                            dt2.Rows.Clear()
                            dt2 = AshDll.GetOledDt(sql, "TT")
                            DVUPC.AutoGenerateColumns = False
                            DVUPC.DataSource = dt2

                            GetUPCsFrom22(dt2)

                        End If
                    Else
                        If AshDll.ConnErr = 1 Then
                            If ShowMsg("·« ÌÊÃœ « ’«· ”Ì „ › Õ «·Œ«‰«  ·≈œŒ«· «·„«œ… «·Õ«·Ì… ·≈€—«÷ «·«” ·«„ ›ﬁÿ Ê·«  ﬂÊ‰ ›⁄«·… ⁄·Ï ‰Ÿ«„ «·»Ì⁄ Â·  —Ìœ «·„ «»⁄…ø", 0, MessageBoxButtons.YesNo, MySounds.None) = Windows.Forms.DialogResult.Yes Then

                                Txt_ITM_CODE.Text = ""
                                Txt_ITM_CODE.Enabled = True
                                Txt_ITM_NAME.Enabled = True
                                BtnCartonList.Enabled = True
                                BtnCountryList.Enabled = True
                                BtnSTOPList.Enabled = True
                                BtnCountryList.Enabled = True
                                Txt_ITM_NAME_EN.Enabled = True
                                Txt_ITM_NAME_SHORT.Enabled = True
                                Txt_ITM_UNIT.Enabled = True
                                Txt_ITM_Carton.Enabled = True
                                Txt_ITM_COUNTRY.Enabled = True
                                Txt_ITM_STOP.Text = "5"
                                Txt_ITM_STOP.Enabled = False
                                Txt_ITM_PRICE.Enabled = True
                                Txt_IC_ITEM_MAXQTYSALE.Enabled = True
                                Txt_ITM_TAX.Enabled = True
                                DVUPC.Enabled = True
                            End If
                        End If
                    End If



                Catch ex As Exception


                    msg = "»«—ﬂÊœ  " & TXT_BARCODE11.Text.Trim & " €Ì— „ÊÃÊœ ›Ì ﬁÊ«⁄œ «·»Ì«‰«  Ì—ÃÏ „—«Ã⁄… «·‘⁄»… «· Ã«—Ì… ﬁ”„ «·»«—ﬂÊœ "
                    ShowMsg(msg, 0)
                    TXT_BARCODE11.Text = ""
                    TXT_BARCODE11.Focus()
                End Try
            End If

            'SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub TXT_BARCODE11_TextChanged(sender As Object, e As EventArgs) Handles TXT_BARCODE11.TextChanged

    End Sub

    Private Sub Txt_BarcodeSearch_KeyDown(sender As Object, e As KeyEventArgs) Handles Txt_BarcodeSearch.KeyDown
        If e.KeyCode = Keys.Enter Then
            SendKeys.Send("{Tab}")
        End If
    End Sub

    Private Sub Txt_BarcodeSearch_Leave(sender As Object, e As EventArgs) Handles Txt_BarcodeSearch.Leave
        DoSearchBarcdoe()
    End Sub



    Private Sub IN_FrmItems_Leave(sender As Object, e As EventArgs) Handles MyBase.Leave
        TXT_BARCODE11.Text = ""
    End Sub

    Private Sub Label37_Click(sender As Object, e As EventArgs) Handles Label37.Click

    End Sub

    Private Sub BtnSearchTrans_Click(sender As Object, e As EventArgs) Handles BtnSearchTrans.Click
        TransQuery()
    End Sub

    Private Sub Txt_SearchItem_KeyPress(ByVal sender As Object, ByVal e As System.Windows.Forms.KeyPressEventArgs) Handles Txt_SearchItem.KeyPress

        Dim DGCol As DataGridViewColumn = DV1.SortedColumn
        If DGCol Is Nothing Then
            e.Handled = True
            Exit Sub
        End If
        Dim Ind As Integer = DV1.SortedColumn.Index
        Dim ColName As String = DGCol.Name
        Select Case ColName.ToUpper
            Case "ITM_CODE", "ITM_NAME", "ITM_NOTES"
                Select Case Asc(e.KeyChar)
                    Case Asc("'"), 34, Asc("["), Asc("]")
                        e.Handled = True
                End Select

            Case "ITM_QTYONHAND", "ITM_PRICE", "TotalPrice".ToUpper
                e.Handled = MyDll.CodeOnly(e.KeyChar, Txt_SearchItem, False, True, False)
        End Select
    End Sub

    Private Sub BtnMainList_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnMainList.Click

        If BtnSearch.Enabled = False Then Exit Sub
        If BtnSearch.Visible = False Then Exit Sub
        NewQuery()
        DoSearch()
        BtnSearch.Visible = False
        BtnQuery.Visible = True
        BtnReturn.Visible = False
        Btn_cancelFilter.Visible = False
        BtnMainList.Visible = False
    End Sub

    Private Sub Txt_ITM_UNIT2_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Txt_ITM_UNIT2.TextChanged
        Lbl_ITM_UNIT2.Text = GetUnitDescr(Txt_ITM_UNIT2.Text)
    End Sub

    Private Sub TXT_ITM_CLASS2_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles TXT_ITM_CLASS2.TextChanged
        Lbl_ITM_Class2.Text = GetClassDescr(TXT_ITM_CLASS2.Text)
    End Sub

    Private Sub Txt_ITM_COUNTRY2_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Txt_ITM_COUNTRY2.TextChanged
        Lbl_ITM_Country2.Text = GetCountryDescr(Txt_ITM_COUNTRY2.Text)
    End Sub

    Private Sub Txt_ITM_STOP2_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Txt_ITM_STOP2.TextChanged
        Lbl_ITM_STOP2.Text = GetStopDescr(Txt_ITM_STOP2.Text)
    End Sub

    Private Sub Btn_PrintReport_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Btn_PrintReport.Click
        PrintItems()
    End Sub
    Private Sub PrintItems()
        Dim Dr As DataGridViewRow
        Dim Rep As New CrRep_Items_definitions_report
        Dim RepDS As New GlobalDS
        Dim Msg As String
        Dim Tbl As DataTable = TblItems.Clone
        Dim RR As DataRow
        Dim Rs As DataRowView

        For i As Integer = 0 To TblItems.DefaultView.Count - 1
            Rs = TblItems.DefaultView(i)
            RR = Tbl.NewRow
            RR("ITM_CODE") = Rs("ITM_CODE")
            RR("ITM_NAME") = Rs("ITM_NAME")
            RR("ITM_QTYONHAND") = Val(Rs("ITM_QTYONHAND") & "")
            RR("ITM_PRICE") = Val(Rs("ITM_PRICE") & "")
            RR("ITM_NOTES") = Rs("ITM_NOTES")

            Tbl.Rows.Add(RR)

        Next

        RepDS.Tables("Rep_ItemsDefinitions").Merge(Tbl)

        Rep.SetDataSource(RepDS)

        Try

            Dim Frm As New Frm_Report
            'Rep.SetParameterValue("BranchName", MyDll.BranchName)
            Frm.CrV.ReportSource = Rep
            'If Frm.ShowDialog(Me) = Windows.Forms.DialogResult.Yes Then
            'MyInvoice.PrintInvoice(Dr.Cells("VCHT_TYPE").Value, Dr.Cells("VCHT_YEAR").Value, Dr.Cells("VCHT_SERIAL").Value, Dr.Cells("VCHT_BranchNo").Value)
            'End If
            'Dr.Cells("VCHT_PRINTED").Value = True
            Frm.CrV.Zoom(1)
            Frm.Show()
            'MyInvoice.PrintInvoice()
        Catch ex As Exception
            ShowMsg(" √ﬂœ „‰ «·ÿ«»⁄…", 0)
        End Try

    End Sub

    Private Sub btn_TO_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)

        'If MyDll.BranchNumber <> 1 Then Exit Sub

        'Dim CurVal As String
        'Dim Frm As New Sys_FrmTypeMarkets
        'Dim SelectedMarkets As New List(Of Integer)
        ''If MyInvoice.TblDetails Is Nothing Then Exit Sub
        ''If Trim(Txt_ITM_CODE.Text.Trim) = "" Then Exit Sub

        ''If MyInvoice.TblHeader.Rows(0)("VCHB_STATUS") = 2 Then
        ''Frm.ReadOnlyDV = True
        ''Else
        'Frm.ReadOnlyDV = False
        ''End If

        'Frm.MultiSelected = True
        ''Frm.Txt_UNIT_D_ID.Text = MyInvoice.TblHeader.Rows(0)(Txt_VCHB_BranchNo_To.Tag.ToString()) & ""
        ''If MyInvoice.TblHeader.Rows(0)(Txt_VCHB_BranchNo_To.Tag.ToString()) & "" <> "" Then
        ''    SelectedMarkets.Add(MyInvoice.TblHeader.Rows(0)(Txt_VCHB_BranchNo_To.Tag.ToString()) & "")
        ''End If
        'Frm.SelectedMarkets = destenationM

        'If Frm.ShowDialog(Me) = Windows.Forms.DialogResult.Yes Then
        '    destenationM = Frm.SelectedMarkets

        '    'MyInvoice.TblHeader.Rows(0)(Txt_VCHB_BranchNo_To.Tag) = Frm.SelectedMarkets(0)
        '    'MyInvoice.TblHeader.Rows(0)("VCHB_IsDiscount") = MyDll.GetIntegerInventory("Select NVL(Unit_Discount,0) From DPT_UNITs,DPT_UNIT_DETAILS Where DPT_UNITs.UNIT_ID=DPT_UNIT_DETAILS.UNIT_ID AND UNIT_D_ID=" & CStr(Frm.SelectedMarkets(0)) & "")

        '    'CommitHead()
        '    'Txt_VCHB_BranchNo_To.Focus()
        '    'Txt_VCHT_By.Focus()
        'End If
        'Frm.Dispose()
    End Sub

    Private Sub Txt_ITM_CODE_TextChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Txt_ITM_CODE.TextChanged
        If Txt_ITM_CODE.Text.Length > 8 Then
            MessageBox.Show("—ﬁ‹„ «·„‹«œ… Ì ﬂ‹Ê‰ „‰ 8 Œ«‰‹«  ›ﬁ‹ÿ", "—”«·…  Õ–Ì—Ì…", MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1)
        End If
    End Sub


    'RamiRoosan
    Public Function GetFromTrade(ByVal ITEM_BAR As String) As DataTable

        Dim dt As DataTable
        Dim AshDll As New MceCls
        Try

            Dim MceIP As DataTable


            If AshDll.OpenConnWithStr(IpStr) = 0 Then
                AshDll.OpenConn()


                'Dim sql As String = "SELECT DISTINCT  ARMYINV.GET_ITEM_PRICE  (RF1_STNO,33) RF1_PRICE,
                '             DECODE(RF1_COST,'999.999' ,RF1_PRICE,RF1_COST) RF1_COST,
                '             RF1_ENTER_DATE,
                '             RF1_LINKNO,
                '             RF1_STNO ,
                '             REQ_SUPPLIER,
                '                SYS_DESC,
                '    ITEM_BAR,
                '    GET_DESC1(130,REQ_SUPPLIER) DESC_SUPPLIER,SYS_ABBREV,SYS_DESC,SYS_DESCE

                '                FROM   ARMYINV.REQ_FOLLOW1 RF ,
                '                       ARMYINV.MASTER_REQ,
                '                       ARMYGEN.SYSTEMF,
                '                       VOUCHER.ITEM_BARCODE VW
                '                WHERE  SYS_MAJOR        = 100
                '                AND    TO_CHAR(VW.FLAG) = '1' 
                '                AND    RF1_LINKNO       = REQ_LINKNO
                '                AND    VW.ITEM_NO       = RF1_STNO
                '                AND    SYS_MINOR        = RF1_STNO
                '                AND    RF1_LINKNO       = (SELECT DISTINCT MAX( RF1_LINKNO) FROM ARMYINV.REQ_FOLLOW1 WHERE RF1_STNO = RF.RF1_STNO)
                '                AND    RF1_STNO           IN (SELECT ITEM_NO FROM VOUCHER.ITEM_BARCODE WHERE  ITEM_BAR LIKE '%' || " + ITEM_BAR + " || '%' AND ITEM_NO=RF.RF1_STNO )"
                Dim sql As String = "Select * From MARKETSPOS.VOCHERPRICE WHERE  ITEM_BAR LIKE '%' || " + ITEM_BAR + " || '%'"
                dt = AshDll.GetOledDt(sql, "TT")


            End If

        Catch ex As Exception
            Return dt
        End Try
        Return dt
    End Function
    'Public Function DO_Search(ByVal Str As String, ByVal conn1 As String) As DataTable
    '    conn = New OleDb.OleDbConnection(conn1)
    '    If conn.State = ConnectionState.Closed Then conn.Open()
    '    If Str = "" Then Str &= "select * from " & tableName
    '    Dim cmd As New OleDb.OleDbCommand(Str, conn)
    '    'Dim da As New OleDb.OleDbDataAdapter(Str, Conf.constr)
    '    Dim da As New OleDb.OleDbDataAdapter(cmd)
    '    Dim dt As New DataTable
    '    Try
    '        da.Fill(dt)
    '    Catch ex As Exception
    '        'MsgBox(Str & "    " & ex.ToString)
    '    End Try
    '    tableName = ""
    '    cmd.Dispose()
    '    da.Dispose()

    '    Return dt

    'End Function
    'Public Function Do_SQL(ByVal str As String, ByVal conn1 As String) As Boolean
    '    conn = New OleDb.OleDbConnection(conn1)
    '    Dim Sqlcommand As New OleDb.OleDbCommand
    '    If conn.State = ConnectionState.Closed Then conn.Open()
    '    Sqlcommand = New OleDb.OleDbCommand(str, conn)
    '    Try
    '        Sqlcommand.ExecuteNonQuery()
    '        Return True
    '        Return True
    '    Catch ex As Exception
    '        'MsgBox(str & " " & ex.Message)
    '        Return False
    '    End Try

    'End Function

    'Public Sub ReadConfigFile(ByVal filename As String)
    '    If File.Exists(filename) = False Then
    '        MessageBox.Show("„·› «·«⁄œ«œ«  €Ì— „ÊÃÊœ.", "", MessageBoxButtons.OK, MessageBoxIcon.Stop, MessageBoxDefaultButton.Button1, MessageBoxOptions.RightAlign And MessageBoxOptions.RtlReading)
    '        Application.Exit()
    '        Exit Sub
    '    End If

    '    Dim FileRead As New IO.StreamReader(filename)
    '    Dim Msg As String
    '    Msg = UCase(FileRead.ReadLine)
    '    While Not (Msg = "")
    '        Select Case Msg
    '            Case "[CONN]"
    '                Msg = UCase(FileRead.ReadLine())
    '                constr = Msg
    '        End Select
    '        Msg = FileRead.ReadLine()
    '    End While

    '    FileRead.Close()
    'End Sub

    Private Sub ToolStripButton12_Click(ByVal sender As System.Object, ByVal e As System.EventArgs)
        ToolStrip1.Visible = True
    End Sub
End Class