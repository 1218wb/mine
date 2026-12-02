using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Framework
{
	/// <summary>
	/// 
	/// </summary>
	public interface INotifier
	{
		/// <summary>
		/// 
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="msg"></param>
		void Response<T>(T msg);// where T : Google.Protobuf.IMessage;

		/// <summary>
		/// 
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="msg"></param>
		void Notify<T>(T msg);// where T : Google.Protobuf.IMessage;

		///// <summary>
		///// 
		///// </summary>
		///// <returns></returns>
		//INotifierInfo GetInfo();
	}

	///// <summary>
	///// 
	///// </summary>
	//public interface INotifierInfo
	//{
	//	/// <summary>
	//	/// 
	//	/// </summary>
	//	DebugLevel DebugLevel { get; }
	//}
}
