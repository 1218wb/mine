namespace Basis.CDB
{
	public enum SoundCategory
	{
		Test = 0,
		Bgm,
		Effect,
		Ui,
		Voice,
		Ambient,
	}

	public class SoundDef : IDef
	{
		public int Id;
		public int Category; // SoundCategory

		public string fileName;

		public int loop;
		public float volume;

		public void OnLoad(ref DefLoader loader)
		{
			Id = loader.ReadInt();
			Category = loader.ReadInt();
			fileName = loader.ReadString();
			loop = loader.ReadInt();
			volume = 0.01f * loader.ReadInt();
		}
	}


	public class SoundCDB : DictionaryCDB<SoundCDB, SoundDef>
	{
		public SoundCDB() :
			base(DbId.Sound)
		{
		}
		public SoundDef GetDefByIdString(string id)
		{
			int idHash = CRC32.GetHashForAnsi(id);
			SoundDef def = FindDef(idHash);
			if (def == null)
				ExceptionUtil.Throw(typeof(SoundCDB).ToString() + " - Invalid id: " + id);
			return def;
		}

		public SoundDef FindDefByIdString(string id)
		{
			int idHash = CRC32.GetHashForAnsi(id);
			return FindDef(idHash);
		}
	}
}