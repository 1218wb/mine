namespace Bot
{
	partial class ConfigForm
	{
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		/// Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing && (components != null))
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		#region Windows Form Designer generated code

		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			this.okBt = new System.Windows.Forms.Button();
			this.cancelBt = new System.Windows.Forms.Button();
			this.scenarioOpenFileDlg = new System.Windows.Forms.OpenFileDialog();
			this.PresetListView = new System.Windows.Forms.ListView();
			this.NewTestBt = new System.Windows.Forms.Button();
			this.DeleteSelectedPresetsBt = new System.Windows.Forms.Button();
			this.PresetEditBt = new System.Windows.Forms.Button();
			this.TestNameEb = new System.Windows.Forms.TextBox();
			this.label4 = new System.Windows.Forms.Label();
			this.label1 = new System.Windows.Forms.Label();
			this.TestTypeCb = new System.Windows.Forms.ComboBox();
			this.SaveAsPresetBt = new System.Windows.Forms.Button();
			this.LoadFromPresetBt = new System.Windows.Forms.Button();
			this.LoginIdFormEb = new System.Windows.Forms.TextBox();
			this.label2 = new System.Windows.Forms.Label();
			this.label3 = new System.Windows.Forms.Label();
			this.LoginIdSeqBeginEb = new System.Windows.Forms.TextBox();
			this.ClientCountEb = new System.Windows.Forms.TextBox();
			this.label5 = new System.Windows.Forms.Label();
			this.label6 = new System.Windows.Forms.Label();
			this.LoginsPerSecEb = new System.Windows.Forms.TextBox();
			this.RepeatGapEb = new System.Windows.Forms.TextBox();
			this.label7 = new System.Windows.Forms.Label();
			this.label8 = new System.Windows.Forms.Label();
			this.RepeatCountEb = new System.Windows.Forms.TextBox();
			this.groupBox1 = new System.Windows.Forms.GroupBox();
			this.groupBox2 = new System.Windows.Forms.GroupBox();
			this.ServerAddressTb = new System.Windows.Forms.TextBox();
			this.label10 = new System.Windows.Forms.Label();
			this.label9 = new System.Windows.Forms.Label();
			this.VarPanel = new System.Windows.Forms.Panel();
			this.VarNameLb0 = new System.Windows.Forms.Label();
			this.VarValueTb0 = new System.Windows.Forms.TextBox();
			this.panel1 = new System.Windows.Forms.Panel();
			this.VarNameLb1 = new System.Windows.Forms.Label();
			this.VarValueTb1 = new System.Windows.Forms.TextBox();
			this.panel2 = new System.Windows.Forms.Panel();
			this.VarNameLb2 = new System.Windows.Forms.Label();
			this.VarValueTb2 = new System.Windows.Forms.TextBox();
			this.groupBox1.SuspendLayout();
			this.groupBox2.SuspendLayout();
			this.VarPanel.SuspendLayout();
			this.panel1.SuspendLayout();
			this.panel2.SuspendLayout();
			this.SuspendLayout();
			// 
			// okBt
			// 
			this.okBt.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
			this.okBt.Location = new System.Drawing.Point(761, 40);
			this.okBt.Name = "okBt";
			this.okBt.Size = new System.Drawing.Size(102, 23);
			this.okBt.TabIndex = 0;
			this.okBt.Text = "OK";
			this.okBt.UseVisualStyleBackColor = true;
			this.okBt.Click += new System.EventHandler(this.okBt_Click);
			// 
			// cancelBt
			// 
			this.cancelBt.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
			this.cancelBt.Location = new System.Drawing.Point(761, 69);
			this.cancelBt.Name = "cancelBt";
			this.cancelBt.Size = new System.Drawing.Size(102, 23);
			this.cancelBt.TabIndex = 1;
			this.cancelBt.Text = "Cancel";
			this.cancelBt.UseVisualStyleBackColor = true;
			this.cancelBt.Click += new System.EventHandler(this.cancelBt_Click);
			// 
			// scenarioOpenFileDlg
			// 
			this.scenarioOpenFileDlg.Filter = "Scenario Files (*.txt)|*.txt";
			// 
			// PresetListView
			// 
			this.PresetListView.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
			this.PresetListView.FullRowSelect = true;
			this.PresetListView.GridLines = true;
			this.PresetListView.HideSelection = false;
			this.PresetListView.Location = new System.Drawing.Point(15, 320);
			this.PresetListView.Name = "PresetListView";
			this.PresetListView.Size = new System.Drawing.Size(677, 213);
			this.PresetListView.TabIndex = 6;
			this.PresetListView.UseCompatibleStateImageBehavior = false;
			this.PresetListView.SelectedIndexChanged += new System.EventHandler(this.PresetListView_SelectedIndexChanged);
			this.PresetListView.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.PresetListView_MouseDoubleClick);
			// 
			// NewTestBt
			// 
			this.NewTestBt.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
			this.NewTestBt.Location = new System.Drawing.Point(761, 230);
			this.NewTestBt.Name = "NewTestBt";
			this.NewTestBt.Size = new System.Drawing.Size(102, 23);
			this.NewTestBt.TabIndex = 7;
			this.NewTestBt.Text = "새 테스트 ..";
			this.NewTestBt.UseVisualStyleBackColor = true;
			this.NewTestBt.Click += new System.EventHandler(this.NewTestBt_Click);
			// 
			// DeleteSelectedPresetsBt
			// 
			this.DeleteSelectedPresetsBt.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
			this.DeleteSelectedPresetsBt.Location = new System.Drawing.Point(761, 306);
			this.DeleteSelectedPresetsBt.Name = "DeleteSelectedPresetsBt";
			this.DeleteSelectedPresetsBt.Size = new System.Drawing.Size(102, 23);
			this.DeleteSelectedPresetsBt.TabIndex = 8;
			this.DeleteSelectedPresetsBt.Text = "삭제";
			this.DeleteSelectedPresetsBt.UseVisualStyleBackColor = true;
			this.DeleteSelectedPresetsBt.Click += new System.EventHandler(this.DeleteSelectedPresetsBt_Click);
			// 
			// PresetEditBt
			// 
			this.PresetEditBt.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
			this.PresetEditBt.Location = new System.Drawing.Point(761, 259);
			this.PresetEditBt.Name = "PresetEditBt";
			this.PresetEditBt.Size = new System.Drawing.Size(102, 23);
			this.PresetEditBt.TabIndex = 9;
			this.PresetEditBt.Text = "수정..";
			this.PresetEditBt.UseVisualStyleBackColor = true;
			this.PresetEditBt.Click += new System.EventHandler(this.PresetEditBt_Click);
			// 
			// TestNameEb
			// 
			this.TestNameEb.Location = new System.Drawing.Point(90, 12);
			this.TestNameEb.Name = "TestNameEb";
			this.TestNameEb.Size = new System.Drawing.Size(226, 21);
			this.TestNameEb.TabIndex = 13;
			// 
			// label4
			// 
			this.label4.AutoSize = true;
			this.label4.Location = new System.Drawing.Point(15, 15);
			this.label4.Name = "label4";
			this.label4.Size = new System.Drawing.Size(29, 12);
			this.label4.TabIndex = 12;
			this.label4.Text = "이름";
			// 
			// label1
			// 
			this.label1.AutoSize = true;
			this.label1.Location = new System.Drawing.Point(13, 140);
			this.label1.Name = "label1";
			this.label1.Size = new System.Drawing.Size(69, 12);
			this.label1.TabIndex = 11;
			this.label1.Text = "테스트 타입";
			// 
			// TestTypeCb
			// 
			this.TestTypeCb.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.TestTypeCb.FormattingEnabled = true;
			this.TestTypeCb.Location = new System.Drawing.Point(88, 137);
			this.TestTypeCb.Name = "TestTypeCb";
			this.TestTypeCb.Size = new System.Drawing.Size(299, 20);
			this.TestTypeCb.TabIndex = 10;
			this.TestTypeCb.SelectedIndexChanged += new System.EventHandler(this.TestTypeCb_SelectedIndexChanged);
			// 
			// SaveAsPresetBt
			// 
			this.SaveAsPresetBt.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
			this.SaveAsPresetBt.Location = new System.Drawing.Point(129, 291);
			this.SaveAsPresetBt.Name = "SaveAsPresetBt";
			this.SaveAsPresetBt.Size = new System.Drawing.Size(102, 23);
			this.SaveAsPresetBt.TabIndex = 14;
			this.SaveAsPresetBt.Text = "↓ 저장";
			this.SaveAsPresetBt.UseVisualStyleBackColor = true;
			this.SaveAsPresetBt.Click += new System.EventHandler(this.SaveAsPresetBt_Click);
			// 
			// LoadFromPresetBt
			// 
			this.LoadFromPresetBt.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
			this.LoadFromPresetBt.Location = new System.Drawing.Point(253, 291);
			this.LoadFromPresetBt.Name = "LoadFromPresetBt";
			this.LoadFromPresetBt.Size = new System.Drawing.Size(102, 23);
			this.LoadFromPresetBt.TabIndex = 15;
			this.LoadFromPresetBt.Text = "↑ 로드";
			this.LoadFromPresetBt.UseVisualStyleBackColor = true;
			this.LoadFromPresetBt.Click += new System.EventHandler(this.LoadFromPresetBt_Click);
			// 
			// LoginIdFormEb
			// 
			this.LoginIdFormEb.Location = new System.Drawing.Point(85, 43);
			this.LoginIdFormEb.Name = "LoginIdFormEb";
			this.LoginIdFormEb.Size = new System.Drawing.Size(124, 21);
			this.LoginIdFormEb.TabIndex = 16;
			// 
			// label2
			// 
			this.label2.AutoSize = true;
			this.label2.Location = new System.Drawing.Point(10, 47);
			this.label2.Name = "label2";
			this.label2.Size = new System.Drawing.Size(70, 12);
			this.label2.TabIndex = 17;
			this.label2.Text = "LoginId형식";
			// 
			// label3
			// 
			this.label3.AutoSize = true;
			this.label3.Location = new System.Drawing.Point(218, 50);
			this.label3.Name = "label3";
			this.label3.Size = new System.Drawing.Size(84, 12);
			this.label3.TabIndex = 18;
			this.label3.Text = "Login번호시작";
			// 
			// LoginIdSeqBeginEb
			// 
			this.LoginIdSeqBeginEb.Location = new System.Drawing.Point(305, 46);
			this.LoginIdSeqBeginEb.Name = "LoginIdSeqBeginEb";
			this.LoginIdSeqBeginEb.Size = new System.Drawing.Size(67, 21);
			this.LoginIdSeqBeginEb.TabIndex = 19;
			// 
			// ClientCountEb
			// 
			this.ClientCountEb.Location = new System.Drawing.Point(443, 45);
			this.ClientCountEb.Name = "ClientCountEb";
			this.ClientCountEb.Size = new System.Drawing.Size(66, 21);
			this.ClientCountEb.TabIndex = 21;
			// 
			// label5
			// 
			this.label5.AutoSize = true;
			this.label5.Location = new System.Drawing.Point(384, 49);
			this.label5.Name = "label5";
			this.label5.Size = new System.Drawing.Size(53, 12);
			this.label5.TabIndex = 20;
			this.label5.Text = "접속총수";
			// 
			// label6
			// 
			this.label6.AutoSize = true;
			this.label6.Location = new System.Drawing.Point(356, 21);
			this.label6.Name = "label6";
			this.label6.Size = new System.Drawing.Size(81, 12);
			this.label6.TabIndex = 20;
			this.label6.Text = "초당 로그인수";
			// 
			// LoginsPerSecEb
			// 
			this.LoginsPerSecEb.Location = new System.Drawing.Point(443, 17);
			this.LoginsPerSecEb.Name = "LoginsPerSecEb";
			this.LoginsPerSecEb.Size = new System.Drawing.Size(66, 21);
			this.LoginsPerSecEb.TabIndex = 21;
			// 
			// RepeatGapEb
			// 
			this.RepeatGapEb.Location = new System.Drawing.Point(65, 44);
			this.RepeatGapEb.Name = "RepeatGapEb";
			this.RepeatGapEb.Size = new System.Drawing.Size(67, 21);
			this.RepeatGapEb.TabIndex = 25;
			// 
			// label7
			// 
			this.label7.AutoSize = true;
			this.label7.Location = new System.Drawing.Point(6, 48);
			this.label7.Name = "label7";
			this.label7.Size = new System.Drawing.Size(53, 12);
			this.label7.TabIndex = 24;
			this.label7.Text = "휴지시간";
			// 
			// label8
			// 
			this.label8.AutoSize = true;
			this.label8.Location = new System.Drawing.Point(28, 21);
			this.label8.Name = "label8";
			this.label8.Size = new System.Drawing.Size(29, 12);
			this.label8.TabIndex = 23;
			this.label8.Text = "횟수";
			// 
			// RepeatCountEb
			// 
			this.RepeatCountEb.Location = new System.Drawing.Point(65, 17);
			this.RepeatCountEb.Name = "RepeatCountEb";
			this.RepeatCountEb.Size = new System.Drawing.Size(55, 21);
			this.RepeatCountEb.TabIndex = 22;
			// 
			// groupBox1
			// 
			this.groupBox1.Controls.Add(this.RepeatCountEb);
			this.groupBox1.Controls.Add(this.label8);
			this.groupBox1.Controls.Add(this.RepeatGapEb);
			this.groupBox1.Controls.Add(this.label7);
			this.groupBox1.Location = new System.Drawing.Point(541, 50);
			this.groupBox1.Name = "groupBox1";
			this.groupBox1.Size = new System.Drawing.Size(151, 76);
			this.groupBox1.TabIndex = 28;
			this.groupBox1.TabStop = false;
			this.groupBox1.Text = "테스트 반복";
			// 
			// groupBox2
			// 
			this.groupBox2.Controls.Add(this.ServerAddressTb);
			this.groupBox2.Controls.Add(this.label10);
			this.groupBox2.Controls.Add(this.label3);
			this.groupBox2.Controls.Add(this.LoginIdFormEb);
			this.groupBox2.Controls.Add(this.LoginsPerSecEb);
			this.groupBox2.Controls.Add(this.label2);
			this.groupBox2.Controls.Add(this.ClientCountEb);
			this.groupBox2.Controls.Add(this.LoginIdSeqBeginEb);
			this.groupBox2.Controls.Add(this.label6);
			this.groupBox2.Controls.Add(this.label5);
			this.groupBox2.Location = new System.Drawing.Point(15, 50);
			this.groupBox2.Name = "groupBox2";
			this.groupBox2.Size = new System.Drawing.Size(520, 76);
			this.groupBox2.TabIndex = 29;
			this.groupBox2.TabStop = false;
			this.groupBox2.Text = "접속 및 로그인";
			// 
			// ServerAddressTb
			// 
			this.ServerAddressTb.Location = new System.Drawing.Point(85, 18);
			this.ServerAddressTb.Name = "ServerAddressTb";
			this.ServerAddressTb.Size = new System.Drawing.Size(255, 21);
			this.ServerAddressTb.TabIndex = 23;
			// 
			// label10
			// 
			this.label10.AutoSize = true;
			this.label10.Location = new System.Drawing.Point(10, 20);
			this.label10.Name = "label10";
			this.label10.Size = new System.Drawing.Size(53, 12);
			this.label10.TabIndex = 22;
			this.label10.Text = "접속주소";
			// 
			// label9
			// 
			this.label9.AutoSize = true;
			this.label9.Location = new System.Drawing.Point(13, 168);
			this.label9.Name = "label9";
			this.label9.Size = new System.Drawing.Size(69, 12);
			this.label9.TabIndex = 30;
			this.label9.Text = "테스트 변수";
			// 
			// VarPanel
			// 
			this.VarPanel.Controls.Add(this.VarNameLb0);
			this.VarPanel.Controls.Add(this.VarValueTb0);
			this.VarPanel.Location = new System.Drawing.Point(15, 193);
			this.VarPanel.Name = "VarPanel";
			this.VarPanel.Size = new System.Drawing.Size(216, 29);
			this.VarPanel.TabIndex = 31;
			// 
			// VarNameLb0
			// 
			this.VarNameLb0.AutoSize = true;
			this.VarNameLb0.Location = new System.Drawing.Point(3, 6);
			this.VarNameLb0.Name = "VarNameLb0";
			this.VarNameLb0.Size = new System.Drawing.Size(53, 12);
			this.VarNameLb0.TabIndex = 23;
			this.VarNameLb0.Text = "변수이름";
			// 
			// VarValueTb0
			// 
			this.VarValueTb0.Location = new System.Drawing.Point(107, 3);
			this.VarValueTb0.Name = "VarValueTb0";
			this.VarValueTb0.Size = new System.Drawing.Size(94, 21);
			this.VarValueTb0.TabIndex = 22;
			// 
			// panel1
			// 
			this.panel1.Controls.Add(this.VarNameLb1);
			this.panel1.Controls.Add(this.VarValueTb1);
			this.panel1.Location = new System.Drawing.Point(15, 223);
			this.panel1.Name = "panel1";
			this.panel1.Size = new System.Drawing.Size(216, 29);
			this.panel1.TabIndex = 32;
			// 
			// VarNameLb1
			// 
			this.VarNameLb1.AutoSize = true;
			this.VarNameLb1.Location = new System.Drawing.Point(3, 6);
			this.VarNameLb1.Name = "VarNameLb1";
			this.VarNameLb1.Size = new System.Drawing.Size(53, 12);
			this.VarNameLb1.TabIndex = 23;
			this.VarNameLb1.Text = "변수이름";
			// 
			// VarValueTb1
			// 
			this.VarValueTb1.Location = new System.Drawing.Point(107, 3);
			this.VarValueTb1.Name = "VarValueTb1";
			this.VarValueTb1.Size = new System.Drawing.Size(94, 21);
			this.VarValueTb1.TabIndex = 22;
			// 
			// panel2
			// 
			this.panel2.Controls.Add(this.VarNameLb2);
			this.panel2.Controls.Add(this.VarValueTb2);
			this.panel2.Location = new System.Drawing.Point(15, 253);
			this.panel2.Name = "panel2";
			this.panel2.Size = new System.Drawing.Size(216, 29);
			this.panel2.TabIndex = 33;
			// 
			// VarNameLb2
			// 
			this.VarNameLb2.AutoSize = true;
			this.VarNameLb2.Location = new System.Drawing.Point(3, 6);
			this.VarNameLb2.Name = "VarNameLb2";
			this.VarNameLb2.Size = new System.Drawing.Size(53, 12);
			this.VarNameLb2.TabIndex = 23;
			this.VarNameLb2.Text = "변수이름";
			// 
			// VarValueTb2
			// 
			this.VarValueTb2.Location = new System.Drawing.Point(107, 3);
			this.VarValueTb2.Name = "VarValueTb2";
			this.VarValueTb2.Size = new System.Drawing.Size(94, 21);
			this.VarValueTb2.TabIndex = 22;
			// 
			// ConfigForm
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 12F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(875, 545);
			this.Controls.Add(this.panel2);
			this.Controls.Add(this.panel1);
			this.Controls.Add(this.VarPanel);
			this.Controls.Add(this.label9);
			this.Controls.Add(this.groupBox2);
			this.Controls.Add(this.groupBox1);
			this.Controls.Add(this.LoadFromPresetBt);
			this.Controls.Add(this.SaveAsPresetBt);
			this.Controls.Add(this.TestNameEb);
			this.Controls.Add(this.label4);
			this.Controls.Add(this.label1);
			this.Controls.Add(this.TestTypeCb);
			this.Controls.Add(this.PresetEditBt);
			this.Controls.Add(this.DeleteSelectedPresetsBt);
			this.Controls.Add(this.NewTestBt);
			this.Controls.Add(this.PresetListView);
			this.Controls.Add(this.cancelBt);
			this.Controls.Add(this.okBt);
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.Name = "ConfigForm";
			this.ShowInTaskbar = false;
			this.Text = "Config";
			this.Load += new System.EventHandler(this.ConfigForm_Load);
			this.groupBox1.ResumeLayout(false);
			this.groupBox1.PerformLayout();
			this.groupBox2.ResumeLayout(false);
			this.groupBox2.PerformLayout();
			this.VarPanel.ResumeLayout(false);
			this.VarPanel.PerformLayout();
			this.panel1.ResumeLayout(false);
			this.panel1.PerformLayout();
			this.panel2.ResumeLayout(false);
			this.panel2.PerformLayout();
			this.ResumeLayout(false);
			this.PerformLayout();

		}

		#endregion

		private System.Windows.Forms.Button okBt;
		private System.Windows.Forms.Button cancelBt;
		private System.Windows.Forms.OpenFileDialog scenarioOpenFileDlg;
		private System.Windows.Forms.ListView PresetListView;
		private System.Windows.Forms.Button NewTestBt;
		private System.Windows.Forms.Button DeleteSelectedPresetsBt;
		private System.Windows.Forms.Button PresetEditBt;
		private System.Windows.Forms.TextBox TestNameEb;
		private System.Windows.Forms.Label label4;
		private System.Windows.Forms.Label label1;
		private System.Windows.Forms.ComboBox TestTypeCb;
		private System.Windows.Forms.Button SaveAsPresetBt;
		private System.Windows.Forms.Button LoadFromPresetBt;
		private System.Windows.Forms.TextBox LoginIdFormEb;
		private System.Windows.Forms.Label label2;
		private System.Windows.Forms.Label label3;
		private System.Windows.Forms.TextBox LoginIdSeqBeginEb;
		private System.Windows.Forms.TextBox ClientCountEb;
		private System.Windows.Forms.Label label5;
		private System.Windows.Forms.Label label6;
		private System.Windows.Forms.TextBox LoginsPerSecEb;
		private System.Windows.Forms.TextBox RepeatGapEb;
		private System.Windows.Forms.Label label7;
		private System.Windows.Forms.Label label8;
		private System.Windows.Forms.TextBox RepeatCountEb;
		private System.Windows.Forms.GroupBox groupBox1;
		private System.Windows.Forms.GroupBox groupBox2;
		private System.Windows.Forms.Label label9;
		private System.Windows.Forms.Panel VarPanel;
		private System.Windows.Forms.Label VarNameLb0;
		private System.Windows.Forms.TextBox VarValueTb0;
		private System.Windows.Forms.Panel panel1;
		private System.Windows.Forms.Label VarNameLb1;
		private System.Windows.Forms.TextBox VarValueTb1;
		private System.Windows.Forms.Panel panel2;
		private System.Windows.Forms.Label VarNameLb2;
		private System.Windows.Forms.TextBox VarValueTb2;
		private System.Windows.Forms.TextBox ServerAddressTb;
		private System.Windows.Forms.Label label10;
	}
}