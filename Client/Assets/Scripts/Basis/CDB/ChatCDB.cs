namespace Basis.CDB
{
	using System;

	public class ChatDef : IDef
	{
		public int Id;
		public int SortNo;
		public string Message;
		
		public void OnLoad(ref DefLoader loader)
		{
			Id = loader.ReadInt();
			SortNo = loader.ReadInt();
			string msgKey = loader.ReadString();
			
			Message = I18N.Translate(msgKey);
		}
	}

	public class ChatCDB : Base1SequentialDB<ChatCDB, ChatDef>
	{
		public ChatCDB() :
			base(DbId.Chat, true)
		{
		}
	}



}
