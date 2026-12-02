namespace Basis.CDB
{
	using System;

	public class CountryCodeDef : IDef
	{
		public int Id; // ex) 401
		public string Code; // ex) KR
		
		public void OnLoad(ref DefLoader loader)
		{
			Id = loader.ReadInt();
			Code = loader.ReadString();
		}
	}

	public class CountryCodeCDB : Base1SequentialDB<CountryCodeCDB, CountryCodeDef>
	{
		public CountryCodeCDB() :
			base(DbId.CountryCode, true)
		{
		}
	}



}
