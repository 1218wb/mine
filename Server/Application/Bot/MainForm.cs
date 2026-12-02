using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.ListViewItem;

namespace Bot
{

	public partial class MainForm : Form
	{
		
		List<TaskEntry> _taskEntries = new List<TaskEntry>();
        
		public MainForm()
		{
			InitializeComponent();

			mainTimer.Interval = 1000;
			mainTimer.Enabled = true;
		}

		private void MainForm_Load(object sender, EventArgs e)
		{
			updateHeadLines();
			TestStopBt.Enabled = false;

			TaskListView.View = View.Details;
			InitTaskListViewColumns();
		}

		void updateHeadLines()
		{
			TestDef testDef = Program.Config.CurrentTest;
			TitleLb.Text = $"{testDef.Name} [{((RunnerTypes)testDef.Type).ToString()}]";
			ClientCountLb.Text = testDef.ClientCount.ToString();
			RepeatLb.Text = testDef.RepeatCount.ToString();
			ServerAddressLb.Text = testDef.ServerAddress;
		}

		private void button1_Click(object sender, EventArgs e)
		{
			//string loginId = instantLoginId.Text;

			//BotClientTask task = new BotClientTask(loginId);
			//_tasks.Add(new TaskEntry() { Client = task, TaskRef = new WeakReference<BotClientTask>(task) });

			//task.Connect(testDef.ServerAddress);

			//taskListView.VirtualListSize = _tasks.Count;
		}

		//private void RefreshTaskListView()
		//{
		//	taskListView.BeginUpdate();

		//	int oldItemCnt = taskListView.Items.Count;

		//	for (int i = _tasks.Count-1; i >= 0; i--)
		//	{
		//		BotClientTask target;
		//		if (!_tasks[0].taskRef.TryGetTarget(out target))
		//			_tasks.RemoveAt(i);
		//	}

		//	for (int i=0; i< _tasks.Count; i++)
		//	{
		//		var task = _tasks[i].task;
		//		string itemTitle = task == null ? "Destroying.." : $"[{i + 1}] {task.LoginId}";
		//		if (i < oldItemCnt)
		//		{
		//			var items = taskListView.Items[i];
		//			items.SubItems[0].Text = itemTitle;
		//			items.SubItems[1].Text = task == null ? string.Empty : task.MakeStateString();
		//			items.SubItems[2].Text = "?";
		//		}
		//		else
		//		{
		//			ListViewItem item = new ListViewItem(itemTitle);
		//			item.SubItems.Add(task == null ? string.Empty : task.MakeStateString());
		//			item.SubItems.Add("?");
		//			item.ImageIndex = 0;
		//			taskListView.Items.Add(item);
		//		}
		//	}

		//	for (int i = oldItemCnt-1; i >= _tasks.Count; i--)
		//	{
		//		taskListView.Items.RemoveAt(i);
		//	}

		//	taskListView.EndUpdate();

		//	refreshTaskContent();
		//}

		private void TaskListView_SelectedIndexChanged(object sender, EventArgs e)
		{
			refreshTaskContent();
		}

		void refreshTaskContent()
		{
			if (TaskListView.SelectedIndices.Count == 0)
			{
				currTaskNameLb.Text = "None";
				currTaskStateLb.Text = string.Empty;
				actionBt_EnterRoom.Enabled = false;
				actionBt_ExitRoom.Enabled = false;
				StackTraceTb.Text = string.Empty;
				DebugTb.Text = string.Empty;
			}
			else
			{
				var entry = _taskEntries[TaskListView.SelectedIndices[0]];
				var task = entry.Client;
				currTaskNameLb.Text = task.LoginId;
				currTaskStateLb.Text = task.MakeStateString();
				actionBt_EnterRoom.Enabled = true;
				actionBt_ExitRoom.Enabled = true;
				StackTraceTb.Text = entry.StackTrace;
				var formatter = new Google.Protobuf.JsonFormatter(new Google.Protobuf.JsonFormatter.Settings(true, Google.Protobuf.Reflection.TypeRegistry.Empty));
				string roomStatus = task.RoomStatus == null ? string.Empty : formatter.Format(task.RoomStatus);
				string lastRecvMsg = task.LastReceivedMessage == null ? string.Empty : formatter.Format(task.LastReceivedMessage);
				string lastRecvMsg2 = task.LastReceivedMessage2 == null ? string.Empty : formatter.Format(task.LastReceivedMessage2);
				string lastRecvMsg3 = task.LastReceivedMessage3 == null ? string.Empty : formatter.Format(task.LastReceivedMessage3);
				string lastRecvType = task.LastReceivedProtocol == null ? string.Empty : task.LastReceivedProtocol.ToString();
				string lastRecvType2 = task.LastReceivedProtocol2 == null ? string.Empty : task.LastReceivedProtocol2.ToString();
				string lastRecvType3 = task.LastReceivedProtocol3 == null ? string.Empty : task.LastReceivedProtocol3.ToString();
				DebugTb.Text = $"LastRecv3:{lastRecvType3}\r\nLastRecvMsg3:{lastRecvMsg3}\r\n\r\nLastRecv2:{lastRecvType2.ToString()}\r\nLastRecvMsg2:{lastRecvMsg2}\r\n\r\nLastRecv:{lastRecvType.ToString()}\r\nLastRecvMsg:{lastRecvMsg}\r\nRoomStatus:\r\n{roomStatus}";
			}
			
		}

