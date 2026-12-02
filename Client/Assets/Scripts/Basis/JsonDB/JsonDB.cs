using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
//using JsonFx.Json;

#if NO_USE
public abstract class JsonDB
{
	public DbId _dbId { get; protected set; }

#pragma warning disable 0414
	private float _initStartTime = 0;
#pragma warning restore 0414

	public JsonDB(DbId dbId)
	{
		_dbId = dbId;
	}

	public void PreInit()
	{
		_initStartTime = Time.realtimeSinceStartup;
	}
	public void PostInit()
	{
		//RbDebug.Log(string.Format("DB Sheets Loading Time:{0}, DbId:{1}", (Time.realtimeSinceStartup - _initStartTime), _dbId));

		FrDebug.Log(LogCat.DBLoadTime, string.Format("DB Sheets Loading Time:{0}, DbId:{1}", (Time.realtimeSinceStartup - _initStartTime), _dbId));
	}

	public virtual void Verify()
	{
	}
}


public class RbJsonObject<T>
{
	public T records = default(T);
}

public class RbJsonLoader<T>
{
	public static T Load(string path, bool forcedNonBundle = false)
	{
		TextAsset textAsset = (forcedNonBundle ? Resources.Load(path, typeof(TextAsset)) : FrResources.Instance.Load(path, typeof(TextAsset))) as TextAsset;
		ExceptionUtil.Throw(textAsset != null, @"Failed load Text : " + path);
		int offset = FrUtil.HasBomUTF8(textAsset.bytes) ? 3 : 0;
		String json = Encoding.UTF8.GetString(textAsset.bytes, offset, textAsset.bytes.Length - offset);
		//T obj = FrUtil.JsonToObj<T>(json);
		T obj = FrUtil.JsonToObj<T>(json);
		return obj;
	}

	public static void Load(string path, List<T> dataList, bool forcedNonBundle = false)
	{
		TextAsset textAsset = (forcedNonBundle ? Resources.Load(path, typeof(TextAsset)) : FrResources.Instance.Load(path, typeof(TextAsset))) as TextAsset;

		FrDebug.Assert(textAsset != null, "Path : " + path);
		int offset = FrUtil.HasBomUTF8(textAsset.bytes) ? 3 : 0;
		String s = Encoding.UTF8.GetString(textAsset.bytes, offset, textAsset.bytes.Length - offset);
		RbJsonObject<List<T>> cdbObj = FrUtil.JsonToObj<RbJsonObject<List<T>>>(s);

		List<T> records = cdbObj.records;

		for (int i = 0; i < records.Count; i++)
		{
			T t = records[i];
			dataList.Add(t);
		}
	}

	//protected static bool IsBomUTF8(byte[] bytes)
	//{
	//	if(bytes.Length >=3 && bytes[0]==0xEF && bytes[1]==0xBB &&  bytes[2]==0xBF)
	//		return true;
	//	return false;
	//}

	public static void LoadFromTextAsset(TextAsset textAsset, List<T> dataList)
	{
		int offset = FrUtil.HasBomUTF8(textAsset.bytes) ? 3 : 0;
		String s = Encoding.UTF8.GetString(textAsset.bytes, offset, textAsset.bytes.Length - offset);
		RbJsonObject<List<T>> cdbObj = FrUtil.JsonToObj<RbJsonObject<List<T>>>(s);

		List<T> records = cdbObj.records;

		for (int i = 0; i < records.Count; i++)
		{
			T t = records[i];
			dataList.Add(t);
		}
	}

}

#endif