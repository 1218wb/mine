using Bot.Runners;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Bot
{
	public enum RunnerTypes
	{
		FrontTest,
		LoginTest,
		PokerPlay,
		PingTest,
	}

	public static class TestRunners
	{
		public static TestRunner[] Instances = {
			new FrontTestRunner(),
			new LoginTestRunner(),
			new PokerPlayRunner(),
			new PingTestRunner(),
		};
	}
	
	public class RunArg
	{
		public string Name;
		public string Desc;
		public string Value;
	}

	public class TestArgDef
	{
		public string Name;
		public string Desc;
		public string Value;
		public int Type;
	}

	public class TestArgAttribute : Attribute
	{
		public int Default { get; set; }
	}

	public class TestArg
	{
		public int Value;
		public TestArg(int Value) { this.Value = Value; }
	}

	public class TestDef
	{
		public string ServerAddress;
		public int Type;
		public string Name;
		public string Desc;
		public int ClientCount;
		public int LoginsPerSec;
		public string LoginIdForm;
		public int LoginIdSeqBegin;
		public int RepeatCount;
		public int RepeatGap;

		public TestArgDef[] Args = new TestArgDef[0];
	}

	public class RunnerDef
	{
		public int Type;
		public string Desc;

		public List<RunArg> Args = new List<RunArg>();

		public int GetArgInt(string name)
		{
			RunArg arg = Args.Find(i => i.Name == name);
			if (arg == null)
				throw new Exception("RunnerDef - No arg found:" + name);
			return int.Parse(arg.Value);
		}
	}
}
