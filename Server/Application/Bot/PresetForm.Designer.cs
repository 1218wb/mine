namespace Bot
{
	partial class PresetForm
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
			this.TypeCb = new System.Windows.Forms.ComboBox();
			this.label1 = new System.Windows.Forms.Label();
			this.label2 = new System.Windows.Forms.Label();
			this.label3 = new System.Windows.Forms.Label();
			this.OkBt = new System.Windows.Forms.Button();
			this.CancelBt = new System.Windows.Forms.Button();
			this.label4 = new System.Windows.Forms.Label();
			this.NameEb = new System.Windows.Forms.TextBox();
			this.SuspendLayout();
			// 
			// TypeCb
			// 
			this.TypeCb.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.TypeCb.FormattingEnabled = true;
			this.TypeCb.Location = new System.Drawing.Point(87, 52);
			this.TypeCb.Name = "TypeCb";
			this.TypeCb.Size = new System.Drawing.Size(299, 20);
			this.TypeCb.TabIndex = 0;
			// 
			// label1
			// 
			this.label1.AutoSize = true;
			this.label1.Location = new System.Drawing.Point(12, 55);
			this.label1.Name = "label1";
			this.label1.Size = new System.Drawing.Size(69, 12);
			this.label1.TabIndex = 1;
			this.label1.Text = "테스트 타입";
			// 
			// label2
			// 
			this.label2.AutoSize = true;
			this.label2.Location = new System.Drawing.Point(12, 91);
			this.label2.Name = "label2";
			this.label2.Size = new System.Drawing.Size(57, 12);
			this.label2.TabIndex = 2;
			this.label2.Text = "공통 속성";
			// 
			// label3
			// 
			this.label3.AutoSize = true;
			this.label3.Location = new System.Drawing.Point(12, 226);
			this.label3.Name = "label3";
			this.label3.Size = new System.Drawing.Size(57, 12);
			this.label3.TabIndex = 3;
			this.label3.Text = "고유 속성";
			// 
			// OkBt
			// 
			this.OkBt.Location = new System.Drawing.Point(676, 16);
			this.OkBt.Name = "OkBt";
			this.OkBt.Size = new System.Drawing.Size(112, 23);
			this.OkBt.TabIndex = 4;
			this.OkBt.Text = "저장";
			this.OkBt.UseVisualStyleBackColor = true;
			this.OkBt.Click += new System.EventHandler(this.OkBt_Click);
			// 
			// CancelBt
			// 
			this.CancelBt.Location = new System.Drawing.Point(676, 55);
			this.CancelBt.Name = "CancelBt";
			this.CancelBt.Size = new System.Drawing.Size(112, 23);
			this.CancelBt.TabIndex = 5;
			this.CancelBt.Text = "취소";
			this.CancelBt.UseVisualStyleBackColor = true;
			// 
			// label4
			// 
			this.label4.AutoSize = true;
			this.label4.Location = new System.Drawing.Point(12, 21);
			this.label4.Name = "label4";
			this.label4.Size = new System.Drawing.Size(29, 12);
			this.label4.TabIndex = 6;
			this.label4.Text = "이름";
			// 
			// NameEb
			// 
			this.NameEb.Location = new System.Drawing.Point(87, 21);
			this.NameEb.Name = "NameEb";
			this.NameEb.Size = new System.Drawing.Size(374, 21);
			this.NameEb.TabIndex = 7;
			// 
			// PresetForm
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 12F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(800, 450);
			this.Controls.Add(this.NameEb);
			this.Controls.Add(this.label4);
			this.Controls.Add(this.CancelBt);
			this.Controls.Add(this.OkBt);
			this.Controls.Add(this.label3);
			this.Controls.Add(this.label2);
			this.Controls.Add(this.label1);
			this.Controls.Add(this.TypeCb);
			this.Name = "PresetForm";
			this.Text = "프리셋 편집";
			this.Load += new System.EventHandler(this.PresetForm_Load);
			this.ResumeLayout(false);
			this.PerformLayout();

		}

		#endregion

		private System.Windows.Forms.ComboBox TypeCb;
		private System.Windows.Forms.Label label1;
		private System.Windows.Forms.Label label2;
		private System.Windows.Forms.Label label3;
		private System.Windows.Forms.Button OkBt;
		private System.Windows.Forms.Button CancelBt;
		private System.Windows.Forms.Label label4;
		private System.Windows.Forms.TextBox NameEb;
	}
}