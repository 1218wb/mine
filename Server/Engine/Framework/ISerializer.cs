using System;
namespace Engine.Framework
{
	public interface ISerializer
	{
		void Serialize(System.IO.Stream output);
	}
}
