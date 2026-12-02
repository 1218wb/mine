using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Framework
{
	public abstract class Singleton<T> where T : new()
	{
		private static readonly Lazy<T> _instance = new Lazy<T>(() => new T());

		[global::System.Diagnostics.DebuggerNonUserCodeAttribute]
		public static T Instance
		{
			get
			{
				return _instance.Value;
			}
		}


	}
}
