<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class IN_FrmPOSAnalysis
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        If disposing AndAlso components IsNot Nothing Then
            components.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(IN_FrmPOSAnalysis))
        Me.ToolStripHead = New System.Windows.Forms.ToolStrip()
        Me.ToolStripSeparator8 = New System.Windows.Forms.ToolStripSeparator()
        Me.BtnClose = New System.Windows.Forms.ToolStripButton()
        Me.ToolStripSeparator9 = New System.Windows.Forms.ToolStripSeparator()
        Me.Panel1 = New System.Windows.Forms.Panel()
        Me.ChckDate = New System.Windows.Forms.CheckBox()
        Me.PanelDate = New System.Windows.Forms.Panel()
        Me.TxtCurDateTime2 = New System.Windows.Forms.DateTimePicker()
        Me.TxtCurDateTime1 = New System.Windows.Forms.DateTimePicker()
        Me.Label9 = New System.Windows.Forms.Label()
        Me.Label10 = New System.Windows.Forms.Label()
        Me.ToolStrip1 = New System.Windows.Forms.ToolStrip()
        Me.ToolStripSeparator1 = New System.Windows.Forms.ToolStripSeparator()
        Me.Btn_HourSales = New System.Windows.Forms.ToolStripButton()
        Me.ToolStripSeparator3 = New System.Windows.Forms.ToolStripSeparator()
        Me.Btn_DailySale = New System.Windows.Forms.ToolStripButton()
        Me.ToolStripSeparator2 = New System.Windows.Forms.ToolStripSeparator()
        Me.Btn_WeekSales = New System.Windows.Forms.ToolStripButton()
        Me.ToolStripSeparator4 = New System.Windows.Forms.ToolStripSeparator()
        Me.Btn_MonthSales = New System.Windows.Forms.ToolStripButton()
        Me.ToolStripSeparator5 = New System.Windows.Forms.ToolStripSeparator()
        Me.ToolStripButton1 = New System.Windows.Forms.ToolStripButton()
        Me.ToolStripHead.SuspendLayout()
        Me.Panel1.SuspendLayout()
        Me.PanelDate.SuspendLayout()
        Me.ToolStrip1.SuspendLayout()
        Me.SuspendLayout()
        '
        'ToolStripHead
        '
        Me.ToolStripHead.BackColor = System.Drawing.Color.FromArgb(CType(CType(255, Byte), Integer), CType(CType(255, Byte), Integer), CType(CType(192, Byte), Integer))
        Me.ToolStripHead.Font = New System.Drawing.Font("Arial", 9.75!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(178, Byte))
        Me.ToolStripHead.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden
        Me.ToolStripHead.ImageScalingSize = New System.Drawing.Size(20, 20)
        Me.ToolStripHead.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.ToolStripSeparator8, Me.BtnClose, Me.ToolStripSeparator9})
        Me.ToolStripHead.LayoutStyle = System.Windows.Forms.ToolStripLayoutStyle.HorizontalStackWithOverflow
        Me.ToolStripHead.Location = New System.Drawing.Point(0, 0)
        Me.ToolStripHead.Name = "ToolStripHead"
        Me.ToolStripHead.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        Me.ToolStripHead.Size = New System.Drawing.Size(695, 46)
        Me.ToolStripHead.TabIndex = 100
        '
        'ToolStripSeparator8
        '
        Me.ToolStripSeparator8.Name = "ToolStripSeparator8"
        Me.ToolStripSeparator8.Size = New System.Drawing.Size(6, 46)
        '
        'BtnClose
        '
        Me.BtnClose.Image = Global.MCEPos.My.Resources.Resources.logout_a
        Me.BtnClose.ImageTransparentColor = System.Drawing.Color.Magenta
        Me.BtnClose.Name = "BtnClose"
        Me.BtnClose.Size = New System.Drawing.Size(47, 43)
        Me.BtnClose.Text = "Œ—ÊÃ"
        Me.BtnClose.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        '
        'ToolStripSeparator9
        '
        Me.ToolStripSeparator9.Name = "ToolStripSeparator9"
        Me.ToolStripSeparator9.Size = New System.Drawing.Size(6, 46)
        '
        'Panel1
        '
        Me.Panel1.Controls.Add(Me.ChckDate)
        Me.Panel1.Controls.Add(Me.PanelDate)
        Me.Panel1.Dock = System.Windows.Forms.DockStyle.Top
        Me.Panel1.Location = New System.Drawing.Point(121, 46)
        Me.Panel1.Margin = New System.Windows.Forms.Padding(3, 4, 3, 4)
        Me.Panel1.Name = "Panel1"
        Me.Panel1.Size = New System.Drawing.Size(574, 49)
        Me.Panel1.TabIndex = 115
        '
        'ChckDate
        '
        Me.ChckDate.Anchor = System.Windows.Forms.AnchorStyles.Top
        Me.ChckDate.AutoSize = True
        Me.ChckDate.CheckAlign = System.Drawing.ContentAlignment.MiddleRight
        Me.ChckDate.Checked = True
        Me.ChckDate.CheckState = System.Windows.Forms.CheckState.Checked
        Me.ChckDate.Font = New System.Drawing.Font("Arial", 12.0!, System.Drawing.FontStyle.Bold)
        Me.ChckDate.Location = New System.Drawing.Point(421, 11)
        Me.ChckDate.Margin = New System.Windows.Forms.Padding(3, 4, 3, 4)
        Me.ChckDate.Name = "ChckDate"
        Me.ChckDate.Size = New System.Drawing.Size(80, 28)
        Me.ChckDate.TabIndex = 37
        Me.ChckDate.Text = "«· «—ÌŒ"
        Me.ChckDate.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        Me.ChckDate.UseVisualStyleBackColor = True
        '
        'PanelDate
        '
        Me.PanelDate.Anchor = System.Windows.Forms.AnchorStyles.Top
        Me.PanelDate.Controls.Add(Me.TxtCurDateTime2)
        Me.PanelDate.Controls.Add(Me.TxtCurDateTime1)
        Me.PanelDate.Controls.Add(Me.Label9)
        Me.PanelDate.Controls.Add(Me.Label10)
        Me.PanelDate.Location = New System.Drawing.Point(81, 5)
        Me.PanelDate.Margin = New System.Windows.Forms.Padding(3, 4, 3, 4)
        Me.PanelDate.Name = "PanelDate"
        Me.PanelDate.Size = New System.Drawing.Size(332, 38)
        Me.PanelDate.TabIndex = 36
        '
        'TxtCurDateTime2
        '
        Me.TxtCurDateTime2.Font = New System.Drawing.Font("Arial", 12.0!, System.Drawing.FontStyle.Bold)
        Me.TxtCurDateTime2.Format = System.Windows.Forms.DateTimePickerFormat.[Short]
        Me.TxtCurDateTime2.Location = New System.Drawing.Point(3, 4)
        Me.TxtCurDateTime2.Margin = New System.Windows.Forms.Padding(3, 4, 3, 4)
        Me.TxtCurDateTime2.Name = "TxtCurDateTime2"
        Me.TxtCurDateTime2.Size = New System.Drawing.Size(132, 31)
        Me.TxtCurDateTime2.TabIndex = 113
        Me.TxtCurDateTime2.Tag = "CurDateTime"
        '
        'TxtCurDateTime1
        '
        Me.TxtCurDateTime1.Font = New System.Drawing.Font("Arial", 12.0!, System.Drawing.FontStyle.Bold)
        Me.TxtCurDateTime1.Format = System.Windows.Forms.DateTimePickerFormat.[Short]
        Me.TxtCurDateTime1.Location = New System.Drawing.Point(168, 4)
        Me.TxtCurDateTime1.Margin = New System.Windows.Forms.Padding(3, 4, 3, 4)
        Me.TxtCurDateTime1.Name = "TxtCurDateTime1"
        Me.TxtCurDateTime1.Size = New System.Drawing.Size(132, 31)
        Me.TxtCurDateTime1.TabIndex = 112
        Me.TxtCurDateTime1.Tag = "CurDateTime"
        '
        'Label9
        '
        Me.Label9.Font = New System.Drawing.Font("Arial", 9.75!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(178, Byte))
        Me.Label9.ForeColor = System.Drawing.Color.FromArgb(CType(CType(192, Byte), Integer), CType(CType(0, Byte), Integer), CType(CType(0, Byte), Integer))
        Me.Label9.Location = New System.Drawing.Point(136, 2)
        Me.Label9.Name = "Label9"
        Me.Label9.Size = New System.Drawing.Size(24, 32)
        Me.Label9.TabIndex = 21
        Me.Label9.Text = "≈·Ï"
        Me.Label9.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        '
        'Label10
        '
        Me.Label10.Dock = System.Windows.Forms.DockStyle.Right
        Me.Label10.Font = New System.Drawing.Font("Arial", 9.75!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(178, Byte))
        Me.Label10.ForeColor = System.Drawing.Color.FromArgb(CType(CType(192, Byte), Integer), CType(CType(0, Byte), Integer), CType(CType(0, Byte), Integer))
        Me.Label10.Location = New System.Drawing.Point(308, 0)
        Me.Label10.Name = "Label10"
        Me.Label10.Size = New System.Drawing.Size(24, 38)
        Me.Label10.TabIndex = 0
        Me.Label10.Text = "„‰"
        Me.Label10.TextAlign = System.Drawing.ContentAlignment.MiddleLeft
        '
        'ToolStrip1
        '
        Me.ToolStrip1.BackColor = System.Drawing.Color.FromArgb(CType(CType(192, Byte), Integer), CType(CType(255, Byte), Integer), CType(CType(192, Byte), Integer))
        Me.ToolStrip1.Dock = System.Windows.Forms.DockStyle.Left
        Me.ToolStrip1.Font = New System.Drawing.Font("Arial", 9.75!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(178, Byte))
        Me.ToolStrip1.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden
        Me.ToolStrip1.ImageScalingSize = New System.Drawing.Size(48, 48)
        Me.ToolStrip1.ImeMode = System.Windows.Forms.ImeMode.NoControl
        Me.ToolStrip1.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.ToolStripSeparator1, Me.Btn_HourSales, Me.ToolStripSeparator3, Me.Btn_DailySale, Me.ToolStripSeparator2, Me.Btn_WeekSales, Me.ToolStripSeparator4, Me.Btn_MonthSales, Me.ToolStripSeparator5, Me.ToolStripButton1})
        Me.ToolStrip1.LayoutStyle = System.Windows.Forms.ToolStripLayoutStyle.VerticalStackWithOverflow
        Me.ToolStrip1.Location = New System.Drawing.Point(0, 46)
        Me.ToolStrip1.Name = "ToolStrip1"
        Me.ToolStrip1.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        Me.ToolStrip1.Size = New System.Drawing.Size(121, 592)
        Me.ToolStrip1.TabIndex = 116
        '
        'ToolStripSeparator1
        '
        Me.ToolStripSeparator1.Name = "ToolStripSeparator1"
        Me.ToolStripSeparator1.Size = New System.Drawing.Size(118, 6)
        '
        'Btn_HourSales
        '
        Me.Btn_HourSales.Image = Global.MCEPos.My.Resources.Resources.Hour
        Me.Btn_HourSales.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.None
        Me.Btn_HourSales.ImageTransparentColor = System.Drawing.Color.Magenta
        Me.Btn_HourSales.Name = "Btn_HourSales"
        Me.Btn_HourSales.Size = New System.Drawing.Size(118, 71)
        Me.Btn_HourSales.Tag = "1"
        Me.Btn_HourSales.Text = "«·„»Ì⁄«  »«·”«⁄…"
        Me.Btn_HourSales.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        '
        'ToolStripSeparator3
        '
        Me.ToolStripSeparator3.Name = "ToolStripSeparator3"
        Me.ToolStripSeparator3.Size = New System.Drawing.Size(118, 6)
        '
        'Btn_DailySale
        '
        Me.Btn_DailySale.Image = Global.MCEPos.My.Resources.Resources.day
        Me.Btn_DailySale.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.None
        Me.Btn_DailySale.ImageTransparentColor = System.Drawing.Color.Magenta
        Me.Btn_DailySale.Name = "Btn_DailySale"
        Me.Btn_DailySale.Size = New System.Drawing.Size(118, 71)
        Me.Btn_DailySale.Tag = "2"
        Me.Btn_DailySale.Text = "«·„»Ì⁄«  «·ÌÊ„Ì…"
        Me.Btn_DailySale.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        '
        'ToolStripSeparator2
        '
        Me.ToolStripSeparator2.Name = "ToolStripSeparator2"
        Me.ToolStripSeparator2.Size = New System.Drawing.Size(118, 6)
        '
        'Btn_WeekSales
        '
        Me.Btn_WeekSales.Image = Global.MCEPos.My.Resources.Resources.week
        Me.Btn_WeekSales.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.None
        Me.Btn_WeekSales.ImageTransparentColor = System.Drawing.Color.Magenta
        Me.Btn_WeekSales.Name = "Btn_WeekSales"
        Me.Btn_WeekSales.Size = New System.Drawing.Size(118, 71)
        Me.Btn_WeekSales.Tag = "3"
        Me.Btn_WeekSales.Text = "«·„»Ì⁄«  «·√”»Ê⁄Ì…"
        Me.Btn_WeekSales.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        '
        'ToolStripSeparator4
        '
        Me.ToolStripSeparator4.Name = "ToolStripSeparator4"
        Me.ToolStripSeparator4.Size = New System.Drawing.Size(118, 6)
        '
        'Btn_MonthSales
        '
        Me.Btn_MonthSales.Image = Global.MCEPos.My.Resources.Resources.month
        Me.Btn_MonthSales.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.None
        Me.Btn_MonthSales.ImageTransparentColor = System.Drawing.Color.Magenta
        Me.Btn_MonthSales.Name = "Btn_MonthSales"
        Me.Btn_MonthSales.Size = New System.Drawing.Size(118, 71)
        Me.Btn_MonthSales.Tag = "4"
        Me.Btn_MonthSales.Text = "«·„»Ì⁄«  «·‘Â—Ì…"
        Me.Btn_MonthSales.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        '
        'ToolStripSeparator5
        '
        Me.ToolStripSeparator5.Name = "ToolStripSeparator5"
        Me.ToolStripSeparator5.Size = New System.Drawing.Size(118, 6)
        '
        'ToolStripButton1
        '
        Me.ToolStripButton1.Image = CType(resources.GetObject("ToolStripButton1.Image"), System.Drawing.Image)
        Me.ToolStripButton1.ImageScaling = System.Windows.Forms.ToolStripItemImageScaling.None
        Me.ToolStripButton1.ImageTransparentColor = System.Drawing.Color.Magenta
        Me.ToolStripButton1.Name = "ToolStripButton1"
        Me.ToolStripButton1.Size = New System.Drawing.Size(118, 39)
        Me.ToolStripButton1.Tag = "5"
        Me.ToolStripButton1.Text = "«·„— Ã⁄« "
        Me.ToolStripButton1.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText
        '
        'IN_FrmPOSAnalysis
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 16.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.Color.White
        Me.ClientSize = New System.Drawing.Size(695, 638)
        Me.Controls.Add(Me.Panel1)
        Me.Controls.Add(Me.ToolStrip1)
        Me.Controls.Add(Me.ToolStripHead)
        Me.Margin = New System.Windows.Forms.Padding(3, 4, 3, 4)
        Me.Name = "IN_FrmPOSAnalysis"
        Me.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        Me.RightToLeftLayout = True
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.ToolStripHead.ResumeLayout(False)
        Me.ToolStripHead.PerformLayout()
        Me.Panel1.ResumeLayout(False)
        Me.Panel1.PerformLayout()
        Me.PanelDate.ResumeLayout(False)
        Me.ToolStrip1.ResumeLayout(False)
        Me.ToolStrip1.PerformLayout()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub
    Friend WithEvents ToolStripHead As System.Windows.Forms.ToolStrip
    Friend WithEvents ToolStripSeparator8 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents BtnClose As System.Windows.Forms.ToolStripButton
    Friend WithEvents ToolStripSeparator9 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents Panel1 As System.Windows.Forms.Panel
    Friend WithEvents ChckDate As System.Windows.Forms.CheckBox
    Friend WithEvents PanelDate As System.Windows.Forms.Panel
    Friend WithEvents TxtCurDateTime2 As System.Windows.Forms.DateTimePicker
    Friend WithEvents TxtCurDateTime1 As System.Windows.Forms.DateTimePicker
    Friend WithEvents Label9 As System.Windows.Forms.Label
    Friend WithEvents Label10 As System.Windows.Forms.Label
    Friend WithEvents ToolStrip1 As System.Windows.Forms.ToolStrip
    Friend WithEvents ToolStripSeparator1 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents Btn_HourSales As System.Windows.Forms.ToolStripButton
    Friend WithEvents ToolStripSeparator3 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents Btn_DailySale As System.Windows.Forms.ToolStripButton
    Friend WithEvents ToolStripSeparator2 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents Btn_WeekSales As System.Windows.Forms.ToolStripButton
    Friend WithEvents ToolStripSeparator4 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents Btn_MonthSales As System.Windows.Forms.ToolStripButton
    Friend WithEvents ToolStripSeparator5 As System.Windows.Forms.ToolStripSeparator
    Friend WithEvents ToolStripButton1 As System.Windows.Forms.ToolStripButton
End Class
