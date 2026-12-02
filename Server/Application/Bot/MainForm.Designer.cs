namespace Bot
{
	partial class MainForm
	{
		/// <summary>
		/// 필수 디자이너 변수입니다.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		/// 사용 중인 모든 리소스를 정리합니다.
		/// </summary>
		/// <param name="disposing">관리되는 리소스를 삭제해야 하면 true이고, 그렇지 않으면 false입니다.</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing && (components != null))
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		#region Windows Form 디자이너에서 생성한 코드

		/// <summary>
		/// 디자이너 지원에 필요한 메서드입니다. 
		/// 이 메서드의 내용을 코드 편집기로 수정하지 마세요.
		/// </summary>
		private void InitializeComponent()
		{
			this.components = new System.ComponentModel.Container();
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
			this.ConfigBt = new System.Windows.Forms.Button();
			this.iconImageList = new System.Windows.Forms.ImageList(this.components);
			this.TestStopBt = new System.Windows.Forms.Button();
			this.mainTimer = new System.Windows.Forms.Timer(this.components);
			this.TestStartBt = new System.Windows.Forms.Button();
			this.splitContainer1 = new System.Windows.Forms.SplitContainer();
			this.ServerAddressLb = new System.Windows.Forms.Label();
			this.label5 = new System.Windows.Forms.Label();
			this.ClientCountLb = new System.Windows.Forms.Label();
			this.label2 = new System.Windows.Forms.Label();
			this.RepeatLb = new System.Windows.Forms.Label();
			this.label1 = new System.Windows.Forms.Label();
			this.TitleLb = new System.Windows.Forms.Label();
			this.TaskListView = new WinformUtil.ListViewNF();
			this.label3 = new System.Windows.Forms.Label();
			this.StackTraceTb = new System.Windows.Forms.TextBox();
			this.actionBt_ExitRoom = new System.Windows.Forms.Button();
			this.actionBt_EnterRoom = new System.Windows.Forms.Button();
			this.currTaskStateLb = new System.Windows.Forms.Label();
			this.currTaskNameLb = new System.Windows.Forms.Label();
			this.DebugTb = new System.Windows.Forms.TextBox();
			((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).BeginInit();
			this.splitContainer1.Panel1.SuspendLayout();
			this.splitContainer1.Panel2.SuspendLayout();
			this.splitContainer1.SuspendLayout();
			this.SuspendLayout();
			// 
			// ConfigBt
			// 
			this.ConfigBt.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
			this.ConfigBt.Location = new System.Drawing.Point(732, 10);
			this.ConfigBt.Name = "ConfigBt";
			this.ConfigBt.Size = new System.Drawing.Size(106, 23);
			this.ConfigBt.TabIndex = 2;
			this.ConfigBt.Text = "설정...";
			this.ConfigBt.UseVisualStyleBackColor = true;
			this.ConfigBt.Click += new System.EventHandler(this.ConfigBt_Click);
			// 
			// iconImageList
			// 
			this.iconImageList.ImageStream = ((System.Windows.Forms.ImageListStreamer)(resources.GetObject("iconImageList.ImageStream")));
			this.iconImageList.TransparentColor = System.Drawing.Color.Transparent;
			this.iconImageList.Images.SetKeyName(0, "processes_5760.png");
			this.iconImageList.Images.SetKeyName(1, "109_AllAnnotations_Warning_16x16_72.png");
			this.iconImageList.Images.SetKeyName(2, "109_AllAnnotations_Default_16x16_72.png");
			// 
			// TestStopBt
			// 
			this.TestStopBt.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
			this.TestStopBt.Location = new System.Drawing.Point(990, 10);
			this.TestStopBt.Name = "TestStopBt";
			this.TestStopBt.Size = new System.Drawing.Size(106, 23);
			this.TestStopBt.TabIndex = 6;
			this.TestStopBt.Text = "테스트 중지";
			this.TestStopBt.UseVisualStyleBackColor = true;
			this.TestStopBt.Click += new System.EventHandler(this.TestStopBt_Click);
			// 
			// mainTimer
			// 
			this.mainTimer.Tick += new System.EventHandler(this.mainTimer_Tick);
			// 
			// TestStartBt
			// 
			this.TestStartBt.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
			this.TestStartBt.Location = new System.Drawing.Point(875, 10);
			this.TestStartBt.Name = "TestStartBt";
			this.TestStartBt.Size = new System.Drawing.Size(106, 23);
			this.TestStartBt.TabIndex = 8;
			this.TestStartBt.Text = "테스트 시작";
			this.TestStartBt.UseVisualStyleBackColor = true;
			this.TestStartBt.Click += new System.EventHandler(this.TestStartBt_Click);
			// 
			// splitContainer1
			// 
			this.splitContainer1.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
			this.splitContainer1.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
			this.splitContainer1.Location = new System.Drawing.Point(0, 0);
			this.splitContainer1.Name = "splitContainer1";
			this.splitContainer1.Orientation = System.Windows.Forms.Orientation.Horizontal;
			// 
			// splitContainer1.Panel1
			// 
			this.splitContainer1.Panel1.Controls.Add(this.TestStartBt);
			this.splitContainer1.Panel1.Controls.Add(this.ServerAddressLb);
			this.splitContainer1.Panel1.Controls.Add(this.ConfigBt);
			this.splitContainer1.Panel1.Controls.Add(this.TestStopBt);
			this.splitContainer1.Panel1.Controls.Add(this.label5);
			this.splitContainer1.Panel1.Controls.Add(this.ClientCountLb);
			this.splitContainer1.Panel1.Controls.Add(this.label2);
			this.splitContainer1.Panel1.Controls.Add(this.RepeatLb);
			this.splitContainer1.Panel1.Controls.Add(this.label1);
			this.splitContainer1.Panel1.Controls.Add(this.TitleLb);
			this.splitContainer1.Panel1.Controls.Add(this.TaskListView);
			// 
			// splitContainer1.Panel2
			// 
			this.splitContainer1.Panel2.Controls.Add(this.DebugTb);
			this.splitContainer1.Panel2.Controls.Add(this.label3);
			this.splitContainer1.Panel2.Controls.Add(this.StackTraceTb);
			this.splitContainer1.Panel2.Controls.Add(this.actionBt_ExitRoom);
			this.splitContainer1.Panel2.Controls.Add(this.actionBt_EnterRoom);
			this.splitContainer1.Panel2.Controls.Add(this.currTaskStateLb);
			this.splitContainer1.Panel2.Controls.Add(this.currTaskNameLb);
			this.splitContainer1.Size = new System.Drawing.Size(1127, 669);
			this.splitContainer1.SplitterDistance = 447;
			this.splitContainer1.TabIndex = 9;
			// 
			// ServerAddressLb
			// 
			this.ServerAddressLb.AutoSize = true;
			this.ServerAddressLb.Font = new System.Drawing.Font("굴림", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
			this.ServerAddressLb.Location = new System.Drawing.Point(628, 15);
			this.ServerAddressLb.Name = "ServerAddressLb";
			this.ServerAddressLb.Size = new System.Drawing.Size(81, 12);
			this.ServerAddressLb.TabIndex = 11;
			this.ServerAddressLb.Text = "127.0.0.1:8888";
			// 
			// label5
			// 
			this.label5.AutoSize = true;
			this.label5.Location = new System.Drawing.Point(569, 15);
			this.label5.Name = "label5";
			this.label5.Size = new System.Drawing.Size(53, 12);
			this.label5.TabIndex = 10;
			this.label5.Text = "접속주소";
			// 
			// ClientCountLb
			// 
			this.ClientCountLb.AutoSize = true;
			this.ClientCountLb.Font = new System.Drawing.Font("굴림", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
			this.ClientCountLb.Location = new System.Drawing.Point(530, 15);
			this.ClientCountLb.Name = "ClientCountLb";
			this.ClientCountLb.Size = new System.Drawing.Size(11, 12);
			this.ClientCountLb.TabIndex = 9;
			this.ClientCountLb.Text = "0";
			// 
			// label2
			// 
			this.label2.AutoSize = true;
			this.label2.Location = new System.Drawing.Point(431, 15);
			this.label2.Name = "label2";
			this.label2.Size = new System.Drawing.Size(93, 12);
			this.label2.TabIndex = 8;
			this.label2.Text = "클라이언트 수량";
			// 
			// RepeatLb
			// 
			this.RepeatLb.AutoSize = true;
			this.RepeatLb.Font = new System.Drawing.Font("굴림", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
			this.RepeatLb.Location = new System.Drawing.Point(385, 15);
			this.RepeatLb.Name = "RepeatLb";
			this.RepeatLb.Size = new System.Drawing.Size(11, 12);
			this.RepeatLb.TabIndex = 7;
			this.RepeatLb.Text = "0";
			// 
			// label1
			// 
			this.label1.AutoSize = true;
			this.label1.Location = new System.Drawing.Point(310, 15);
			this.label1.Name = "label1";
			this.label1.Size = new System.Drawing.Size(69, 12);
			this.label1.TabIndex = 6;
			this.label1.Text = "테스트 반복";
			// 
			// TitleLb
			// 
			this.TitleLb.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
			this.TitleLb.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
			this.TitleLb.Font = new System.Drawing.Font("굴림", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
			this.TitleLb.Location = new System.Drawing.Point(11, 8);
			this.TitleLb.Margin = new System.Windows.Forms.Padding(3, 2, 3, 0);
			this.TitleLb.Name = "TitleLb";
			this.TitleLb.Size = new System.Drawing.Size(281, 24);
			this.TitleLb.TabIndex = 5;
			this.TitleLb.Text = "Test Title";
			// 
			// TaskListView
			// 
			this.TaskListView.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
			this.TaskListView.FullRowSelect = true;
			this.TaskListView.GridLines = true;
			this.TaskListView.HideSelection = false;
			this.TaskListView.Location = new System.Drawing.Point(8, 44);
			this.TaskListView.Margin = new System.Windows.Forms.Padding(3, 3, 50, 3);
			this.TaskListView.Name = "TaskListView";
			this.TaskListView.Size = new System.Drawing.Size(1109, 396);
			this.TaskListView.SmallImageList = this.iconImageList;
			this.TaskListView.TabIndex = 4;
			this.TaskListView.UseCompatibleStateImageBehavior = false;
			this.TaskListView.View = System.Windows.Forms.View.Details;
			this.TaskListView.VirtualMode = true;
			this.TaskListView.RetrieveVirtualItem += new System.Windows.Forms.RetrieveVirtualItemEventHandler(this.taskListView_RetrieveVirtualItem);
			// 
			// label3
			// 
			this.label3.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
			this.label3.AutoSize = true;
			this.label3.Location = new System.Drawing.Point(589, 6);
			this.label3.Name = "label3";
			this.label3.Size = new System.Drawing.Size(73, 12);
			this.label3.TabIndex = 8;
			this.label3.Text = "StackTrace:";
			// 
			// StackTraceTb
			// 
			this.StackTraceTb.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Right)));
			this.StackTraceTb.Location = new System.Drawing.Point(668, 3);
			this.StackTraceTb.Multiline = true;
			this.StackTraceTb.Name = "StackTraceTb";
			this.StackTraceTb.ReadOnly = true;
			this.StackTraceTb.ScrollBars = System.Windows.Forms.ScrollBars.Both;
			this.StackTraceTb.Size = new System.Drawing.Size(446, 208);
			this.StackTraceTb.TabIndex = 7;
			// 
			// actionBt_ExitRoom
			// 
			this.actionBt_ExitRoom.Location = new System.Drawing.Point(406, 16);
			this.actionBt_ExitRoom.Name = "actionBt_ExitRoom";
			this.actionBt_ExitRoom.Size = new System.Drawing.Size(108, 23);
			this.actionBt_ExitRoom.TabIndex = 6;
			this.actionBt_ExitRoom.Text = "ExitRoom";
			this.actionBt_ExitRoom.UseVisualStyleBackColor = true;
			// 
			// actionBt_EnterRoom
			// 
			this.actionBt_EnterRoom.Location = new System.Drawing.Point(292, 16);
			this.actionBt_EnterRoom.Name = "actionBt_EnterRoom";
			this.actionBt_EnterRoom.Size = new System.Drawing.Size(108, 23);
			this.actionBt_EnterRoom.TabIndex = 5;
			this.actionBt_EnterRoom.Text = "EnterRoom";
			this.actionBt_EnterRoom.UseVisualStyleBackColor = true;
			// 
			// currTaskStateLb
			// 
			this.currTaskStateLb.AutoSize = true;
			this.currTaskStateLb.Location = new System.Drawing.Point(15, 45);
			this.currTaskStateLb.Name = "currTaskStateLb";
			this.currTaskStateLb.Size = new System.Drawing.Size(37, 12);
			this.currTaskStateLb.TabIndex = 3;
			this.currTaskStateLb.Text = "State.";
			// 
			// currTaskNameLb
			// 
			this.currTaskNameLb.AutoSize = true;
			this.currTaskNameLb.Font = new System.Drawing.Font("굴림", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(129)));
			this.currTaskNameLb.Location = new System.Drawing.Point(15, 16);
			this.currTaskNameLb.Name = "currTaskNameLb";
			this.currTaskNameLb.Size = new System.Drawing.Size(48, 12);
			this.currTaskNameLb.TabIndex = 4;
			this.currTaskNameLb.Text = "Name.";
			// 
			// DebugTb
			// 
			this.DebugTb.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
			this.DebugTb.Location = new System.Drawing.Point(8, 60);
			this.DebugTb.Multiline = true;
			this.DebugTb.Name = "DebugTb";
			this.DebugTb.ReadOnly = true;
			this.DebugTb.ScrollBars = System.Windows.Forms.ScrollBars.Both;
			this.DebugTb.Size = new System.Drawing.Size(614, 151);
			this.DebugTb.TabIndex = 9;
			// 
			// MainForm
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 12F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(1129, 671);
			this.Controls.Add(this.splitContainer1);
			this.Name = "MainForm";
			this.Text = "T.H.Bot";
			this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
			this.Load += new System.EventHandler(this.MainForm_Load);
			this.splitContainer1.Panel1.ResumeLayout(false);
			this.splitContainer1.Panel1.PerformLayout();
			this.splitContainer1.Panel2.ResumeLayout(false);
			this.splitContainer1.Panel2.PerformLayout();
			((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).EndInit();
			this.splitContainer1.ResumeLayout(false);
			this.ResumeLayout(false);

		}

		#endregion
		private System.Windows.Forms.Button ConfigBt;
		private System.Windows.Forms.ImageList iconImageList;
		private System.Windows.Forms.Button TestStopBt;
		private System.Windows.Forms.Timer mainTimer;
		private System.Windows.Forms.Button TestStartBt;
		private System.Windows.Forms.SplitContainer splitContainer1;
		private WinformUtil.ListViewNF TaskListView;
		private System.Windows.Forms.Label label3;
		private System.Windows.Forms.TextBox StackTraceTb;
		private System.Windows.Forms.Button actionBt_ExitRoom;
		private System.Windows.Forms.Button actionBt_EnterRoom;
		private System.Windows.Forms.Label currTaskStateLb;
		private System.Windows.Forms.Label currTaskNameLb;
		private System.Windows.Forms.Label ServerAddressLb;
		private System.Windows.Forms.Label label5;
		private System.Windows.Forms.Label ClientCountLb;
		private System.Windows.Forms.Label label2;
		private System.Windows.Forms.Label RepeatLb;
		private System.Windows.Forms.Label label1;
		private System.Windows.Forms.Label TitleLb;
		private System.Windows.Forms.TextBox DebugTb;
	}
}

