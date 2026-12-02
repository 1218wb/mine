
namespace Basis.CDB
{
	using System.Runtime.InteropServices;
	using System.Collections.Generic;
	using System;
	using System.Linq;
	using System.Text;
	using System.Threading.Tasks;
	using Newtonsoft.Json;
	using Engine.Framework;
	using System.IO;

	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	public class CDBHeader
	{
		[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
		public byte[] sig;
		public int recordCnt;
		public int fieldCnt;
		public int recordSize;
		public int textBufferSize;
		public int indexMapCnt;
		public int checksum;
		//public Flags flags { get { return (Flags)_flags; } }
	}

	public enum CDBType
	{
		Dictionary,
		Sequential,
		Base1Sequential,
	}

	public struct DefLoader
	{
		public IntPtr recordPtr;
		public IntPtr textPtr;
		public int offset;
#if DEBUG
		public int Id;
#endif
		public int ReadInt()
		{
			int n = Marshal.ReadInt32(recordPtr, offset);
#if DEBUG
			if (offset == 0)
				Id = n;
#endif
		offset += 4;
			return n;
		}
		public long ReadLong()
		{
			long n = Marshal.ReadInt64(recordPtr, offset); offset += 8;
			return n;
		}
		public string ReadString()
		{
			int offset = ReadInt();
			if (offset == 0)
				return string.Empty;
			return Marshal.PtrToStringUni(textPtr + offset);
		}
		public T[] ReadArray<T>()
		{
			int offset = ReadInt();
			if (offset == 0)
				return new T[0];
			string s = Marshal.PtrToStringUni(textPtr + offset);
			return JsonConvert.DeserializeObject<T[]>(s);
		}
		
	}

	public interface IDef
	{
		void OnLoad(ref DefLoader loader);
	}

	public interface ICDB<DefT>
	{
		void Init();

		/// <summary>
		/// FindDef()는 검색 실패시 null을 리턴. (대조적으로 GetDef()는 검색 실패시 예외 발생)
		/// </summary>
		DefT FindDef(int id, OnDefRegistered<DefT> onRegistered = null);

		/// <summary>
		/// GetDef()는 검색 실패시 예외 발생. (대조적으로 FindDef()는 검색 실패시 null을 리턴)
		/// </summary>
		DefT GetDef(int id);

		DefT[] GetAllDefs();

		int GetChecksum();
	}

	public interface IReloadableCDB
	{
		void _Reload();
		bool HasInstance();
	}

	public abstract class CDBList
	{
		static List<IReloadableCDB> _dbList = new List<IReloadableCDB>();

		public static List<IReloadableCDB> GetLoadedDBList() { return _dbList; }

		public static void Add(IReloadableCDB db)
		{
			_dbList.Add(db);
		}
		public static void Remove(IReloadableCDB db)
		{
			_dbList.Remove(db);
		}

		public static void ReloadAll()
		{
			for (int i = 0; i < _dbList.Count; i++)
			{
				_dbList[i]._Reload();
			}
			_dbList.Clear();
		}

	}

	[Flags]
	public enum Flags
	{
	}


	public delegate void OnDefRegistered<DefT>(DefT def);

	public abstract class CDBBase<DatabaseT, DefT> : IReloadableCDB, ICDB<DefT>
		where DatabaseT : class, IReloadableCDB, ICDB<DefT>, new()
		where DefT : IDef, new()
	{
		public DbId _dbId { get; protected set; } = DbId.InvalidId;
		
		protected static DatabaseT _instance;

		protected CDBType _type;

		public static DatabaseT Instance
		{
			get
			{
				if (_instance == null)
				{
					_instance = new DatabaseT();
					//CDBList.Add(_instance);
					_instance.Init();
				}

				return _instance;
			}
		}

		protected virtual string DBPath
		{
			get
			{
				return @"..\CDBs\" + _dbId + ".cdb";
			}

		}

		protected bool _loadAll = false;

		// '인덱스맵'의 배열. 인덱스맵이란 레코드데이터들이 아직 로드되지 않았어도 특정 key(id등)에 해당하는 레코드가 몇번째에 존재하는지 알 수 있는 테이블이다.
		// Dictionary형의 DB는 기본적으로 1개의 인덱스 맵(_indexMaps[0])이 있으며, 시트의 Export설정의 필드에 'index'속성이 지정되어 있으면 2개 이상의 인덱스 맵을 가질 수도 있다. 
		//
		// 첫번째 indexMap은 <defId, 레코드인덱스> 형식. 여기서 defId는 Def의 id이며, primary ID라고 생각해도 좋다.
		// 두번째부터의 indexMap은 <key, defId> 형식. 여기서 key는 secondary ID이며 DB시트의 익스포트 항목에서 index로 표기한 필드이다(예: myField:index).
		protected Dictionary<int, int>[] _indexMaps;// = new Dictionary<int, int>(); // <id, index>
		protected byte[] _dbBytes;

		protected CDBHeader _header;

		protected const int HEADER_SIZE = 28;
		protected int _recordAreaOffset = 0;
		protected int _textAreaOffset = 0;

		public CDBBase(DbId dbId, CDBType type, bool loadAll = true)
		{
			_dbId = dbId;
			_type = type;
			_loadAll = loadAll;
		}

		//public static void ChangeLang(LangType langType)
		//{
		//	_langType = langType;
		//	Reload();
		//}

		public bool HasInstance() { return _instance != null; }

		public int GetChecksum() { return _header.checksum;  }

		public void _Reload()
		{
			Reload();
		}
		
		public static void Reload()
		{
			DatabaseT cdb = new DatabaseT();
			cdb.Init();
			cdb.GetAllDefs();
			_instance = cdb;
		}

		protected int ReadInt(IntPtr ptr, ref int offset)
		{
			return Marshal.ReadInt32(ptr, offset+=4);
		}

		//public string FetchText(IntPtr basePtr, int offset)
		//{
		//	if (offset == 0)
		//		return null;
		//	IntPtr stringPtr = new IntPtr(basePtr.ToInt64() + _textAreaOffset + offset);
		//	return Marshal.PtrToStringUni(stringPtr);
		//}
		//protected int[] FetchIntArray(IntPtr basePtr, int offset)
		//{
		//	if (offset == 0)
		//		return new int[0];
		//	string s = FetchText(basePtr, offset);
		//	return jsonToObj<int[]>(s);
		//}
		//protected long[] FetchLongArray(IntPtr basePtr, int offset)
		//{
		//	if (offset == 0)
		//		return new long[0];
		//	string s = FetchText(basePtr, offset);
		//	return jsonToObj<long[]>(s);
		//}
		//protected float[] FetchFloatArray(IntPtr basePtr, int offset)
		//{
		//	if (offset == 0)
		//		return new float[0];
		//	string s = FetchText(basePtr, offset);
		//	return jsonToObj<float[]>(s);
		//}
		//protected T FetchObject<T>(IntPtr basePtr, int offset)
		//{
		//	if (offset == 0)
		//		return default(T);
		//	string s = FetchText(basePtr, offset);
		//	return jsonToObj<T>(s);
		//}

		//protected T jsonToObj<T>(string s)
		//{
		//	return JsonConvert.DeserializeObject<T>(s);
		//}
		public virtual void Init()
		{
			if (_dbId == DbId.InvalidId)
			{
				OnPreLoad();
				return;
			}

			//float startTime = Time.realtimeSinceStartup;

			// 전체 데이터 배열을 로드한다.
			//
			//System.Environment.SetEnvironmentVariable("MONO_REFLECTION_SERIALIZER", "yes");


			string dbPath = DBPath;

			Console.WriteLine($"Init CDB[{dbPath}]");

			_dbBytes = File.ReadAllBytes(dbPath);
			
			// 배열의 메모리를 고정시킨다. (그렇지 않으면 마샬링 중, GC에 의해 _dbBytes의 실제 메모리 위치가 이동돼 버릴 우려가 있다)
			//
			GCHandle handle = GCHandle.Alloc(_dbBytes, GCHandleType.Pinned);

			// 헤더를 얻어낸다.
			//
			IntPtr intPtr = handle.AddrOfPinnedObject();
			_header = (CDBHeader)Marshal.PtrToStructure(intPtr, typeof(CDBHeader));

			//if (_header.recordSize != Marshal.SizeOf(typeof(DefT)))
			//	throw new ServerError((int)Protocol.ErrorCode.Fail, typeof(DatabaseT).ToString() + " - Record size mismatch. File.RecordSize: " + _header.recordSize + " DefClass.Size: " + Marshal.SizeOf(typeof(DefT)));

			//bool hasIndexMap = ((_header.flags & Flags.HasIndexTable) != 0);

			// 레코드영역과 텍스트영역의 위치를 계산
			//
			_recordAreaOffset = HEADER_SIZE + _header.indexMapCnt * _header.recordCnt * 4;
			_textAreaOffset = _recordAreaOffset + _header.recordSize * _header.recordCnt;

			// 만약 인덱스맵이 있으면 추출한다.
			//
			int[] firstIdxMap = null;

			if (_header.indexMapCnt > 0)
			{
				_indexMaps = new Dictionary<int, int>[_header.indexMapCnt];

				for (int i = 0; i < _header.indexMapCnt; i++)
				{
					_indexMaps[i] = new Dictionary<int, int>();
					IntPtr indexMapPtr = new IntPtr(intPtr.ToInt64() + HEADER_SIZE + i * _header.recordCnt * 4);
					int[] idxMap = new int[_header.recordCnt];
					if (i == 0)
						firstIdxMap = idxMap;

					Marshal.Copy(indexMapPtr, idxMap, 0, _header.recordCnt);
					for (int j = 0; j < idxMap.Length; j++)
					{
						if (i == 0)
							_indexMaps[i].Add(idxMap[j], j);
						else
						{
							if (!_indexMaps[i].ContainsKey(idxMap[j]))
								_indexMaps[i].Add(idxMap[j], firstIdxMap[j]);
						}
					}
				}
			}


			if (_loadAll)
			{
				OnPreLoad();
				loadAllDefs(handle, firstIdxMap);
				handle.Free(); // 메모리 고정을 푼다.
				OnPostLoad();
				_dbBytes = null;
			}
			else
			{
				handle.Free(); // 메모리 고정을 푼다.
				OnPreLoad();
			}

			//RbDebug.Log(string.Format("DB Binary Loading Time:{0}, DbId:{1}", (Time.realtimeSinceStartup - startTime), _dbId));
		}

		protected virtual void OnPreLoad() { }
		protected virtual void OnLoadAll() { }

		// 'loadAll'옵션을 준 DB에서만 사용되며 'LoadAll'이후 호출된다.
		protected virtual void OnPostLoad() { }

		/// <summary>
		/// FindDef()는 검색 실패시 null을 리턴. (대조적으로 GetDef()는 검색 실패시 예외 발생)
		/// </summary>
		public abstract DefT FindDef(int id, OnDefRegistered<DefT> onRegistered = null);

		/// <summary>
		/// GetDef()는 검색 실패시 예외 발생. (대조적으로 FindDef()는 검색 실패시 null을 리턴)
		/// </summary>
		public virtual DefT GetDef(int id)
		{
			DefT def = FindDef(id);
			if (def == null)
				throw new GameException((int)Protocol.ErrorCode.Fail, typeof(DatabaseT).ToString() + " - Invalid id: " + id);
			return def;
		}

		public int GetRecordCnt()
		{
			return _header.recordCnt;
		}

		public virtual DefT GetDefByRecordIndex(int idx)
		{
			if (idx >= _header.recordCnt)
				throw new GameException((int)Protocol.ErrorCode.Fail, typeof(DatabaseT).ToString() + " - Invalid record index: " + idx);
			return _LoadDef(idx);
		}

		//protected virtual void OnLoadDef(DefT def, int recordIdx, IntPtr basePtr, IntPtr recordPtr)
		//{
		//}

		public DefT _LoadDef(int idx)
		{

			GCHandle handle = GCHandle.Alloc(_dbBytes, GCHandleType.Pinned);
			IntPtr basePtr = handle.AddrOfPinnedObject();

			IntPtr recordPtr = basePtr + (_recordAreaOffset + _header.recordSize * idx);

			DefT def = new DefT();
			//Marshal.PtrToStructure(recordPtr, def);

			DefLoader loader = new DefLoader() { recordPtr = recordPtr, textPtr = basePtr + _textAreaOffset };

			def.OnLoad(ref loader);

			if(loader.offset != _header.recordSize)
				throw new GameException((int)Protocol.ErrorCode.Fail, typeof(DatabaseT).ToString() + " - Record size mismatch. File.RecordSize: " + _header.recordSize + " DefClass.Size: " + loader.offset);
#if DEBUG
			if (_type == CDBType.Sequential && loader.Id != idx)
				throw new GameException((int)Protocol.ErrorCode.Fail, typeof(DatabaseT).ToString() + " - Wrong Sequential CDB. (Idx:" + idx + " Id:" + loader.Id + ")");
			if (_type == CDBType.Base1Sequential && loader.Id != idx + 1)
				throw new GameException((int)Protocol.ErrorCode.Fail, typeof(DatabaseT).ToString() + " - Wrong Base1Sequential CDB. (Idx:" + idx + " Id:" + loader.Id + ")");
#endif
			handle.Free();

			return def;
		}

		// secondary ID로 primary ID(defId)를 얻어낸다.
		public virtual int FindDefIdByIndexMap(int indexMapIdx, int key)
		{
			if(indexMapIdx <= 0)
				throw new GameException((int)Protocol.ErrorCode.Fail, "FindDefIdByIndexMap must take 'indexMapIdx' greater than '0'.");
			int defId;
			if (!_indexMaps[indexMapIdx].TryGetValue(key, out defId))
				return -1;
			return defId;
		}

		protected virtual int GetRecordIdx(int indexMapIdx, int id)
		{
			if(_indexMaps == null)
				throw new GameException((int)Protocol.ErrorCode.Fail, "The IndexMap not exists.");
			int idx;
			if (_indexMaps[indexMapIdx].TryGetValue(id, out idx))
				return idx;
			return -1;
		}

		// 해당 레코드인덱스의 defId를 리턴. 인덱스맵에서 선형검색하기 때문에 제한해서 쓸 것.
		protected virtual int GetIdAtRecordIdx(int indexMapIdx, int idx)
		{
			if(_indexMaps == null)
				throw new GameException((int)Protocol.ErrorCode.Fail, "The IndexMap not exists.");
			foreach (KeyValuePair<int, int> entry in _indexMaps[indexMapIdx])
			{
				if (entry.Value == idx)
					return entry.Key;
			}
			return -1;
		}

		protected virtual void loadAllDefs(GCHandle handle, int[] idList)
		{
		}

		// 모든 목록을 리턴한다.
		// 주의사항: 'loadAll'옵션을 주지 않은 대용량 DB는 툴이나 테스트 목적외엔 호출하지 말 것.
		public virtual DefT[] GetAllDefs()
		{
			return null;
		}

		// 수동으로 def를 추가하는 경우 사용. 게임로직에서 직접사용하지 않는다.
		public virtual void _AddDef(int id, DefT def)
		{
		}

		public Dictionary<int, int>[] _AccessIndexMaps()
		{
			return _indexMaps;
		}

	}

	public abstract class DictionaryCDB<DatabaseT, DefT> : CDBBase<DatabaseT, DefT>
		where DatabaseT : class, IReloadableCDB, ICDB<DefT>, new()
		where DefT : class, IDef, new()
	{
		protected Dictionary<int, DefT> _dictionary = new Dictionary<int, DefT>();

		public DictionaryCDB(DbId dbId, bool loadAll = false)
			: base(dbId, CDBType.Dictionary, loadAll)
		{

		}

		/// <summary>
		/// FindDef()는 검색 실패시 null을 리턴. (대조적으로 GetDef()는 검색 실패시 예외 발생)
		/// </summary>
		public override DefT FindDef(int id, OnDefRegistered<DefT> onRegistered = null)
		{
			DefT def;
			if (_dictionary.TryGetValue(id, out def))
				return def;

			int idx;
			if (!_indexMaps[0].TryGetValue(id, out idx))
				return null;

			def = _LoadDef(idx);
			_dictionary.Add(id, def);

			if (onRegistered != null)
				onRegistered(def);

			return def;
		}


		protected override void loadAllDefs(GCHandle handle, int[] idList)
		{
			if (idList == null)
				throw new GameException((int)Protocol.ErrorCode.Fail, "Dictionary type CDB should have the index map.");
			IntPtr basePtr = handle.AddrOfPinnedObject();
			DefLoader loader = new DefLoader();
			loader.recordPtr = basePtr + _recordAreaOffset;
			loader.textPtr = basePtr + _textAreaOffset;
			
			for (int idx = 0; idx < _header.recordCnt; idx++)
			{
				DefT def = new DefT();

				//Marshal.PtrToStructure(recordPtr, def);

				loader.offset = 0;

				def.OnLoad(ref loader);

				if (loader.offset != _header.recordSize)
					throw new GameException((int)Protocol.ErrorCode.Fail, typeof(DatabaseT).ToString() + " - Record size mismatch. File.RecordSize: " + _header.recordSize + " DefClass.Size: " + loader.offset);

				_dictionary.Add(idList[idx], def);

				loader.recordPtr += _header.recordSize;
			}
		}

		DefT[] _cachedAllDefs = null;

		// 모든 목록을 리턴한다.
		// 주의사항: 'loadAll'옵션을 주지 않은 대용량 DB는 툴이나 테스트 목적외엔 호출하지 말 것.
		public override DefT[] GetAllDefs()
		{
			if (_cachedAllDefs == null)
			{
				_cachedAllDefs = new DefT[_dictionary.Count];
				if (_loadAll)
				{
					int idx = 0;
					foreach (DefT def in _dictionary.Values)
						_cachedAllDefs[idx++] = def;
				}
				else
				{
					int idx = 0;
					foreach (int id in _indexMaps[0].Keys)
					{
						DefT def = GetDef(id);
						_cachedAllDefs[idx++] = def;
					}
				}
			}
			return _cachedAllDefs;
		}

		// 수동으로 def를 추가하는 경우 사용. 게임로직에서 직접사용하지 않는다.
		public override void _AddDef(int id, DefT def)
		{
			_dictionary.Add(id, def);
		}
	}

	public abstract class SequentialCDB<DatabaseT, DefT> : CDBBase<DatabaseT, DefT>
		where DatabaseT : class, IReloadableCDB, ICDB<DefT>, new()
		where DefT : class, IDef, new()
	{
		protected DefT[] _array;
		protected bool _hasAllLoaded = false;

		public SequentialCDB(DbId dbId, bool loadAll = false)
			: base(dbId, CDBType.Sequential, loadAll)
		{

		}
		public SequentialCDB(DbId dbId, CDBType type, bool loadAll = false)
			: base(dbId, type, loadAll)
		{
		}


		protected override void OnPreLoad()
		{
			_array = new DefT[_header.recordCnt];
		}

		/// <summary>
		/// FindDef()는 검색 실패시 null을 리턴. (대조적으로 GetDef()는 검색 실패시 예외 발생)
		/// </summary>
		public override DefT FindDef(int id, OnDefRegistered<DefT> onRegistered = null)
		{
			if (_header.recordCnt <= id)
				return null;

			DefT def = _array[id];

			if (def != null)
				return def;

			def = _LoadDef(id);

			_array[id] = def;

			if (onRegistered != null)
				onRegistered(def);

			return def;
		}

		protected override void loadAllDefs(GCHandle handle, int[] idList)
		{
			_hasAllLoaded = true;
			
			IntPtr basePtr = handle.AddrOfPinnedObject();
			DefLoader loader = new DefLoader();
			loader.recordPtr = basePtr + _recordAreaOffset;
			loader.textPtr = basePtr + _textAreaOffset;

			for (int idx = 0; idx < _header.recordCnt; idx++)
			{
				DefT def = new DefT();

				//Marshal.PtrToStructure(recordPtr, def);

				loader.offset = 0;

				def.OnLoad(ref loader);
#if DEBUG
				int id = Marshal.ReadInt32(loader.recordPtr, 0);

				if(_type == CDBType.Sequential && id != idx)
					throw new GameException((int)Protocol.ErrorCode.Fail, typeof(DatabaseT).ToString() + " - Wrong Sequential CDB. (Idx:" + idx + " Id:" + id + ")");
				if (_type == CDBType.Base1Sequential && id != idx+1)
					throw new GameException((int)Protocol.ErrorCode.Fail, typeof(DatabaseT).ToString() + " - Wrong Base1Sequential CDB. (Idx:" + idx + " Id:" + id + ")");
#endif
				if (loader.offset != _header.recordSize)
					throw new GameException((int)Protocol.ErrorCode.Fail, typeof(DatabaseT).ToString() + " - Record size mismatch. File.RecordSize: " + _header.recordSize + " DefClass.Size: " + loader.offset);

				_array[idx] = def;

				loader.recordPtr += _header.recordSize;
			}
		}

		public override DefT[] GetAllDefs()
		{
			if (!_hasAllLoaded)
			{
				for (int i = 0; i < _array.Length; i++)
				{
					if (_array[i] == null)
						_array[i] = FindDef(i);
				}
				_hasAllLoaded = true;
			}
			return _array;
		}
	}

	public abstract class Base1SequentialCDB<DatabaseT, DefT> : SequentialCDB<DatabaseT, DefT>
		where DatabaseT : class, IReloadableCDB, ICDB<DefT>, new()
		where DefT : class, IDef, new()
	{
		public Base1SequentialCDB(DbId dbId, bool loadAll = false)
			: base(dbId, CDBType.Base1Sequential, loadAll)
		{
		}

		/// <summary>
		/// FindDef()는 검색 실패시 null을 리턴. (대조적으로 GetDef()는 검색 실패시 예외 발생)
		/// </summary>
		public override DefT FindDef(int id, OnDefRegistered<DefT> onRegistered = null)
		{
			int idBase0 = id - 1;

			if (idBase0 < 0 || _header.recordCnt <= idBase0)
				return null;

			DefT def = _array[idBase0];

			if (def != null)
				return def;

			def = _LoadDef(idBase0);

			_array[idBase0] = def;

			if (onRegistered != null)
				onRegistered(def);

			return def;
		}

		public override DefT[] GetAllDefs()
		{
			if (!_hasAllLoaded)
			{
				for (int i = 0; i < _array.Length; i++)
				{
					if (_array[i] == null)
						_array[i] = FindDef(i + 1);
				}
				_hasAllLoaded = true;
			}
			return _array;
		}
	}



}
