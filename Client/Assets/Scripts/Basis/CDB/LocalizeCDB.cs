namespace Basis.CDB
{
	public enum LocalDBType
	{
		UI,
		Quest,
		Stage,
		CharName,
		CharStory,
		Skill,
		MaterialItem,
		EquipItem,
		Guide,
		Direction,
	}

	public class LocalizeDef : IDef
	{
		public int Id;
		public string Text;

		public void OnLoad(ref DefLoader loader)
		{
			Id = loader.ReadInt();
			Text = loader.ReadString();
		}
	}

	public class LocalizeCDBs// : DictionaryDB<LocalizeDB, LocalizeDef>
	{
		//--public static Dictionary<int, string> map = new Dictionary<int, string>();

		public static void ChangeLang(LangType langType)
		{
			FrDebug.Log("LocalizeDB.ChangeLang: " + langType);

			UiLocalCDB.ChangeLang(langType);

			if (GuiManager.Instance != null)
				GuiManager.Instance.YFlip = langType == LangType.ARA;

			//QuestLocalDB.ChangeLang(langType);
			//StageLocalDB.ChangeLang(langType);
			//CharNameLocalDB.ChangeLang(langType);
			//CharStoryLocalDB.ChangeLang(langType);
			//SkillLocalDB.ChangeLang(langType);
			//MaterialItemLocalDB.ChangeLang(langType);
			//EquipItemLocalDB.ChangeLang(langType);
			//GuideLocalDB.ChangeLang(langType);
			//DirectionLocalDB.ChangeLang(langType);
		}

	}


	public class UiLocalCDB : DictionaryCDB<UiLocalCDB, LocalizeDef>
	{
		public UiLocalCDB()
			: base(DbId.UiLocal)
		{
		}
	}

	//public class QuestLocalDB : DictionaryDB<QuestLocalDB, LocalizeDef>
	//{
	//	public QuestLocalDB()
	//		: base(DbId.QuestLocalDB)
	//	{
	//	}

	//	protected override void OnLoadDef(LocalizeDef def, int recordIdx, IntPtr basePtr)
	//	{
	//		def.Text = FetchText(basePtr, def.__text);
	//	}
	//}

	//public class StageLocalDB : DictionaryDB<StageLocalDB, LocalizeDef>
	//{
	//	public StageLocalDB()
	//		: base(DbId.StageLocalDB)
	//	{
	//	}

	//	protected override void OnLoadDef(LocalizeDef def, int recordIdx, IntPtr basePtr)
	//	{
	//		def.Text = FetchText(basePtr, def.__text);
	//	}
	//}

	//public class CharNameLocalDB : DictionaryDB<CharNameLocalDB, LocalizeDef>
	//{
	//	public CharNameLocalDB()
	//		: base(DbId.CharNameLocalDB)
	//	{
	//	}

	//	protected override void OnLoadDef(LocalizeDef def, int recordIdx, IntPtr basePtr)
	//	{
	//		def.Text = FetchText(basePtr, def.__text);
	//	}
	//}

	//public class CharStoryLocalDB : DictionaryDB<CharStoryLocalDB, LocalizeDef>
	//{
	//	public CharStoryLocalDB()
	//		: base(DbId.CharStoryLocalDB)
	//	{
	//	}

	//	protected override void OnLoadDef(LocalizeDef def, int recordIdx, IntPtr basePtr)
	//	{
	//		def.Text = FetchText(basePtr, def.__text);
	//	}
	//}

	//public class SkillLocalDB : DictionaryDB<SkillLocalDB, LocalizeDef>
	//{
	//	public SkillLocalDB()
	//		: base(DbId.SkillLocalDB)
	//	{
	//	}


	//	protected override void OnLoadDef(LocalizeDef def, int recordIdx, IntPtr basePtr)
	//	{
	//		def.Text = FetchText(basePtr, def.__text);
	//	}
	//}

	//public class MaterialItemLocalDB : DictionaryDB<MaterialItemLocalDB, LocalizeDef>
	//{
	//	public MaterialItemLocalDB()
	//		: base(DbId.MaterialItemLocalDB)
	//	{
	//	}
	//	protected override void OnLoadDef(LocalizeDef def, int recordIdx, IntPtr basePtr)
	//	{
	//		def.Text = FetchText(basePtr, def.__text);
	//	}
	//}
	//public class EquipItemLocalDB : DictionaryDB<EquipItemLocalDB, LocalizeDef>
	//{
	//	public EquipItemLocalDB()
	//		: base(DbId.EquipItemLocalDB)
	//	{
	//	}
	//	protected override void OnLoadDef(LocalizeDef def, int recordIdx, IntPtr basePtr)
	//	{
	//		def.Text = FetchText(basePtr, def.__text);
	//	}
	//}

	//public class GuideLocalDB : DictionaryDB<GuideLocalDB, LocalizeDef>
	//{
	//	public GuideLocalDB()
	//		: base(DbId.GuideLocalDB)
	//	{
	//	}
	//	protected override void OnLoadDef(LocalizeDef def, int recordIdx, IntPtr basePtr)
	//	{
	//		def.Text = FetchText(basePtr, def.__text);
	//	}
	//}


	//public class DirectionLocalDB : DictionaryDB<DirectionLocalDB, LocalizeDef>
	//{
	//	public DirectionLocalDB()
	//		: base(DbId.DirectionLocalDB)
	//	{
	//	}
	//	protected override void OnLoadDef(LocalizeDef def, int recordIdx, IntPtr basePtr)
	//	{
	//		def.Text = FetchText(basePtr, def.__text);
	//	}
	//}
}