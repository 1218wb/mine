using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Bot
{
	public partial class PresetForm : Form
	{
		public bool IsCreationMode;
		public TestDef PresetEditing;

		public class DataItem
		{
			public RunnerTypes Value { get; set; }
			public string Text { get; set; }
		}

		public PresetForm()
		{
			InitializeComponent();
		}

		private void PresetForm_Load(object sender, EventArgs e)
		{
			NameEb.Text = PresetEditing.Name;
			TypeCb.DataSource = Enum.GetValues(typeof(RunnerTypes));
			TypeCb.SelectedIndex = PresetEditing.Type;
		}

		private void OkBt_Click(object sender, EventArgs e)
		{
			RunnerTypes type;
			Enum.TryParse<RunnerTypes>(TypeCb.SelectedValue.ToString(), out type);
			PresetEditing.Type = (int)type;
			PresetEditing.Name = NameEb.Text;
			this.DialogResult = DialogResult.OK;
			Close();
		}
	}
}
