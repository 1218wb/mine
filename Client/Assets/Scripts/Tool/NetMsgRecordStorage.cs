#pragma warning disable 0618 // obsolete feature
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

#if UNITY_EDITOR

/// <summary>
/// NetMsgRecordToolWindow에서 사용하는 데이터(네트웍 메시지 목록)의 영속적인 저장을 하기 위한 더미 에셋.
/// </summary>
public class NetMsgRecordStorage : MonoBehaviour
{

	static NetMsgRecordStorage _Instance;

	public static NetMsgRecordStorage Instance
	{
		get
		{
			if (_Instance == null)
			{
				GameObject go = AssetDatabase.LoadAssetAtPath(@"Assets/ToolSettings/NetMsgRecordStorage.prefab", typeof(GameObject)) as GameObject;
				if (go == null)
				{
					GameObject inst = new GameObject(@"NetMsgRecordStorage", typeof(NetMsgRecordStorage));
					go = PrefabUtility.CreatePrefab(@"Assets/ToolSettings/NetMsgRecordStorage.prefab", inst);
					NGUITools.Destroy(inst);

					//go = AssetDatabase.LoadAssetAtPath("Assets/ToolSettings/NetMsgRecordStorage.prefab", typeof(GameObject)) as GameObject;
				}
				_Instance = go.GetComponent<NetMsgRecordStorage>();
			}
			return _Instance;
		}
	}


	[System.Serializable]
	public struct Record
	{
		public bool isRequest;
		public long time;
		public int reqNo;
		public string title;
		public string msg;
	}

	public int _maxRecords = 100;
	public List<Record> _records = new List<Record>();
	public void AddRecord(bool isReq, int reqNo, string title, string msg)
	{
		long time = ClockManager.utcNow.Ticks;
		if (_records.Count > _maxRecords)
			_records.RemoveAt(0);
		_records.Add(new Record() { isRequest = isReq, time = time, reqNo = reqNo, title = title, msg = msg });
	}

	public Record GetRecord(int index)
	{
		return _records[index];
	}
}

#endif