		private void button2_Click(object sender, EventArgs e)
		{
			TaskListView.Items[0].SubItems[0].Text = "Change";
		}

		private void ConfigBt_Click(object sender, EventArgs e)
		{
			ConfigForm form = new ConfigForm();
			form.StartPosition = FormStartPosition.CenterParent;
			if (form.ShowDialog(this) == DialogResult.OK)
			{
				updateHeadLines();
			}
		}

		bool _DontUpdateVirtualItem = false;

		private void mainTimer_Tick(object sender, EventArgs e)
		{
			if (TaskListView.Items.Count == 0)
				return;
#if false
			var bottomItem = WinformUtil.ListViewUtil.GetBottomItem(TaskListView);

			for (int i = TaskListView.TopItem.Index; i <= bottomItem.Index; i++)
			{
				bool modified;
				updateTaskListViewVirtualItem(i, out modified);

				if (modified)
				{
					_DontUpdateVirtualItem = true;
					TaskListView.RedrawItems(i, i, false);
					_DontUpdateVirtualItem = false;
				}
			}
#else
			TaskListView.Refresh();
#endif
			refreshTaskContent();
		}

        private void actionBt_EnterRoom_Click(object sender, EventArgs e)
        {
            foreach(int index in TaskListView.SelectedIndices)
            {
                var entry = _taskEntries[index];
                entry.Client.EnterRoom();
            }
        }

        private void actionBt_ExitRoom_Click(object sender, EventArgs e)
        {
            foreach (int index in TaskListView.SelectedIndices)
            {
                var entry = _taskEntries[index];
                entry.Client.ExitRoom();
            }
        }

		class TaskListViewCacheData
		{
			public ListViewItem LVItem = new ListViewItem();
		}
		Dictionary<int, TaskListViewCacheData> _listViewItemCache = new Dictionary<int, TaskListViewCacheData>();

		void InitTaskListViewColumns()
		{
			TaskListView.Columns.Add("로그인ID", 140, HorizontalAlignment.Left);
			TaskListView.Columns.Add("완료", 40, HorizontalAlignment.Left);
			TaskListView.Columns.Add("상태", 100, HorizontalAlignment.Left);
			TaskListView.Columns.Add("Send수", 30, HorizontalAlignment.Left);
			TaskListView.Columns.Add("마지막프로토콜", 100, HorizontalAlignment.Left);
			TaskListView.Columns.Add("마지막에러", 120, HorizontalAlignment.Left);
			TaskListView.Columns.Add("RoomId", 50, HorizontalAlignment.Left);
			TaskListView.Columns.Add("내 칩", 150, HorizontalAlignment.Left);
			TaskListView.Columns.Add("보유금액", 150, HorizontalAlignment.Left);
			TaskListView.Columns.Add("응답시간", 100, HorizontalAlignment.Left);
			TaskListView.Columns.Add("예외", 200, HorizontalAlignment.Left);
		}

