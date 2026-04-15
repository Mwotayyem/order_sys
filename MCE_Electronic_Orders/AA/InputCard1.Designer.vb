<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class InputCard1
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Dim DataGridViewCellStyle1 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle6 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle7 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle2 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle3 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle4 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Dim DataGridViewCellStyle5 As System.Windows.Forms.DataGridViewCellStyle = New System.Windows.Forms.DataGridViewCellStyle()
        Me.SplitContainer1 = New System.Windows.Forms.SplitContainer()
        Me.Label12 = New System.Windows.Forms.Label()
        Me.txtMaxSerial = New System.Windows.Forms.TextBox()
        Me.Label11 = New System.Windows.Forms.Label()
        Me.txtMinSerial = New System.Windows.Forms.TextBox()
        Me.BtnLoadBySerial = New System.Windows.Forms.Button()
        Me.BtnGetDataByBatchNo = New System.Windows.Forms.Button()
        Me.Label10 = New System.Windows.Forms.Label()
        Me.txtBatchNo = New System.Windows.Forms.TextBox()
        Me.DG2 = New System.Windows.Forms.DataGridView()
        Me.txtCoDesc = New System.Windows.Forms.TextBox()
        Me.Label9 = New System.Windows.Forms.Label()
        Me.txtCompany = New System.Windows.Forms.TextBox()
        Me.Label8 = New System.Windows.Forms.Label()
        Me.Label7 = New System.Windows.Forms.Label()
        Me.DTP2 = New System.Windows.Forms.DateTimePicker()
        Me.Label6 = New System.Windows.Forms.Label()
        Me.txtBookNo = New System.Windows.Forms.TextBox()
        Me.Label5 = New System.Windows.Forms.Label()
        Me.Label3 = New System.Windows.Forms.Label()
        Me.txtCardSum = New System.Windows.Forms.TextBox()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.txtMarketDesc = New System.Windows.Forms.TextBox()
        Me.Button3 = New System.Windows.Forms.Button()
        Me.Button2 = New System.Windows.Forms.Button()
        Me.txtCardNo = New System.Windows.Forms.TextBox()
        Me.txtMarketId = New System.Windows.Forms.TextBox()
        Me.DG1 = New System.Windows.Forms.DataGridView()
        Me.CA_RECID = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.CA_SERIAL = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.CA_AMOUNT = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.CA_ID = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.CA_COMPANY = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.CA_VALID_DT = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.CA_BARCODE = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.CA_MARKET_ID = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.CA_ENTER_DATE = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.CA_BOOK_NO = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.CA_BOOK_DATE = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.CA_POST = New System.Windows.Forms.DataGridViewTextBoxColumn()
        Me.Button6 = New System.Windows.Forms.Button()
        Me.Button1 = New System.Windows.Forms.Button()
        Me.Button4 = New System.Windows.Forms.Button()
        Me.Label4 = New System.Windows.Forms.Label()
        Me.DTP1 = New System.Windows.Forms.DateTimePicker()
        Me.OpenFD = New System.Windows.Forms.OpenFileDialog()
        CType(Me.SplitContainer1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SplitContainer1.Panel1.SuspendLayout()
        Me.SplitContainer1.Panel2.SuspendLayout()
        Me.SplitContainer1.SuspendLayout()
        CType(Me.DG2, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.DG1, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'SplitContainer1
        '
        Me.SplitContainer1.Dock = System.Windows.Forms.DockStyle.Fill
        Me.SplitContainer1.Location = New System.Drawing.Point(0, 0)
        Me.SplitContainer1.Name = "SplitContainer1"
        '
        'SplitContainer1.Panel1
        '
        Me.SplitContainer1.Panel1.BackColor = System.Drawing.Color.FromArgb(CType(CType(192, Byte), Integer), CType(CType(192, Byte), Integer), CType(CType(255, Byte), Integer))
        Me.SplitContainer1.Panel1.Controls.Add(Me.Label12)
        Me.SplitContainer1.Panel1.Controls.Add(Me.txtMaxSerial)
        Me.SplitContainer1.Panel1.Controls.Add(Me.Label11)
        Me.SplitContainer1.Panel1.Controls.Add(Me.txtMinSerial)
        Me.SplitContainer1.Panel1.Controls.Add(Me.BtnLoadBySerial)
        Me.SplitContainer1.Panel1.Controls.Add(Me.BtnGetDataByBatchNo)
        Me.SplitContainer1.Panel1.Controls.Add(Me.Label10)
        Me.SplitContainer1.Panel1.Controls.Add(Me.txtBatchNo)
        Me.SplitContainer1.Panel1.Controls.Add(Me.DG2)
        Me.SplitContainer1.Panel1.Controls.Add(Me.txtCoDesc)
        Me.SplitContainer1.Panel1.Controls.Add(Me.Label9)
        Me.SplitContainer1.Panel1.Controls.Add(Me.txtCompany)
        Me.SplitContainer1.Panel1.Controls.Add(Me.Label8)
        Me.SplitContainer1.Panel1.Controls.Add(Me.Label7)
        Me.SplitContainer1.Panel1.Controls.Add(Me.DTP2)
        Me.SplitContainer1.Panel1.Controls.Add(Me.Label6)
        Me.SplitContainer1.Panel1.Controls.Add(Me.txtBookNo)
        Me.SplitContainer1.Panel1.Controls.Add(Me.Label5)
        Me.SplitContainer1.Panel1.Controls.Add(Me.Label3)
        Me.SplitContainer1.Panel1.Controls.Add(Me.txtCardSum)
        Me.SplitContainer1.Panel1.Controls.Add(Me.Label2)
        Me.SplitContainer1.Panel1.Controls.Add(Me.Label1)
        Me.SplitContainer1.Panel1.Controls.Add(Me.txtMarketDesc)
        Me.SplitContainer1.Panel1.Controls.Add(Me.Button3)
        Me.SplitContainer1.Panel1.Controls.Add(Me.Button2)
        Me.SplitContainer1.Panel1.Controls.Add(Me.txtCardNo)
        Me.SplitContainer1.Panel1.Controls.Add(Me.txtMarketId)
        Me.SplitContainer1.Panel1.Controls.Add(Me.DG1)
        Me.SplitContainer1.Panel1.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        '
        'SplitContainer1.Panel2
        '
        Me.SplitContainer1.Panel2.BackColor = System.Drawing.Color.FromArgb(CType(CType(128, Byte), Integer), CType(CType(128, Byte), Integer), CType(CType(255, Byte), Integer))
        Me.SplitContainer1.Panel2.Controls.Add(Me.Button6)
        Me.SplitContainer1.Panel2.Controls.Add(Me.Button1)
        Me.SplitContainer1.Panel2.Controls.Add(Me.Button4)
        Me.SplitContainer1.Panel2.Controls.Add(Me.Label4)
        Me.SplitContainer1.Panel2.Controls.Add(Me.DTP1)
        Me.SplitContainer1.Panel2.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        Me.SplitContainer1.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        Me.SplitContainer1.Size = New System.Drawing.Size(1008, 642)
        Me.SplitContainer1.SplitterDistance = 782
        Me.SplitContainer1.TabIndex = 102
        Me.SplitContainer1.TabStop = False
        '
        'Label12
        '
        Me.Label12.AutoSize = True
        Me.Label12.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label12.Location = New System.Drawing.Point(418, 149)
        Me.Label12.Name = "Label12"
        Me.Label12.Size = New System.Drawing.Size(33, 18)
        Me.Label12.TabIndex = 132
        Me.Label12.Text = "الـــى"
        '
        'txtMaxSerial
        '
        Me.txtMaxSerial.Font = New System.Drawing.Font("Arial", 14.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtMaxSerial.ForeColor = System.Drawing.Color.Red
        Me.txtMaxSerial.Location = New System.Drawing.Point(307, 142)
        Me.txtMaxSerial.MaxLength = 20
        Me.txtMaxSerial.Name = "txtMaxSerial"
        Me.txtMaxSerial.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        Me.txtMaxSerial.Size = New System.Drawing.Size(85, 29)
        Me.txtMaxSerial.TabIndex = 131
        Me.txtMaxSerial.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        '
        'Label11
        '
        Me.Label11.AutoSize = True
        Me.Label11.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label11.Location = New System.Drawing.Point(574, 147)
        Me.Label11.Name = "Label11"
        Me.Label11.Size = New System.Drawing.Size(34, 18)
        Me.Label11.TabIndex = 130
        Me.Label11.Text = "مــــن"
        '
        'txtMinSerial
        '
        Me.txtMinSerial.Font = New System.Drawing.Font("Arial", 14.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtMinSerial.ForeColor = System.Drawing.Color.Red
        Me.txtMinSerial.Location = New System.Drawing.Point(476, 142)
        Me.txtMinSerial.MaxLength = 20
        Me.txtMinSerial.Name = "txtMinSerial"
        Me.txtMinSerial.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        Me.txtMinSerial.Size = New System.Drawing.Size(85, 29)
        Me.txtMinSerial.TabIndex = 129
        Me.txtMinSerial.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        '
        'BtnLoadBySerial
        '
        Me.BtnLoadBySerial.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.BtnLoadBySerial.Location = New System.Drawing.Point(210, 142)
        Me.BtnLoadBySerial.Name = "BtnLoadBySerial"
        Me.BtnLoadBySerial.Size = New System.Drawing.Size(91, 29)
        Me.BtnLoadBySerial.TabIndex = 128
        Me.BtnLoadBySerial.TabStop = False
        Me.BtnLoadBySerial.Text = "حسب التسلسل"
        Me.BtnLoadBySerial.UseVisualStyleBackColor = True
        '
        'BtnGetDataByBatchNo
        '
        Me.BtnGetDataByBatchNo.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.BtnGetDataByBatchNo.Location = New System.Drawing.Point(307, 172)
        Me.BtnGetDataByBatchNo.Name = "BtnGetDataByBatchNo"
        Me.BtnGetDataByBatchNo.Size = New System.Drawing.Size(163, 34)
        Me.BtnGetDataByBatchNo.TabIndex = 119
        Me.BtnGetDataByBatchNo.TabStop = False
        Me.BtnGetDataByBatchNo.Text = "تحميل الكوبونات حسب الدفعة"
        Me.BtnGetDataByBatchNo.UseVisualStyleBackColor = True
        '
        'Label10
        '
        Me.Label10.AutoSize = True
        Me.Label10.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label10.Location = New System.Drawing.Point(571, 180)
        Me.Label10.Name = "Label10"
        Me.Label10.Size = New System.Drawing.Size(66, 18)
        Me.Label10.TabIndex = 127
        Me.Label10.Text = "رقـم الدفعــة"
        '
        'txtBatchNo
        '
        Me.txtBatchNo.Font = New System.Drawing.Font("Arial", 14.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtBatchNo.ForeColor = System.Drawing.Color.Red
        Me.txtBatchNo.Location = New System.Drawing.Point(476, 175)
        Me.txtBatchNo.MaxLength = 20
        Me.txtBatchNo.Name = "txtBatchNo"
        Me.txtBatchNo.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        Me.txtBatchNo.Size = New System.Drawing.Size(85, 29)
        Me.txtBatchNo.TabIndex = 125
        Me.txtBatchNo.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        '
        'DG2
        '
        Me.DG2.AllowUserToAddRows = False
        Me.DG2.AllowUserToDeleteRows = False
        Me.DG2.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.DG2.Location = New System.Drawing.Point(120, 386)
        Me.DG2.Name = "DG2"
        Me.DG2.ReadOnly = True
        Me.DG2.Size = New System.Drawing.Size(515, 197)
        Me.DG2.TabIndex = 124
        '
        'txtCoDesc
        '
        Me.txtCoDesc.Enabled = False
        Me.txtCoDesc.Font = New System.Drawing.Font("Arial", 14.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtCoDesc.ForeColor = System.Drawing.Color.Red
        Me.txtCoDesc.Location = New System.Drawing.Point(140, 75)
        Me.txtCoDesc.MaxLength = 20
        Me.txtCoDesc.Name = "txtCoDesc"
        Me.txtCoDesc.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        Me.txtCoDesc.Size = New System.Drawing.Size(330, 29)
        Me.txtCoDesc.TabIndex = 123
        Me.txtCoDesc.TabStop = False
        Me.txtCoDesc.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        '
        'Label9
        '
        Me.Label9.AutoSize = True
        Me.Label9.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label9.Location = New System.Drawing.Point(571, 82)
        Me.Label9.Name = "Label9"
        Me.Label9.Size = New System.Drawing.Size(62, 18)
        Me.Label9.TabIndex = 122
        Me.Label9.Text = "رقم الشركة"
        '
        'txtCompany
        '
        Me.txtCompany.Font = New System.Drawing.Font("Arial", 14.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtCompany.ForeColor = System.Drawing.Color.Red
        Me.txtCompany.Location = New System.Drawing.Point(476, 75)
        Me.txtCompany.MaxLength = 20
        Me.txtCompany.Name = "txtCompany"
        Me.txtCompany.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        Me.txtCompany.Size = New System.Drawing.Size(85, 29)
        Me.txtCompany.TabIndex = 2
        Me.txtCompany.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        '
        'Label8
        '
        Me.Label8.AutoSize = True
        Me.Label8.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label8.Location = New System.Drawing.Point(334, 47)
        Me.Label8.Name = "Label8"
        Me.Label8.Size = New System.Drawing.Size(33, 18)
        Me.Label8.TabIndex = 120
        Me.Label8.Text = "F12"
        '
        'Label7
        '
        Me.Label7.AutoSize = True
        Me.Label7.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label7.Location = New System.Drawing.Point(251, 50)
        Me.Label7.Name = "Label7"
        Me.Label7.Size = New System.Drawing.Size(49, 18)
        Me.Label7.TabIndex = 119
        Me.Label7.Text = "تاريخـــة"
        '
        'DTP2
        '
        Me.DTP2.CalendarFont = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.DTP2.Font = New System.Drawing.Font("Arial Narrow", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.DTP2.Format = System.Windows.Forms.DateTimePickerFormat.[Short]
        Me.DTP2.Location = New System.Drawing.Point(140, 43)
        Me.DTP2.Name = "DTP2"
        Me.DTP2.Size = New System.Drawing.Size(105, 26)
        Me.DTP2.TabIndex = 2
        Me.DTP2.TabStop = False
        '
        'Label6
        '
        Me.Label6.AutoSize = True
        Me.Label6.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label6.Location = New System.Drawing.Point(571, 47)
        Me.Label6.Name = "Label6"
        Me.Label6.Size = New System.Drawing.Size(71, 18)
        Me.Label6.TabIndex = 118
        Me.Label6.Text = "رقــم الكتــاب"
        '
        'txtBookNo
        '
        Me.txtBookNo.Font = New System.Drawing.Font("Arial", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtBookNo.Location = New System.Drawing.Point(373, 43)
        Me.txtBookNo.Name = "txtBookNo"
        Me.txtBookNo.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        Me.txtBookNo.Size = New System.Drawing.Size(188, 26)
        Me.txtBookNo.TabIndex = 1
        Me.txtBookNo.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        '
        'Label5
        '
        Me.Label5.AutoSize = True
        Me.Label5.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label5.Location = New System.Drawing.Point(101, 15)
        Me.Label5.Name = "Label5"
        Me.Label5.Size = New System.Drawing.Size(33, 18)
        Me.Label5.TabIndex = 115
        Me.Label5.Text = "F12"
        '
        'Label3
        '
        Me.Label3.AutoSize = True
        Me.Label3.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label3.Location = New System.Drawing.Point(307, 606)
        Me.Label3.Name = "Label3"
        Me.Label3.Size = New System.Drawing.Size(60, 18)
        Me.Label3.TabIndex = 111
        Me.Label3.Text = "المجـــموع"
        '
        'txtCardSum
        '
        Me.txtCardSum.Font = New System.Drawing.Font("Arial", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtCardSum.ForeColor = System.Drawing.Color.Red
        Me.txtCardSum.Location = New System.Drawing.Point(120, 600)
        Me.txtCardSum.Name = "txtCardSum"
        Me.txtCardSum.Size = New System.Drawing.Size(181, 26)
        Me.txtCardSum.TabIndex = 110
        Me.txtCardSum.TabStop = False
        Me.txtCardSum.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        '
        'Label2
        '
        Me.Label2.AutoSize = True
        Me.Label2.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label2.Location = New System.Drawing.Point(567, 114)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(73, 18)
        Me.Label2.TabIndex = 109
        Me.Label2.Text = "رقم الكوبــون"
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label1.Location = New System.Drawing.Point(583, 18)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(47, 18)
        Me.Label1.TabIndex = 107
        Me.Label1.Text = "الســوق"
        '
        'txtMarketDesc
        '
        Me.txtMarketDesc.Enabled = False
        Me.txtMarketDesc.Font = New System.Drawing.Font("Arial", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtMarketDesc.Location = New System.Drawing.Point(140, 11)
        Me.txtMarketDesc.Name = "txtMarketDesc"
        Me.txtMarketDesc.Size = New System.Drawing.Size(330, 26)
        Me.txtMarketDesc.TabIndex = 116
        Me.txtMarketDesc.TabStop = False
        '
        'Button3
        '
        Me.Button3.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Button3.Location = New System.Drawing.Point(373, 596)
        Me.Button3.Name = "Button3"
        Me.Button3.Size = New System.Drawing.Size(75, 34)
        Me.Button3.TabIndex = 105
        Me.Button3.TabStop = False
        Me.Button3.Text = "خــروج"
        Me.Button3.UseVisualStyleBackColor = True
        '
        'Button2
        '
        Me.Button2.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Button2.Location = New System.Drawing.Point(560, 596)
        Me.Button2.Name = "Button2"
        Me.Button2.Size = New System.Drawing.Size(75, 34)
        Me.Button2.TabIndex = 104
        Me.Button2.TabStop = False
        Me.Button2.Text = "حــفــظ"
        Me.Button2.UseVisualStyleBackColor = True
        '
        'txtCardNo
        '
        Me.txtCardNo.Font = New System.Drawing.Font("Arial", 14.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtCardNo.ForeColor = System.Drawing.Color.Red
        Me.txtCardNo.Location = New System.Drawing.Point(140, 110)
        Me.txtCardNo.MaxLength = 20
        Me.txtCardNo.Name = "txtCardNo"
        Me.txtCardNo.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        Me.txtCardNo.Size = New System.Drawing.Size(421, 29)
        Me.txtCardNo.TabIndex = 3
        Me.txtCardNo.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        Me.txtCardNo.UseSystemPasswordChar = True
        '
        'txtMarketId
        '
        Me.txtMarketId.Font = New System.Drawing.Font("Arial", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtMarketId.Location = New System.Drawing.Point(476, 11)
        Me.txtMarketId.Name = "txtMarketId"
        Me.txtMarketId.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        Me.txtMarketId.Size = New System.Drawing.Size(85, 26)
        Me.txtMarketId.TabIndex = 0
        Me.txtMarketId.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        '
        'DG1
        '
        Me.DG1.AllowUserToAddRows = False
        Me.DG1.AllowUserToDeleteRows = False
        DataGridViewCellStyle1.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft
        DataGridViewCellStyle1.BackColor = System.Drawing.SystemColors.Control
        DataGridViewCellStyle1.Font = New System.Drawing.Font("Tahoma", 8.0!)
        DataGridViewCellStyle1.ForeColor = System.Drawing.SystemColors.WindowText
        DataGridViewCellStyle1.SelectionBackColor = System.Drawing.SystemColors.Highlight
        DataGridViewCellStyle1.SelectionForeColor = System.Drawing.SystemColors.HighlightText
        DataGridViewCellStyle1.WrapMode = System.Windows.Forms.DataGridViewTriState.[True]
        Me.DG1.ColumnHeadersDefaultCellStyle = DataGridViewCellStyle1
        Me.DG1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize
        Me.DG1.Columns.AddRange(New System.Windows.Forms.DataGridViewColumn() {Me.CA_RECID, Me.CA_SERIAL, Me.CA_AMOUNT, Me.CA_ID, Me.CA_COMPANY, Me.CA_VALID_DT, Me.CA_BARCODE, Me.CA_MARKET_ID, Me.CA_ENTER_DATE, Me.CA_BOOK_NO, Me.CA_BOOK_DATE, Me.CA_POST})
        DataGridViewCellStyle6.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft
        DataGridViewCellStyle6.BackColor = System.Drawing.SystemColors.Window
        DataGridViewCellStyle6.Font = New System.Drawing.Font("Tahoma", 8.0!)
        DataGridViewCellStyle6.ForeColor = System.Drawing.SystemColors.ControlText
        DataGridViewCellStyle6.SelectionBackColor = System.Drawing.SystemColors.Highlight
        DataGridViewCellStyle6.SelectionForeColor = System.Drawing.SystemColors.HighlightText
        DataGridViewCellStyle6.WrapMode = System.Windows.Forms.DataGridViewTriState.[False]
        Me.DG1.DefaultCellStyle = DataGridViewCellStyle6
        Me.DG1.Location = New System.Drawing.Point(119, 210)
        Me.DG1.Name = "DG1"
        Me.DG1.ReadOnly = True
        Me.DG1.RightToLeft = System.Windows.Forms.RightToLeft.Yes
        DataGridViewCellStyle7.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft
        DataGridViewCellStyle7.BackColor = System.Drawing.SystemColors.Control
        DataGridViewCellStyle7.Font = New System.Drawing.Font("Arial Narrow", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        DataGridViewCellStyle7.ForeColor = System.Drawing.SystemColors.WindowText
        DataGridViewCellStyle7.SelectionBackColor = System.Drawing.SystemColors.Highlight
        DataGridViewCellStyle7.SelectionForeColor = System.Drawing.SystemColors.HighlightText
        DataGridViewCellStyle7.WrapMode = System.Windows.Forms.DataGridViewTriState.[True]
        Me.DG1.RowHeadersDefaultCellStyle = DataGridViewCellStyle7
        Me.DG1.RowHeadersVisible = False
        Me.DG1.Size = New System.Drawing.Size(515, 170)
        Me.DG1.TabIndex = 108
        Me.DG1.TabStop = False
        '
        'CA_RECID
        '
        Me.CA_RECID.DataPropertyName = "CA_RECID"
        DataGridViewCellStyle2.Font = New System.Drawing.Font("Arial", 12.0!, System.Drawing.FontStyle.Bold)
        Me.CA_RECID.DefaultCellStyle = DataGridViewCellStyle2
        Me.CA_RECID.HeaderText = "التسلسل"
        Me.CA_RECID.Name = "CA_RECID"
        Me.CA_RECID.ReadOnly = True
        '
        'CA_SERIAL
        '
        Me.CA_SERIAL.DataPropertyName = "CA_SERIAL"
        DataGridViewCellStyle3.Font = New System.Drawing.Font("Arial", 12.0!, System.Drawing.FontStyle.Bold)
        Me.CA_SERIAL.DefaultCellStyle = DataGridViewCellStyle3
        Me.CA_SERIAL.HeaderText = "تسلسل الكوبون"
        Me.CA_SERIAL.Name = "CA_SERIAL"
        Me.CA_SERIAL.ReadOnly = True
        Me.CA_SERIAL.Width = 250
        '
        'CA_AMOUNT
        '
        Me.CA_AMOUNT.DataPropertyName = "CA_AMOUNT"
        DataGridViewCellStyle4.Font = New System.Drawing.Font("Arial", 12.0!, System.Drawing.FontStyle.Bold)
        Me.CA_AMOUNT.DefaultCellStyle = DataGridViewCellStyle4
        Me.CA_AMOUNT.HeaderText = "القيمة"
        Me.CA_AMOUNT.Name = "CA_AMOUNT"
        Me.CA_AMOUNT.ReadOnly = True
        Me.CA_AMOUNT.Width = 150
        '
        'CA_ID
        '
        Me.CA_ID.DataPropertyName = "CA_ID"
        DataGridViewCellStyle5.Font = New System.Drawing.Font("Arial", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.CA_ID.DefaultCellStyle = DataGridViewCellStyle5
        Me.CA_ID.HeaderText = "All_Serial"
        Me.CA_ID.Name = "CA_ID"
        Me.CA_ID.ReadOnly = True
        Me.CA_ID.Visible = False
        '
        'CA_COMPANY
        '
        Me.CA_COMPANY.DataPropertyName = "CA_COMPANY"
        Me.CA_COMPANY.HeaderText = "CA_COMPANY"
        Me.CA_COMPANY.Name = "CA_COMPANY"
        Me.CA_COMPANY.ReadOnly = True
        Me.CA_COMPANY.Visible = False
        '
        'CA_VALID_DT
        '
        Me.CA_VALID_DT.DataPropertyName = "CA_VALID_DT"
        Me.CA_VALID_DT.HeaderText = "CA_VALID_DT"
        Me.CA_VALID_DT.Name = "CA_VALID_DT"
        Me.CA_VALID_DT.ReadOnly = True
        Me.CA_VALID_DT.Visible = False
        '
        'CA_BARCODE
        '
        Me.CA_BARCODE.DataPropertyName = "CA_BARCODE"
        Me.CA_BARCODE.HeaderText = "CA_BARCODE"
        Me.CA_BARCODE.Name = "CA_BARCODE"
        Me.CA_BARCODE.ReadOnly = True
        Me.CA_BARCODE.Visible = False
        '
        'CA_MARKET_ID
        '
        Me.CA_MARKET_ID.DataPropertyName = "CA_MARKET_ID"
        Me.CA_MARKET_ID.HeaderText = "CA_MARKET_ID"
        Me.CA_MARKET_ID.Name = "CA_MARKET_ID"
        Me.CA_MARKET_ID.ReadOnly = True
        Me.CA_MARKET_ID.Visible = False
        '
        'CA_ENTER_DATE
        '
        Me.CA_ENTER_DATE.DataPropertyName = "CA_ENTER_DATE"
        Me.CA_ENTER_DATE.HeaderText = "CA_ENTER_DATE"
        Me.CA_ENTER_DATE.Name = "CA_ENTER_DATE"
        Me.CA_ENTER_DATE.ReadOnly = True
        Me.CA_ENTER_DATE.Visible = False
        '
        'CA_BOOK_NO
        '
        Me.CA_BOOK_NO.DataPropertyName = "CA_BOOK_NO"
        Me.CA_BOOK_NO.HeaderText = "CA_BOOK_NO"
        Me.CA_BOOK_NO.Name = "CA_BOOK_NO"
        Me.CA_BOOK_NO.ReadOnly = True
        Me.CA_BOOK_NO.Visible = False
        '
        'CA_BOOK_DATE
        '
        Me.CA_BOOK_DATE.DataPropertyName = "CA_BOOK_DATE"
        Me.CA_BOOK_DATE.HeaderText = "CA_BOOK_DATE"
        Me.CA_BOOK_DATE.Name = "CA_BOOK_DATE"
        Me.CA_BOOK_DATE.ReadOnly = True
        Me.CA_BOOK_DATE.Visible = False
        '
        'CA_POST
        '
        Me.CA_POST.DataPropertyName = "CA_POST"
        Me.CA_POST.HeaderText = "CA_POST"
        Me.CA_POST.Name = "CA_POST"
        Me.CA_POST.ReadOnly = True
        Me.CA_POST.Visible = False
        '
        'Button6
        '
        Me.Button6.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Button6.Location = New System.Drawing.Point(0, 215)
        Me.Button6.Name = "Button6"
        Me.Button6.Size = New System.Drawing.Size(214, 34)
        Me.Button6.TabIndex = 118
        Me.Button6.TabStop = False
        Me.Button6.Text = "Excel"
        Me.Button6.UseVisualStyleBackColor = True
        '
        'Button1
        '
        Me.Button1.Location = New System.Drawing.Point(57, 287)
        Me.Button1.Name = "Button1"
        Me.Button1.Size = New System.Drawing.Size(75, 23)
        Me.Button1.TabIndex = 117
        Me.Button1.Text = "Button1"
        Me.Button1.UseVisualStyleBackColor = True
        Me.Button1.Visible = False
        '
        'Button4
        '
        Me.Button4.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Button4.Location = New System.Drawing.Point(3, 123)
        Me.Button4.Name = "Button4"
        Me.Button4.Size = New System.Drawing.Size(214, 34)
        Me.Button4.TabIndex = 106
        Me.Button4.TabStop = False
        Me.Button4.Text = "الكوبونات حسب رقم الكتاب"
        Me.Button4.UseVisualStyleBackColor = True
        '
        'Label4
        '
        Me.Label4.AutoSize = True
        Me.Label4.Font = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.Label4.Location = New System.Drawing.Point(123, 18)
        Me.Label4.Name = "Label4"
        Me.Label4.Size = New System.Drawing.Size(73, 18)
        Me.Label4.TabIndex = 113
        Me.Label4.Text = "تاريخ الإدخال"
        '
        'DTP1
        '
        Me.DTP1.CalendarFont = New System.Drawing.Font("Arial", 11.25!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.DTP1.Font = New System.Drawing.Font("Arial Narrow", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.DTP1.Format = System.Windows.Forms.DateTimePickerFormat.[Short]
        Me.DTP1.Location = New System.Drawing.Point(30, 12)
        Me.DTP1.Name = "DTP1"
        Me.DTP1.Size = New System.Drawing.Size(87, 26)
        Me.DTP1.TabIndex = 112
        Me.DTP1.TabStop = False
        '
        'OpenFD
        '
        Me.OpenFD.FileName = "OpenFileDialog1"
        '
        'InputCard1
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.Color.LightSkyBlue
        Me.ClientSize = New System.Drawing.Size(1008, 642)
        Me.Controls.Add(Me.SplitContainer1)
        Me.Name = "InputCard1"
        Me.Text = "إدخــال الكوبونات"
        Me.WindowState = System.Windows.Forms.FormWindowState.Maximized
        Me.SplitContainer1.Panel1.ResumeLayout(False)
        Me.SplitContainer1.Panel1.PerformLayout()
        Me.SplitContainer1.Panel2.ResumeLayout(False)
        Me.SplitContainer1.Panel2.PerformLayout()
        CType(Me.SplitContainer1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.SplitContainer1.ResumeLayout(False)
        CType(Me.DG2, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.DG1, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub
    Friend WithEvents SplitContainer1 As System.Windows.Forms.SplitContainer
    Friend WithEvents Label5 As System.Windows.Forms.Label
    Friend WithEvents Label3 As System.Windows.Forms.Label
    Friend WithEvents txtCardSum As System.Windows.Forms.TextBox
    Friend WithEvents Label2 As System.Windows.Forms.Label
    Friend WithEvents Label1 As System.Windows.Forms.Label
    Friend WithEvents txtMarketDesc As System.Windows.Forms.TextBox
    Friend WithEvents Button3 As System.Windows.Forms.Button
    Friend WithEvents Button2 As System.Windows.Forms.Button
    Friend WithEvents txtCardNo As System.Windows.Forms.TextBox
    Friend WithEvents txtMarketId As System.Windows.Forms.TextBox
    Friend WithEvents DG1 As System.Windows.Forms.DataGridView
    Friend WithEvents Button1 As System.Windows.Forms.Button
    Friend WithEvents Button4 As System.Windows.Forms.Button
    Friend WithEvents Label4 As System.Windows.Forms.Label
    Friend WithEvents DTP1 As System.Windows.Forms.DateTimePicker
    Friend WithEvents Label7 As System.Windows.Forms.Label
    Friend WithEvents DTP2 As System.Windows.Forms.DateTimePicker
    Friend WithEvents Label6 As System.Windows.Forms.Label
    Friend WithEvents txtBookNo As System.Windows.Forms.TextBox
    Friend WithEvents Label8 As System.Windows.Forms.Label
    Friend WithEvents CA_RECID As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents CA_SERIAL As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents CA_AMOUNT As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents CA_ID As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents CA_COMPANY As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents CA_VALID_DT As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents CA_BARCODE As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents CA_MARKET_ID As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents CA_ENTER_DATE As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents CA_BOOK_NO As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents CA_BOOK_DATE As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents CA_POST As System.Windows.Forms.DataGridViewTextBoxColumn
    Friend WithEvents Label9 As System.Windows.Forms.Label
    Friend WithEvents txtCompany As System.Windows.Forms.TextBox
    Friend WithEvents txtCoDesc As System.Windows.Forms.TextBox
    Friend WithEvents Button6 As System.Windows.Forms.Button
    Friend WithEvents OpenFD As System.Windows.Forms.OpenFileDialog
    Friend WithEvents DG2 As System.Windows.Forms.DataGridView
    Friend WithEvents Label10 As System.Windows.Forms.Label
    Friend WithEvents txtBatchNo As System.Windows.Forms.TextBox
    Friend WithEvents BtnGetDataByBatchNo As Button
    Friend WithEvents Label12 As Label
    Friend WithEvents txtMaxSerial As TextBox
    Friend WithEvents Label11 As Label
    Friend WithEvents txtMinSerial As TextBox
    Friend WithEvents BtnLoadBySerial As Button
End Class
