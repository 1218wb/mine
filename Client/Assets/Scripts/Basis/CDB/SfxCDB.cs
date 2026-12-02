namespace Basis.CDB
{

	public class SfxDef : IDef
	{
		public int Id;
		public string PrefabName;

		public void OnLoad(ref DefLoader loader)
		{
			Id = loader.ReadInt();
			PrefabName = loader.ReadString();
		}

	}


	public class SfxCDB : DictionaryCDB<SfxCDB, SfxDef>
	{
		public SfxCDB() :
			base(DbId.Sfx)
		{
		}


		public string FindSfxPrefabName(string id)
		{
			int hash = (int)CRC32.GetHashForAnsi(id);
			SfxDef def = FindDef(hash);
			return def == null ? null : (ResourcesPath.SfxRootDir + def.PrefabName);
		}
		public string GetSfxPrefabName(string id)
		{
			int hash = (int)CRC32.GetHashForAnsi(id);
			SfxDef def = GetDef(hash);
			return ResourcesPath.SfxRootDir + def.PrefabName;
		}
	}

}