Imports System.Text
Public Class IN_FrmPOSAnalysis
    Dim Rep1 As New Rep_SalesByHour
    Dim Rep2 As New Rep_SalesByDay
    Private Sub BtnClose_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles BtnClose.Click
        Me.Close()
    End Sub
    Private Sub QuerySales(ByVal BtnTag As String)
        Dim MsgSale As New StringBuilder()
        Dim MsgFilter As New StringBuilder()
        Dim Tbl As DataTable
        Dim TbName As String = ""
        Try
            Select Case BtnTag
                Case "1"    ' Sales By Hour
                    MsgSale = MsgSale.Append("Select SHOUR,NetSales From Orion.SALES_BY_HOUR where To_Date(SDay,'dd/MM/yyyy') ")
                    TbName = "SALES_BY_HOUR"
                Case "2"    ' Sales By Day
                    MsgSale = MsgSale.Append("Select SDay,NetSales From Orion.SALES_BY_Day  Where To_Date(SDay,'dd/MM/yyyy') ")
                    TbName = "SALES_BY_Day"
                Case "3"
                    MsgSale = MsgSale.Append("Select NWEEK,NetSales From Orion.SALES_BY_WEEK  Where SDay  ")
                    TbName = "SALES_BY_WEEK"
                Case "4"
                    MsgSale = MsgSale.Append("Select SMONTH,NetSales From Orion.SALES_BY_MONTH  Where SDay ")
                    TbName = "SALES_BY_MONTH"
            End Select
            If ChckDate.Checked = True Then
                MsgFilter = MsgFilter.Append(" between  To_date('" & Format(CDate(TxtCurDateTime1.Value), "dd/MM/yyyy") & " 00:00:00','dd/MM/yyyy HH24:mi:ss') AND To_date('" & Format(CDate(TxtCurDateTime2.Value), "dd/MM/yyyy") & " 23:59:59','dd/MM/yyyy HH24:mi:ss')")
            End If
            MsgSale = MsgSale.Append(MsgFilter.ToString())

            Tbl = MyDll.GetDataInventory(MyDll.UserName,MsgSale.ToString, "SALES")
            PrintAnalysis(Tbl, TbName, BtnTag)

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Sub
    Private Function PrintAnalysis(ByVal Tbl As DataTable, ByVal RepName As String, ByVal BtnTag As String) As Boolean
        Dim MySys As New SystemInfo.Branches()
        Dim Frm As New Frm_Report
        Dim TblSys As DataTable
        Dim RepDS As New AshDataSet
        Dim TblUser
        Dim TbName As String
        Dim Rep As New Object


        Select Case BtnTag
            Case "1"
                Rep = New Rep_SalesByHour
            Case "2"
                Rep = New Rep_SalesByDay
            Case "3"
                Rep = New Rep_SalesByWeek
            Case "4"
                Rep = New Rep_SalesByMonth
        End Select

        RepDS.CaseSensitive = False
        If RepDS.Tables.Contains(RepName) = True Then
            RepDS.Tables.Remove(RepName)
        End If
        Tbl.TableName = RepName

        RepDS.Tables.Add(Tbl)
        Rep.SetDataSource(RepDS)
        Rep.SetParameterValue("BranchName", MyDll.BranchName)
        Rep.SetParameterValue("FDate", TxtCurDateTime1.Value.ToString("dd/MM/yyyy"))
        Rep.SetParameterValue("SDate", TxtCurDateTime2.Value.ToString("dd/MM/yyyy"))

        Try
            Frm.CrV.ReportSource = Rep
            Frm.CrV.Zoom(2)
            Frm.CrV.Show()
            Frm.CrV.ShowGroupTreeButton = False
            Frm.Show(Me)
            Return True
        Catch ex As Exception
            ShowMsg("ÊÃßÏ ãä ÇáØÇÈÚÉ", 0)
            Return False
        End Try
    End Function
    Private Sub ChckDate_CheckedChanged(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles ChckDate.CheckedChanged
        TxtCurDateTime1.Enabled = ChckDate.Checked
        TxtCurDateTime2.Enabled = ChckDate.Checked
    End Sub
    Private Sub Btn_HourSales_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Btn_HourSales.Click
        QuerySales(Btn_HourSales.Tag)
    End Sub
    Private Sub IN_FrmPOSAnalysis_Deactivate(ByVal sender As Object, ByVal e As System.EventArgs) Handles MyBase.Deactivate
        CheckFormSecurity()
    End Sub
    Private Sub IN_FrmPOSAnalysis_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load
        TxtCurDateTime1.Text = DateTime.Now.AddDays(-2).ToString()
        TxtCurDateTime2.Text = DateTime.Now.AddDays(-2).ToString()
        CheckFormSecurity()
    End Sub
    Private Sub CheckFormSecurity()
        '################## ÇáãÓÊÎÏãíä #######

        Btn_HourSales.Enabled = CheckSecurity("1.2.4.4.1")
        Btn_DailySale.Enabled = CheckSecurity("1.2.4.4.2")
        Btn_WeekSales.Enabled = CheckSecurity("1.2.4.4.3")
        Btn_MonthSales.Enabled = CheckSecurity("1.2.4.4.4")
        ToolStripButton1.Enabled = CheckSecurity("1.2.4.4.5")

        '################## ÇáãÌãæÚÇÊ  #######
    End Sub
    Private Sub Btn_DailySale_Click_1(sender As Object, e As EventArgs) Handles Btn_DailySale.Click
        QuerySales(Btn_DailySale.Tag)
    End Sub

    Private Sub Btn_WeekSales_Click(sender As Object, e As EventArgs) Handles Btn_WeekSales.Click
        QuerySales(Btn_WeekSales.Tag)
    End Sub

    Private Sub Btn_MonthSales_Click(sender As Object, e As EventArgs) Handles Btn_MonthSales.Click
        QuerySales(Btn_MonthSales.Tag)
    End Sub

    Private Sub TxtCurDateTime1_ValueChanged(sender As Object, e As EventArgs) Handles TxtCurDateTime1.ValueChanged
        If DateTime.Parse(TxtCurDateTime1.Text) > DateTime.Now.AddDays(-2) Then
            TxtCurDateTime1.Text = DateTime.Now.AddDays(-2).ToString()
        End If
    End Sub

    Private Sub TxtCurDateTime2_ValueChanged(sender As Object, e As EventArgs) Handles TxtCurDateTime2.ValueChanged
        If DateTime.Parse(TxtCurDateTime2.Text) > DateTime.Now.AddDays(-2) Then
            TxtCurDateTime2.Text = DateTime.Now.AddDays(-2).ToString()
        End If
    End Sub
End Class