using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Bot
{
	public partial class ConfigForm : Form
	{
		Config _config;
		Label[] VarNameLbs = new Label[3];
		TextBox[] VarValueTbs = new TextBox[3];
		

		public ConfigForm()
		{
			InitializeComponent();

			VarNameLbs[0] = VarNameLb0;
			VarNameLbs[1] = VarNameLb1;
			VarNameLbs[2] = VarNameLb2;
			VarValueTbs[0] = VarValueTb0;
			VarValueTbs[1] = VarValueTb1;
			VarValueTbs[2] = VarValueTb2;
			
			_config = Program.Config;
		}

		private void ConfigForm_Load(object sender, EventArgs e)
		{
			TestTypeCb.DataSource = Enum.GetValues(typeof(RunnerTypes));

			TestDefToEditor(_config.CurrentTest);

			PresetListView.View = View.Details;
			PresetListView.Columns.Add("#", 30, HorizontalAlignment.Left);
			PresetListView.Columns.Add("이름", 150, HorizontalAlignment.Left);
			PresetListView.Columns.Add("타입", 100, HorizontalAlignment.Left);
			PresetListView.Columns.Add("접속총수", 60, HorizontalAlignment.Left);
			PresetListView.Columns.Add("초당접속수", 60, HorizontalAlignment.Left);
			PresetListView.Columns.Add("로그인ID폼", 70, HorizontalAlignment.Left);
			PresetListView.Columns.Add("로그인ID시작번호", 70, HorizontalAlignment.Left);
			PresetListView.Columns.Add("테스트 반복수", 50, HorizontalAlignment.Left);
			PresetListView.Columns.Add("설명", 150, HorizontalAlignment.Left);

			RefreshPresetListView();
		}

		void RefreshPresetListView()
		{
			for (int i = 0; i < _config.TestPresets.Count; i++)
			{
				var preset = _config.TestPresets[i];
				if (PresetListView.Items.Count <= i)
				{
					ListViewItem item = new ListViewItem();
					item.Text = (i + 1).ToString();
					item.SubItems.Add(preset.Name);
					item.SubItems.Add(((RunnerTypes)preset.Type).ToString());
					item.SubItems.Add(preset.ClientCount.ToString());
					item.SubItems.Add(preset.LoginsPerSec.ToString());
					item.SubItems.Add(preset.LoginIdForm);
					item.SubItems.Add(preset.LoginIdSeqBegin.ToString());
					item.SubItems.Add(preset.RepeatCount.ToString());
					item.SubItems.Add(preset.Desc);
					PresetListView.Items.Add(item);
				}
				else
				{
					var item = PresetListView.Items[i];
					item.Text = (i + 1).ToString();
					int s = 1;
					item.SubItems[s++].Text = preset.Name;
					item.SubItems[s++].Text = ((RunnerTypes)preset.Type).ToString();
					item.SubItems[s++].Text = preset.ClientCount.ToString();
					item.SubItems[s++].Text = preset.LoginsPerSec.ToString();
					item.SubItems[s++].Text = preset.LoginIdForm;
					item.SubItems[s++].Text = preset.LoginIdSeqBegin.ToString();
					item.SubItems[s++].Text = preset.RepeatCount.ToString();
					item.SubItems[s++].Text = preset.Desc;
				}
			}

			for (int i = PresetListView.Items.Count - 1; i >= _config.TestPresets.Count; --i)
				PresetListView.Items.RemoveAt(i);
		}

		private void cancelBt_Click(object sender, EventArgs e)
		{
			DialogResult = DialogResult.Cancel;
			Close();
		}

		private void okBt_Click(object sender, EventArgs e)
		{
			if (Program.State != ScenarioState.None)
			{
				MessageBox.Show("테스트가 진행중이기 때문에 속성을 변경할 수 없습니다");
				return;
			}
			_config.CurrentTest = EditorToTestDef();
			string error;
			if (!checkValidation(_config.CurrentTest, out error))
			{
				MessageBox.Show(error);
				return;
			}

			SaveConfig();

			DialogResult = DialogResult.OK;
			Close();
		}

		bool checkValidation(TestDef def, out string error)
		{
			error = string.Empty;

			if (string.IsNullOrEmpty(def.Name))
			{
				error = "이름 비었음";
				return false;
			}
			Regex regex = new Regex(@"^[a-zA-Z0-9_-]{2,30}");
			bool ismatch = !string.IsNullOrEmpty(def.LoginIdForm) && regex.IsMatch(def.LoginIdForm);
			if (!ismatch)
			{
				error = "LoginIdForm오류. 길이 2~30. 알파벳, 숫자, '-','_'만 허용됨";
				return false;
			}
			return true;
		}

		void SaveConfig()
		{
			
			Program.SaveConfig();
		}

		private void showScenarioFileDlgBt_Click(object sender, EventArgs e)
		{
			scenarioOpenFileDlg.InitialDirectory = AppDomain.CurrentDomain.BaseDirectory;
			if (scenarioOpenFileDlg.ShowDialog() == DialogResult.OK)
			{
				MessageBox.Show(scenarioOpenFileDlg.FileName);
			}
		}

		

		private void NewTestBt_Click(object sender, EventArgs e)
		{
			PresetForm form = new PresetForm();
			form.StartPosition = FormStartPosition.CenterParent;
			form.IsCreationMode = true;
			form.PresetEditing = new TestDef();
			if (form.ShowDialog(this) == DialogResult.OK)
			{
				_config.TestPresets.Add(form.PresetEditing);
				RefreshPresetListView();
			}
		}

		private void DeleteSelectedPresetsBt_Click(object sender, EventArgs e)
		{
			if (MessageBox.Show("선택된 프리셋들을 삭제합니다") == DialogResult.Cancel)
				return;

			for (int i = PresetListView.SelectedIndices.Count-1; i >= 0; --i)
			{
				int idx = PresetListView.SelectedIndices[i];
				_config.TestPresets.RemoveAt(idx);
			}
			RefreshPresetListView();
		}

		private void PresetListView_SelectedIndexChanged(object sender, EventArgs e)
		{
			DeleteSelectedPresetsBt.Enabled = (PresetListView.SelectedIndices.Count > 0);
			LoadFromPresetBt.Enabled = (PresetListView.SelectedIndices.Count > 0);
		}

		
		private void PresetListView_MouseDoubleClick(object sender, MouseEventArgs e)
		{
			PresetEditBt_Click(sender, e);
		}

		private void PresetEditBt_Click(object sender, EventArgs e)
		{
			if (PresetListView.SelectedIndices.Count > 0)
			{
				int idx = PresetListView.SelectedIndices[0];
				

				PresetForm form = new PresetForm();
				form.StartPosition = FormStartPosition.CenterParent;
				form.PresetEditing = clonePreset(_config.TestPresets[idx]);
				if (form.ShowDialog(this) == DialogResult.OK)
				{
					_config.TestPresets[idx] = form.PresetEditing;
					RefreshPresetListView();
				}
			}
		}

		TestDef clonePreset(TestDef preset)
		{
			return JsonConvert.DeserializeObject<TestDef>(JsonConvert.SerializeObject(preset));
		}

		private void SaveAsPresetBt_Click(object sender, EventArgs e)
		{
			string name = TestNameEb.Text.Trim();
			if (name == string.Empty)
			{
				MessageBox.Show("이름이 필요함");
				return;
			}
			TestDef oldPreset = _config.TestPresets.Find(i => i.Name == name);
			if (oldPreset != null)
			{
				if (MessageBox.Show($"기존 프리셋[{name}]을 덮어씁니다.", "주의", MessageBoxButtons.YesNo) == DialogResult.No)
					return;
				EditorToTestDef(oldPreset);
				RefreshPresetListView();
			}
			else
			{
				TestDef preset = EditorToTestDef();
				string error;
				if (!checkValidation(preset, out error))
				{
					MessageBox.Show(error);
					return;
				}

				_config.TestPresets.Add(preset);
				sortPresets();
				RefreshPresetListView();
			}
		}

		bool AreEqual(TestDef A, TestDef B)
		{
			return JsonConvert.SerializeObject(A) == JsonConvert.SerializeObject(B);
		}

		private void LoadFromPresetBt_Click(object sender, EventArgs e)
		{
			TestDef active = EditorToTestDef();
			TestDef oldPreset = _config.TestPresets.Find(i => i.Name == active.Name);
			if (oldPreset == null || !AreEqual(active, oldPreset))
			{
				if (MessageBox.Show("활성 설정이 저장되지 않았습니다. 덮어쓸까요?", "주의", MessageBoxButtons.YesNo) == DialogResult.No)
					return;
			}
			TestDef testDef = _config.TestPresets[PresetListView.SelectedIndices[0]];
			TestDefToEditor(testDef);
		}

		void sortPresets()
		{
			_config.TestPresets.Sort((a, b) =>
			{
				if (a.Type != b.Type)
					return a.Type.CompareTo(b.Type);
				return a.Name.CompareTo(b.Name);
			});
		}

		TestDef EditorToTestDef()
		{
			TestDef def = new TestDef();
			//{{ 기본값들
			def.LoginsPerSec = 100;
			//}}
			EditorToTestDef(def);
			return def;
		}
		void EditorToTestDef(TestDef def)
		{
			def.ServerAddress = ServerAddressTb.Text;
			def.Name = TestNameEb.Text;
			def.Type = TestTypeCb.SelectedIndex;
			def.LoginIdForm = LoginIdFormEb.Text;
			int.TryParse(LoginsPerSecEb.Text, out def.LoginsPerSec);
			int.TryParse(LoginIdSeqBeginEb.Text, out def.LoginIdSeqBegin);
			int.TryParse(ClientCountEb.Text, out def.ClientCount);
			int.TryParse(RepeatCountEb.Text, out def.RepeatCount);
			int.TryParse(RepeatGapEb.Text, out def.RepeatGap);

			TestRunner currRunner = TestRunners.Instances[(int)def.Type];
			List<TestArgDef> argDefs = new List<TestArgDef>();
			currRunner.GetArgDefs(argDefs);

			def.Args = new TestArgDef[argDefs.Count];

			for(int i=0; i< argDefs.Count; i++)
			{
				string name = argDefs[i].Name;
				def.Args[i] = new TestArgDef() { Name = name, Value = GetEditorArgValueAsInt(name).ToString() };
			}
		}

		void TestDefToEditor(TestDef def)
		{
			ServerAddressTb.Text = def.ServerAddress;
			TestNameEb.Text = def.Name;
			TestTypeCb.SelectedIndex = def.Type;
			LoginIdFormEb.Text = def.LoginIdForm;
			LoginIdSeqBeginEb.Text = def.LoginIdSeqBegin.ToString();
			LoginsPerSecEb.Text = def.LoginsPerSec.ToString();
			ClientCountEb.Text = def.ClientCount.ToString();
			RepeatCountEb.Text = def.RepeatCount.ToString();
			RepeatGapEb.Text = def.RepeatGap.ToString();

			updateArgVarUis(def.Type, def.Args);
		}

		int GetEditorArgValueAsInt(string name)
		{
			for (int i = 0; i < VarNameLbs.Length; i++)
				if (VarNameLbs[i].Text == name)
					return int.Parse(VarValueTbs[i].Text);
			return 0;
		}

		string GetTestDefArgValue(TestArgDef[] defs, string name)
		{
			if (defs == null)
				return "0";
			for (int i = 0; i < defs.Length; i++)
				if (defs[i].Name == name)
					return defs[i].Value;
			return "0";
		}

		private void TestTypeCb_SelectedIndexChanged(object sender, EventArgs e)
		{
			updateArgVarUis(TestTypeCb.SelectedIndex);
		}

		void updateArgVarUis(int testType, TestArgDef[] args = null)
		{
			TestRunner currRunner = TestRunners.Instances[testType];

			List<TestArgDef> argDefs = new List<TestArgDef>();
			List<int> argDefaultValues = new List<int>();

			currRunner.GetArgDefs(argDefs, argDefaultValues);

			for (int i = 0; i < argDefs.Count; i++)
			{
				VarNameLbs[i].Visible = true;
				VarValueTbs[i].Visible = true;
				VarNameLbs[i].Text = argDefs[i].Name;
				if (args != null)
					VarValueTbs[i].Text = GetTestDefArgValue(args, argDefs[i].Name);
				else
				{
					VarValueTbs[i].Text = argDefaultValues[i].ToString();
				}
			}

			for (int i = argDefs.Count; i < VarNameLbs.Length; i++)
			{
				VarNameLbs[i].Visible = false;
				VarValueTbs[i].Visible = false;
			}
		}

	}
}
