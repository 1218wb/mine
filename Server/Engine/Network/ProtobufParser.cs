using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Network
{
	internal class ProtobufParser<T> where T : Google.Protobuf.IMessage<T>
	{
#pragma warning disable RECS0108 // 제네릭 형식의 정적 필드에 대해 경고합니다.
		internal static readonly System.Reflection.PropertyInfo field = typeof(T).GetProperty("Parser", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
#pragma warning restore RECS0108 // 제네릭 형식의 정적 필드에 대해 경고합니다.
		public static readonly Google.Protobuf.MessageParser<T> Parser = (Google.Protobuf.MessageParser<T>)field.GetValue(null);
		public Google.Protobuf.MessageParser GetParser()
		{
			return Parser;
		}
	}
}
