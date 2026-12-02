using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Bot
{
	public abstract class TestRunner
	{
		protected CancellationTokenSource _Cts;

		public void GetArgDefs(List<TestArgDef> outArgs, List<int> defaultValues = null)
		{
			FieldInfo[] fieldInfo = GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Instance);
			foreach (FieldInfo info in fieldInfo)
			{
				var attrib = info.GetCustomAttribute<TestArgAttribute>();
				if (attrib != null)
				{
					int value = (int)info.GetValue(this);
					outArgs.Add(new TestArgDef() { Name = info.Name, Value = value.ToString() });
					if(defaultValues != null)
						defaultValues.Add(attrib.Default);
				}
			}
		}

		public void SetArgDefs(IEnumerable<TestArgDef> args)
		{
			FieldInfo[] fieldInfo = GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Instance);
			foreach (FieldInfo info in fieldInfo)
			{
				var attrib = info.GetCustomAttribute<TestArgAttribute>();
				if (attrib != null)
				{
					var found = args.First(arg => arg.Name == info.Name);
					if (found != null)
					{
						info.SetValue(this, int.Parse(found.Value));
					}
				}
			}
		}

		Random _DelayRandom = new Random();

		protected async Task Delay(int msec)
		{
			int min = msec * 80 / 100;
			if (_Cts.Token.IsCancellationRequested)
				_Cts.Token.ThrowIfCancellationRequested();

			await Task.Delay(_DelayRandom.Next(min, msec), _Cts.Token);
		}

		public void Cancel()
		{
			if (_Cts != null)
				_Cts.Cancel();
			//for (int i = 0; i < _entries.Count; i++)
			//{
			//	var tcs = _entries[i].Client.tcs;
				
			//	if (tcs != null)
			//	{
			//		var s = tcs.Task.Status;
					
			//		bool ok = tcs.TrySetCanceled();
			//		var s2 = tcs.Task.Status;
			//		Debug.WriteLine($"####### Cancel[{i}] {s} -> {s2} {ok}");
			//	}
			//	else
			//		Debug.WriteLine($"####### Cancel[{i}] No tcs.");

			//}
		}

		List<TaskEntry> _entries;

		public async Task ExecuteAll(List<TaskEntry> entries)
		{
			_entries = entries;
			_Cts = new CancellationTokenSource();

			Task[] tasks = new Task[entries.Count];

			for (int i = 0; i < entries.Count; i++)
			{
				var taskEntry = entries[i];
				tasks[i] = Execute(taskEntry);
			}

			try
			{
				await Task.WhenAll(tasks);
			}
			//catch (OperationCanceledException e)
			//{
			//	Debug.WriteLine($"\n{nameof(OperationCanceledException)} thrown\n");
			//	MessageBox.Show(e.Message);
			//}
			//catch (Exception e)
			//{
			//	MessageBox.Show(e.Message);
			//}
			catch (AggregateException e)
			{
				foreach (var ex in e.InnerExceptions)
				{
					OperationCanceledException oce = ex as OperationCanceledException;
					if (oce != null)
					{
						if (oce.CancellationToken == _Cts.Token)
						{
							Console.WriteLine("Operation canceled by user.");
						}
					}
					else
						Console.WriteLine(ex.Message);
				}
			}
			finally
			{
				_Cts.Dispose();
				_Cts = null;
			}
		}

		async Task Execute(TaskEntry entry)
		{
			CancellationToken ct = _Cts.Token;
			entry.Client.CancelToken = ct;
			string name = entry.Client.LoginId;
			try
			{
				entry.RepeatNo = 0;
				TestDef testDef = Program.Config.CurrentTest;
				entry.Client.LoginId = string.Format(testDef.LoginIdForm, testDef.LoginIdSeqBegin + entry.EntryIndex);

				InitClient(entry);

				for (int i = 0; i < testDef.RepeatCount && Program.State==ScenarioState.Running; i++)
				{
					// 초당 접속수 제한을 위한 랜덤 딜레이
					if (i == 0)
					{
						int msec = testDef.LoginsPerSec == 0 ? 0 : testDef.ClientCount * 1000 / testDef.LoginsPerSec;
						await Task.Delay(Program.Random.Next(msec), ct);
					}
					else
						await Task.Delay(1000);

					await TestOnce(entry);

					entry.RepeatNo = i + 1;
					if(i < testDef.RepeatCount-1)
						await Task.Delay(testDef.RepeatGap * 1000, ct);
				}
			}
			catch (Exception e)
			{
				entry.ErrorString = e.Message;
				entry.StackTrace = e.StackTrace;
			}
			finally
			{
				//_Cts.Dispose();
			}
			Debug.Write($"Execute End: {name}");
		}
		public virtual void InitClient(TaskEntry entry)
		{
		}

		public virtual Task TestOnce(TaskEntry entry)
		{

			return null;
		}
	}

	
}