		ListViewItem updateTaskListViewVirtualItem(int itemIndex, out bool modified)
		{
			modified = false;
			TaskListViewCacheData cacheData;
			if (!_listViewItemCache.TryGetValue(itemIndex, out cacheData))
			{
				cacheData = new TaskListViewCacheData();
				var item = cacheData.LVItem;
				item.SubItems.Add("?");
				item.SubItems.Add("?");
				item.SubItems.Add("?");
				item.SubItems.Add("?");
				item.SubItems.Add("?");
				item.SubItems.Add("?");
				item.SubItems.Add("?");
				item.SubItems.Add("?");
				item.SubItems.Add("?");
				item.SubItems.Add("?");
				item.ImageIndex = 0;
				_listViewItemCache.Add(itemIndex, cacheData);
				modified = true;
			}
			else
			{
				ListViewItem item = cacheData.LVItem;

				if (_DontUpdateVirtualItem)
					return item;

				var entry = _taskEntries[itemIndex];
				var client = entry.Client;
				string itemTitle = client == null ? "Destroying.." : $"[{itemIndex + 1}] {client.LoginId}";


				int iSub = 0;
				modified |= SetLVItemText(item.SubItems[iSub++], itemTitle);
				modified |= SetLVItemText(item.SubItems[iSub++], client == null ? string.Empty : entry.RepeatNo.ToString());
				modified |= SetLVItemText(item.SubItems[iSub++], client == null ? string.Empty : client.State.ToString());
				modified |= SetLVItemText(item.SubItems[iSub++], client == null ? string.Empty : client.RequestCounter.ToString());
				modified |= SetLVItemText(item.SubItems[iSub++], client == null ? string.Empty : client.LastProtocol);
				modified |= SetLVItemText(item.SubItems[iSub++], client == null ? string.Empty : client.LastErrorCode.ToString());
				modified |= SetLVItemText(item.SubItems[iSub++], client == null || client.RoomStatus == null ? string.Empty : client.RoomStatus.RoomUid.ToString());
				modified |= SetLVItemText(item.SubItems[iSub++], client == null || client.RoomStatus == null ? string.Empty : client.RoomStatus.GetRoomMoney(client.PlayerStatus.Uid).ToString());
				modified |= SetLVItemText(item.SubItems[iSub++], client == null || client.PlayerStatus == null ? string.Empty : client.PlayerStatus.Money.ToString());
				modified |= SetLVItemText(item.SubItems[iSub++], (client == null || client.LastResponseTime == 0) ? string.Empty : client.LastResponseTime.ToString("0.00"));
				modified |= SetLVItemText(item.SubItems[iSub++], entry.ErrorString);
				int newImgIndex = !string.IsNullOrEmpty(entry.ErrorString) ? 1 : entry.RepeatNo == Program.Config.CurrentTest.RepeatCount ? 2 : 0;
				if (item.ImageIndex != newImgIndex)
				{ item.ImageIndex = newImgIndex; modified = true; }
			}
			//if (modified)
			//	e.Item = cacheData.LVItem;
			return cacheData.LVItem;
		}

		private void taskListView_RetrieveVirtualItem(object sender, RetrieveVirtualItemEventArgs e)
		{
			bool modified;
			var cachedItem = updateTaskListViewVirtualItem(e.ItemIndex, out modified);
			e.Item = cachedItem;
		}
		bool SetLVItemText(ListViewSubItem subItem, string newText)
		{
			if (subItem.Text != newText)
			{
				subItem.Text = newText;
				return true;
			}
			return false;
		}

		private void TestStopBt_Click(object sender, EventArgs e)
		{
			if (Program.State != ScenarioState.Running)
				return;
			Program.State = ScenarioState.Stopping;

			for (int i = 0; i < _taskEntries.Count; i++)
			{
				var task = _taskEntries[i].Client;
				if (task != null)
				{
					task.Disconnect();
					//_taskEntries[i].Client = null;
					_taskEntries[i].ErrorString = "UserCancel";
				}
			}

			TestDef testDef = Program.Config.CurrentTest;
			TestRunner currentRunner = TestRunners.Instances[testDef.Type];
			currentRunner.Cancel();
			//GC.Collect();

			//Program.State = ScenarioState.None;
			//TestStartBt.Enabled = true;
			//TestStopBt.Enabled = false;
		}

		private async void TestStartBt_Click(object sender, EventArgs e)
		{
			if (Program.State != ScenarioState.None)
			{
				MessageBox.Show("이미 시작됨");
				return;
			}

			//if (_taskEntries.Count != 0)
			//{
			//	MessageBox.Show("이미 진행중인 Task가 없어야 합니다.");
			//	return;
			//}

			TestDef testDef = Program.Config.CurrentTest;

			if (testDef.ClientCount == 0)
			{
				MessageBox.Show("Config.CurrentTest.ClientCount == 0");
				return;
			}

			Program.State = ScenarioState.Running;
			TestStartBt.Enabled = false;
			TestStopBt.Enabled = true;

			// 기존 연결 제거 및 작업 제거.
			for (int i = 0; i < _taskEntries.Count; i++)
			{
				_taskEntries[i].Client.Disconnect();
			}
			_taskEntries.Clear();

			// 작업 생성
			for (int i = 0; i < testDef.ClientCount; i++)
			{
				BotClientTask task = new BotClientTask();
				_taskEntries.Add(new TaskEntry() { Client = task, TaskRef = new WeakReference<BotClientTask>(task), EntryIndex = i });
			}

			TaskListView.VirtualListSize = _taskEntries.Count;

			TestRunner currentRunner = TestRunners.Instances[testDef.Type];
			currentRunner.SetArgDefs(testDef.Args);

			await currentRunner.ExecuteAll(_taskEntries);

			Program.State = ScenarioState.None;
			TestStartBt.Enabled = true;
			TestStopBt.Enabled = false;
		}

		private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
		{
			Engine.Framework.Api.CleanUp();
			Engine.Network.Api.CleanUp();

		}
	}

	

}
