#pragma warning disable 0618 // obsolete feature
#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
//#define USE_WEBREQUEST
#define USE_DECOMP_THREAD
#define USE_BUILD_DOWNLOADLIST_THREAD
using UnityEngine;
using System.Collections;
using UnityEngine.Networking;
using System.IO;
using System.Collections.Generic;
using System;
using System.Threading;

public enum ABDErrorType
{
	None,
	NetworkUnreachable,
	NetworkError,
	MasterFileWrong,
	BundleFileWrong,
	DiskFull,
	Unknown,
}
public enum ABDResultType
{
	None,
	Success,
	UseCancel,
	ErrorOccur,
}

public struct ABDResultInfo
{
	public ABDResultType type;
	public ABDErrorType error;
	public string errorDesc;
	public string errorFileName;
	public ABDResultInfo(ABDResultType resultType, ABDErrorType errorType = ABDErrorType.None, string errorDesc = null, string errorFileName = null)
	{
		this.type = resultType;
		this.error = errorType;
		this.errorDesc = errorDesc;
		this.errorFileName = errorFileName;
	}
}

public class ABDTransaction
{
	public int _bundleIdx = -1;
	public AsyncOperation _asyncOp;
	//public WWW _www;
	public WeakReference _www;
	public AssetBundleFileInfo bundleEntry;
	public int continuousNetworkErrorCnt = 0;
	public byte[] compressedData;
	public void Clear()
	{
		_bundleIdx = -1; _asyncOp = null; _www = null; continuousNetworkErrorCnt = 0;
	}
	public float delayTime; // 데이터를 받지 못하고 있는 시간.
	public float progress
	{
		get
		{
			if (_asyncOp != null)
				return _asyncOp.progress;
			if (_www != null)
			{
				try
				{
					WWW www = _www.Target as WWW;
					if (www != null)
						return www.progress;
				}
				catch (Exception e)
				{
					FrDebug.Log(e.Message);
					return 0;
				}
			}
			return 0;
		}
	}
}

public enum ABDState
{
	None,
	DownloadMasterFile, // 마스터파일 다운로드 중.
	CalcDownloadList, // 다운로드 받을 목록 계산 중.
	ShowConfirmMsg, // 다운로드 받으시겠습니까? 확인창이 떠 있는 상태.
	DownloadEachFile, // 번들파일들 다운로드 중(이전 구현에서만 쓰임).
	DownloadBundleFiles, // 번들파일들 다운로드 중.
	End, // 다운로드 종료됨 (성공, 실패 관계없이)

	ConfirmRetry, //(이전구현용)
	WaitRetry, //(이전구현용)
}

public delegate void OnABDResult(ABDResultInfo result);

/// <summary>
/// 이전Download로직과 번갈아 테스트하는 동안 사용될 공통 인터페이스
/// </summary>
public interface IAssetBundleDownloader
{
	ABDState GetState();
	void StartDownload(OnABDResult onComplete);
	int GetTotalDownloadCnt();
	int GetSavedCount();
	void GetBestProgress(out int nthFile, out float progress, out bool isDecompressing, out float delayTime);
}

public class AssetBundleDownloader : MonoBehaviour, IAssetBundleDownloader
{
	public static AssetBundleDownloader instance;

	ABDState _state;
	
	OnABDResult _onResult = null;

	public Dictionary<string, AssetBundleFileInfo> _remoteBundleEntries = new Dictionary<string, AssetBundleFileInfo>();
	public List<AssetBundleFileInfo> _downloadList = new List<AssetBundleFileInfo>();
	int _downloadSize = 0;

	string _bundleVersion;

	int _nextBundleIdx = -1;
	int _bestBundleIdxForProgBar = -1;

	static bool _useLZMA = false;
	string TARGET_BUNDLE_ID = "lzma";

	const float NETWORK_TIMEOUT = 20;
	public static int CONCURENT_DOWNLOAD_CNT = 2;
	
	List<ABDTransaction> _transactions = new List<ABDTransaction>();

	Thread _listBuildThread = null;
	ABDResultInfo _listBuildThreadResult = new ABDResultInfo();


	//////////////////////////////////////////////////////////////
	//압축해제 쓰레드 및 변수들

	Thread _decompressThread = null;
	byte[] _decompOutBuf = new byte[0];
	class DecompJob
	{
		public int bundleIdx;
		public byte[] compressedData; // 압축되어 있는 번들데이터
		public string savePath; // 저장경로
		public int crc; // 압축해제후 체크할 파일CRC
	}
	List<DecompJob> _decompQueue = new List<DecompJob>();
	int _decompQueueDataSize = 0; // 현재 decompQueue에 들어있는 압축번들 총용량.
	const int DECOMP_QUEUE_DATA_SIZE_MAX = 15 * 1024 * 1024; // decompQueue의 용량을 제한한다.
	int _decompQueueWaitingIdx = -1; // decompQueue용량 제한으로 대기중인 Transaction번호
	enum DecompState
	{
		None,
		Decompressing,
		ErrorOccur,
	}
	DecompState _decompState = DecompState.None;
	bool _doQuitDecompThread = false;
	//static string _decompFilePath;
	//static int _decompCRC = 0;
	ABDResultInfo _decompResult = new ABDResultInfo();
	
	void Awake()
	{
		instance = this;
	}

	void OnDestroy()
	{

	}

	public ABDState GetState() { return _state; }
	public int GetTotalDownloadCnt() { return _downloadList.Count; }
	public int GetSavedCount() { return Math.Min(_nextBundleIdx + 1, _downloadList.Count); }
	public void GetBestProgress(out int nthFile, out float progress, out bool isDecompressing, out float delayTime)
	{
		// 동시 다운로드시 파일진행표현이 일관되게 하기 위해 
		// '_bestBundleIdxForProgBar'도움을 얻어 현재 출력해야 할 진행도를 결정한다.
		if (_bestBundleIdxForProgBar == -1)
			nthFile = _nextBundleIdx;
		else
			nthFile = (_bestBundleIdxForProgBar == _downloadList.Count) ? _bestBundleIdxForProgBar : (_bestBundleIdxForProgBar + 1);

		progress = 0;
		delayTime = 0;
		for (int i = 0; i < _transactions.Count; i++)
		{
			if (_transactions[i]._bundleIdx == _bestBundleIdxForProgBar)
				progress = _transactions[i].progress;
			if (delayTime < _transactions[i].delayTime)
				delayTime = _transactions[i].delayTime;
		}
		isDecompressing = _decompQueueWaitingIdx != -1;
	}
	
	public void StartDownload(OnABDResult onResult)
	{
		StartDownload(onResult, true, FrontInfo.wantBundleId);
	}

	public void StartDownload(OnABDResult onResult, bool useLZMA, string BundleId)
	{
		AssetBundleDownloader._useLZMA = useLZMA;
		TARGET_BUNDLE_ID = BundleId;
		_onResult = onResult;
		_state = ABDState.None;
		//_result = ABDResultType.None;
		_downloadList.Clear();
		_transactions.Clear();
		_ChangeState(ABDState.DownloadMasterFile);
		_nextBundleIdx = -1;
		_bestBundleIdxForProgBar = -1;
		_doQuitDecompThread = false;
		_downloadSize = 0;
		_remoteBundleEntries.Clear();
		_downloadList.Clear();
		_decompQueueDataSize = 0;
		_decompQueue.Clear();
	}

	void Update()
	{
		if (_state == ABDState.End)
			return;

		// 완료시 성공으로 종료(nextBundleIdx가 최대값이고 진행중인 Transaction도 없는 상태)
		if (_downloadList != null && _nextBundleIdx == _downloadList.Count && _transactions.Count == 0)
		{
			_ChangeState(ABDState.End, new ABDResultInfo(ABDResultType.Success));
		}

#if USE_BUILD_DOWNLOADLIST_THREAD
		if (_state == ABDState.CalcDownloadList && _listBuildThreadResult.type == ABDResultType.Success)
		{
			_listBuildThread.Join();

			// 다운로드할 목록이 없으면 성공으로 종료
			if (_downloadList.Count == 0)
				_ChangeState(ABDState.End, new ABDResultInfo(ABDResultType.Success));
			else
				_ChangeState(ABDState.ShowConfirmMsg);
		}
#endif
	}

	void _ChangeState(ABDState newState, ABDResultInfo resultInfo = default(ABDResultInfo))
	{
		if (_state == newState)
		{
			_TestLog("same State:" + newState);
			return;
		}
		_TestLog("Change State:" + newState);

		_state = newState;

		switch (_state)
		{
			case ABDState.DownloadMasterFile:
				_decompressThread = new Thread(new ThreadStart(_DecompressThreadLoop));
				_decompressThread.Start();
				StartCoroutine(_StartDownloadMasterFile());
				break;

			case ABDState.CalcDownloadList:
#if USE_BUILD_DOWNLOADLIST_THREAD
				_listBuildThread = new Thread(new ThreadStart(StaticBuildDownloadList));
				_listBuildThread.Start();
#else
				StartCoroutine(_BuildDownloadList());
#endif
				break;

			case ABDState.ShowConfirmMsg:
				if (MainFrame.Instance != null)
					_ShowDownloadConfirmMsg();
				else
					_ChangeState(ABDState.DownloadBundleFiles); // MainFrame없는 유닛테스트 환경인 경우 바로 다운로드 시작.
				break;

			case ABDState.DownloadBundleFiles:
				for(int i=0; i<Math.Min(CONCURENT_DOWNLOAD_CNT, _downloadList.Count); i++)
					_DownloadNextBundle();
				break;
			
			case ABDState.End:
				if (_decompressThread != null)
				{
					_doQuitDecompThread = true;
					_decompressThread.Join();
					_decompressThread = null;
				}
				_decompOutBuf = null;
				GC.Collect();

				// 패치가 성공적으로 완료되었으니, 임시저장된 마스터파일을 원래이름으로 rename.
				if (resultInfo.type == ABDResultType.Success)
				{
					string tempPath = AssetBundleConfig.m_LocalPath + @"BundleMasterFileInfo.bundlelist.tmp";
					string finalPath = AssetBundleConfig.m_LocalPath + @"BundleMasterFileInfo.bundlelist";
					if (File.Exists(finalPath))
						File.Delete(finalPath);
					File.Move(tempPath, finalPath);
					// 마스터 정보 교체.
					AssetBundleConfig.GetMasterFileInfo().bundleVersion = _bundleVersion;
					AssetBundleConfig.GetMasterFileInfo().bundleEntries = _remoteBundleEntries;

					AssetBundleLoadModule._master.bundleVersion = _bundleVersion;
					AssetBundleLoadModule._master.bundleEntries = _remoteBundleEntries;
				}

				_onResult(resultInfo);
				break;
		}
	}


	IEnumerator _StartDownloadMasterFile()
	{
		string url = AssetBundlePathUtil.GetMasterFileRemoteURL(TARGET_BUNDLE_ID, string.Empty, FrUtil.GetPlatformName());
		//string url = "http:////playearth.iptime.org:4001/Bundle/frablist__" + TARGET_BUNDLE_ID + "_android.bundlelist";
		Debug.Log("<color=yellow>URL: " + url + "</color>");

		byte[] data = null;

#if USE_WEBREQUEST
		UnityWebRequest www = UnityWebRequest.Get(url);
		yield return www.Send();

		if (www.isNetworkError || www.isHttpError)
		{
			string desc = (www.responseCode > 0) ? (www.error + " StatusCode " + www.responseCode) : www.error;
			_OnErrorOccur(ABDErrorType.NetworkError, desc);
			yield break;
		}
		//if (www.isNetworkError || www.responseCode != 200)
		//{
		//	string desc = (www.responseCode > 0) ? ("StatusCode " + www.responseCode) : www.error;
		//	_OnErrorOccur(ABDErrorType.NetworkError, desc);
		//	yield break;
		//}
		data = www.downloadHandler.data;
#else

		WWW www = new WWW(url);

		// 타임아웃 체크
		bool isTimeout = false;
		float timer = 0;
		float prevProgress = 0;
		while (!www.isDone)
		{
			if (prevProgress < www.progress) { prevProgress = www.progress; timer = 0; }
			if (timer > NETWORK_TIMEOUT) { isTimeout = true; break; }
			timer += Time.unscaledDeltaTime;
			yield return null;
		}
		if (isTimeout)
		{
			www.Dispose();
			_OnErrorOccur(ABDErrorType.NetworkError, "Timeout");
			yield break;
		}

		
		if (www.error != null)
		{
			string desc = www.error;
			if (desc == "Unknown Error")
				desc = "StatusCode 1";
			if (www.responseHeaders != null)
			{
				int statusCode = www.responseHeaders.ContainsKey("STATUS") ? _parseResponseCodeFromWWW(www.responseHeaders["STATUS"]) : 0;
				desc = (statusCode > 0) ? ("StatusCode " + statusCode) : www.error;
			}
			_OnErrorOccur(ABDErrorType.NetworkError, desc);
			yield break;
		}

		if (DeveloperConfig.Instance.network.forceNetError != 0)
		{
			string desc = "ForceNetError " + DeveloperConfig.Instance.network.forceNetError;
			_OnErrorOccur(ABDErrorType.NetworkError, desc);
			yield break;
		}

		data = www.bytes;
#endif
		
		try
		{
			// 마스터파일은 임시로 저장해 둔다(번들을 모두 받은 후 정식이름으로 변경).
			using (FileStream writeFile = new FileStream(AssetBundleConfig.m_LocalPath + @"BundleMasterFileInfo.bundlelist.tmp", FileMode.Create))
			{
				writeFile.Write(data, 0, data.Length);
				writeFile.Close();
			}

			// 마스터 데이터 구성
			using (MemoryStream deserialize = new MemoryStream(data))
			{
				List<string> lines = new List<string>();
				using (StreamReader reader = new StreamReader(deserialize))
				{
					string line;
					while ((line = reader.ReadLine()) != null)
						lines.Add(line);
				}

				_bundleVersion = lines[0];

				char[] delim = new char[] { '\t' };
				for (int i = 1; i < lines.Count; i++)
				{


					string[] tokens = lines[i].Split(delim);

					string key = string.Format(@"{0}/{1}", tokens[0], tokens[2]).ToLower();

					if (tokens.Length == 5) //파일경로, 파일이름, 폴더이름, CRC, 파일용량
						_remoteBundleEntries.Add(key, new AssetBundleFileInfo(tokens[0], tokens[1], tokens[2], Int32.Parse(tokens[3]), Int32.Parse(tokens[4]), 0, string.Empty));
					else if (tokens.Length == 6) //파일경로, 파일이름, 폴더이름, CRC, 파일용량, 번들해시
						_remoteBundleEntries.Add(key, new AssetBundleFileInfo(tokens[0], tokens[1], tokens[2], Int32.Parse(tokens[3]), Int32.Parse(tokens[4]), 0, tokens[5]));
					else if (tokens.Length == 7) //파일경로, 파일이름, 폴더이름, CRC, 파일용량, 압축용량, 번들해시
						_remoteBundleEntries.Add(key, new AssetBundleFileInfo(tokens[0], tokens[1], tokens[2], Int32.Parse(tokens[3]), Int32.Parse(tokens[4]), Int32.Parse(tokens[5]), tokens[6]));
					else
					{
						_OnErrorOccur(ABDErrorType.MasterFileWrong);
						yield break;
					}
				}

				_ChangeState(ABDState.CalcDownloadList);
			}
		}
		catch (Exception e)
		{
			// master 파일데이터 깨짐?
			ABDErrorType errType = FrUtil.IsDiskFullException(e) ? ABDErrorType.DiskFull : ABDErrorType.MasterFileWrong;
			_OnErrorOccur(errType, e.Message);
		}
	}

	/// <summary>
	/// 마스터에 기록된 번들목록을 체크하여 패치가 필요한 파일을 가려낸다. 
	/// </summary>
#if USE_BUILD_DOWNLOADLIST_THREAD
	public static void StaticBuildDownloadList()
	{
		instance._BuildDownloadList();
	}

	public void _BuildDownloadList()
#else
	IEnumerator _BuildDownloadList()
#endif
	{
		try {
#if !USE_BUILD_DOWNLOADLIST_THREAD
			float prevTime = Time.realtimeSinceStartup;
#endif
			_downloadList.Clear();
			int counter = 0;
			_downloadSize = 0;
			
			string retError;
			AssetBundleMasterInfo local = AssetBundleConfig.GetMasterFileInfo(); // 안드로이드는 그대로 쓴다

			foreach (var remoteEntry in _remoteBundleEntries)
			{
				string key = remoteEntry.Key;
				AssetBundleFileInfo remoteInfo = remoteEntry.Value;

				//FrDebug.Log("Downloader._BuildDownloadList() check.. " + counter + " t:" + DateUtil.GetDeviceTimeForOffline());
				counter++;

				if (local.bundleEntries.Count == 0)
				{
					//마스터 파일없기 때문에 다 검사

					if (!AssetBundleFileUtil.CheckFileConsistency(remoteInfo, true, out retError))
					{
						//FrDebug.Log("Downloader._BuildDownloadList() - AddFile: " + _remoteBundleEntries[key].GetBundleLocalSaveFilePath());
						_downloadList.Add(remoteInfo);
						_downloadSize += remoteInfo.GetCompressedSize();
					}
				}
				else
				{
					//마스터 파일이 있기 때문에 마스터파일 기준으로 검사한다.
					AssetBundleFileInfo localInfo;
					if (local.bundleEntries.TryGetValue(key, out localInfo))
					{
						//저장, 받은 마스터파일에 해쉬 정보가 있는가 없는가부터 판단한다
						if (localInfo.hash != string.Empty && remoteInfo.hash != string.Empty)
						{
							//둘다 해쉬가 있으면 해쉬로 비교한다.
							//기존 마스터 파일에 있더라
							if (localInfo.hash == remoteInfo.hash)
							{
								//해쉬가 같으면 패스

								// 단, 번들이름이 다르면 받아야 한다. (누군가의 실수로 번들은 같지만 meta파일이 바뀌어 번들이름이 달라진 경우)
								if (localInfo.bundleName != remoteInfo.bundleName)
								{
									_downloadList.Add(remoteInfo);
									_downloadSize += remoteInfo.GetCompressedSize();
								}
							}
							else
							{
								if (localInfo.crc == remoteInfo.crc)
								{
									//마스터 파일 기준으로 해쉬가 다른데 CRC가 같으면 문제가 발생 할 수 있기 때문에 에러를 뱉어주낟
									string msg = string.Format("해쉬를 다르지만 CRC 같이 동일한 파일입니다. 확인이 필요합니다.\n{0}", remoteInfo.bundleName);
									//GuiManager.Instance.ShowMsgBox(I18N.Translate("알림"), msg);
									FrDebug.Log(msg);
	#if !USE_BUILD_DOWNLOADLIST_THREAD
									yield return null;
	#endif
								}

								//해쉬가 다르면 파일이 있는지와 해쉬가를 비교한후에 다운로드 리스트에 추가한다.
								if (!AssetBundleFileUtil.CheckFileConsistency(remoteInfo, true, out retError))
								{
									//FrDebug.Log("Downloader._BuildDownloadList() - AddFile: " + _remoteBundleEntries[key].GetBundleLocalSaveFilePath());
									_downloadList.Add(remoteInfo);
									_downloadSize += remoteInfo.GetCompressedSize();
								}
							}
						}
						else
						{
							//한개의 파일이라도 해쉬정보가 없으면 옛날 번들임으로 (소프트 런칭)
							//그냥 전부다 다시 받아서 저장해준다.
							//CRC 값이 다르면 파일이 있는지와 CRC를 비교한후에 다운로드 리스트레 추가한다.
							if (!AssetBundleFileUtil.CheckFileConsistency(remoteInfo, true, out retError))
							{
								//FrDebug.Log("Downloader._BuildDownloadList() - AddFile: " + _remoteBundleEntries[key].GetBundleLocalSaveFilePath());
								_downloadList.Add(remoteInfo);
								_downloadSize += remoteInfo.GetCompressedSize();
							}
						}

					}
					else
					{
						//마스터파일 리스트에 없으면 일단 무조건 추가해준다.
						_downloadList.Add(remoteInfo);
						_downloadSize += remoteInfo.GetCompressedSize();
					}
				}

	#if !USE_BUILD_DOWNLOADLIST_THREAD
				if (Time.realtimeSinceStartup - prevTime > 0.05f)
				{
					prevTime = Time.realtimeSinceStartup;
					yield return null;
				}
	#endif
			}

			// 크기순으로 정렬
			_downloadList.Sort((a, b) => a.compressedSize.CompareTo(b.compressedSize));

			System.GC.Collect();
		}
		catch(Exception e)
		{
			_listBuildThreadResult = new ABDResultInfo(ABDResultType.ErrorOccur, ABDErrorType.Unknown, e.Message);
			return;
		}

		// 가장 큰 번들사이즈로 decompress OutBuf를 생성해 둔다.
		int maxUncompressSize = 0;
		for (int i = 0; i < _downloadList.Count; i++)
			if (_downloadList[i].size > maxUncompressSize)
				maxUncompressSize = _downloadList[i].size;

		_decompOutBuf = new byte[maxUncompressSize];

#if USE_BUILD_DOWNLOADLIST_THREAD
		_listBuildThreadResult = new ABDResultInfo(ABDResultType.Success);
#else
		if (_downloadList.Count == 0)
			_ChangeState(ABDState.End, new ABDResultInfo(ABDResultType.Success));
		else
			_ChangeState(ABDState.ShowConfirmMsg);
#endif
	}

	void _ShowDownloadConfirmMsg()
	{
		string msg = string.Empty;
		if (FrApplication.IsMobileAndroid)
		{
            long size = 0;// FrAndroidPlugin.Instance.getTotalExternalMemorySize();

			if (size <= _downloadSize + 50 * 1024 * 1024) // DownloadSize이외에 약간 더 확보한다(일단 50M정도)
			{
				msg = string.Format(I18N.Translate("용량부족_설치불가"), I18N.NumberWithByteSuffix(_downloadSize), I18N.NumberWithByteSuffix(size));
				GuiManager.Instance.ShowSystemMsgBox(msg, MsgBoxType.Ok).SetResultCb(delegate(UiResult uiResult)
				{
					MainFrame.Instance.QuitApplication();
				});
				return;
			}
			else
			{
			}
		}

		string downloadSizeText = string.Empty;

		// 한국어이거나, 추가패시시에만 사이즈 표시.
		bool isShowSize = (DeviceConfig.Instance.Lang == LangType.KOR) || (AssetBundleConfig.BUNDLE_VERSION != @"0");

		if (isShowSize)
			downloadSizeText = @"(" + I18N.NumberWithByteSuffix(_downloadSize) + @")";

		msg = string.Format(I18N.Translate("추가게임데이터_다운로드_경고"), downloadSizeText);
		GuiManager.Instance.ShowSystemMsgBox(msg, MsgBoxType.YesNo).SetResultCb(delegate(UiResult uiResult)
		{
			if (uiResult.btId == ButtonId.Cancel)
			{
				_ChangeState(ABDState.End, new ABDResultInfo(ABDResultType.UseCancel));
			}
			else
			{
				_ChangeState(ABDState.DownloadBundleFiles);
			}
		});
	}

	void _DownloadNextBundle()
	{
		if (_transactions.Count >= CONCURENT_DOWNLOAD_CNT)
			return;

		if(_nextBundleIdx+1 >= _downloadList.Count)
		{
			_nextBundleIdx = _downloadList.Count;
			return;
		}
		_nextBundleIdx++;

		ABDTransaction t = new ABDTransaction();
		t._bundleIdx = _nextBundleIdx;
		t.bundleEntry = _downloadList[_nextBundleIdx];
			
		_transactions.Add(t);

		if (_bestBundleIdxForProgBar == -1)
			_bestBundleIdxForProgBar = _nextBundleIdx;

		StartCoroutine(_DownloadBundleCoroutine(t, 0, _OnEachBundleDownloadComplete));
	}

	void _OnEachBundleDownloadComplete(ABDResultInfo resultInfo)
	{
		if (resultInfo.type == ABDResultType.Success)
			_DownloadNextBundle();
		else
			_OnErrorOccur(resultInfo.error, resultInfo.errorDesc, resultInfo.errorFileName);
	}

	public IEnumerator _DownloadBundleCoroutine(ABDTransaction transaction, float preWaitTime, Action<ABDResultInfo> onResultCallback)
	{
		while (_isShowingNetErrorMsgBox)
			yield return null;

		// 네트웍 에러에 의한 자동 재시도인 경우, 몇초간 대기
		if (preWaitTime > 0)
			yield return new WaitForSeconds(preWaitTime);

		string url = string.Format(@"{0}{1}/{2}/{3}", AssetBundleConfig.m_downloadRootUrl,
			_bundleVersion, 
			FrUtil.GetPlatformName(),			
			System.Uri.EscapeUriString(transaction.bundleEntry.bundleName.Replace(@".frab", @".frzp")));

		if (FrontInfo.ServiceStage < ServiceStages.Submission)
			Debug.Log("<color=yellow>URL: " + url + "</color>");

		byte[] data = null;

#if USE_WEBREQUEST
		UnityWebRequest www = UnityWebRequest.Get(url);
		//UnityWebRequest www = UnityWebRequest.GetAssetBundle(transaction.url);
		transaction._asyncOp = www.Send();
		yield return transaction._asyncOp;

		if (www.isNetworkError || www.isHttpError)
		{
			string desc = (www.responseCode > 0) ? (www.error + " StatusCode " + www.responseCode) : www.error;
			_OnErrorOccur(ABDErrorType.NetworkError, desc);
			yield break;
		}
		//if (www.isError && www.responseCode != 200))
		//{
		//	string desc = (www.responseCode > 0) ? ("StatusCode " + www.responseCode) : www.error;
		//	_OnErrorOccur(ABDErrorType.NetworkError, desc);
		//	yield break;
		//}
		data = www.downloadHandler.data;
#else
		
		WWW www = new WWW(url);
		transaction._www = new WeakReference(www);

		// 타임아웃 체크
		bool isTimeout = false;
		float timer = 0;
		float prevProgress = 0;
		while (!www.isDone)
		{
			if (prevProgress < www.progress) { prevProgress = www.progress; timer = 0; }
			if (timer > NETWORK_TIMEOUT) { isTimeout = true; break; }
			timer += Time.unscaledDeltaTime;
			transaction.delayTime = timer;
			yield return null;
		}
		if (isTimeout)
		{
			www.Dispose();
			transaction._www = null;
			_OnErrorOccur(ABDErrorType.NetworkError, "Timeout", transaction.bundleEntry.bundleName, transaction);
			yield break;
		}
		
		transaction.delayTime = 0;

		if (!www.isDone || !string.IsNullOrEmpty(www.error))
		{
			string desc = www.error;
			if (desc == "Unknown Error")
				desc = "StatusCode 1";
			if (www.responseHeaders != null)
			{
				int statusCode = www.responseHeaders.ContainsKey("STATUS") ? _parseResponseCodeFromWWW(www.responseHeaders["STATUS"]) : 0;
				desc = (statusCode > 0) ? ("StatusCode " + statusCode) : www.error;
			}
			_OnErrorOccur(ABDErrorType.NetworkError, desc, transaction.bundleEntry.bundleName, transaction);
			yield break;
		}

		if (DeveloperConfig.Instance.network.forceNetError != 0)
		{
			string desc = "ForceNetError " + DeveloperConfig.Instance.network.forceNetError;
			_OnErrorOccur(ABDErrorType.NetworkError, desc, transaction.bundleEntry.bundleName, transaction);
			yield break;
		}
		data = www.bytes;
#endif

		transaction.compressedData = data;

		//string savePath = "Download/" + transaction.fileName;
		//FileManager.SaveBytes("Download/" + transaction.fileName, data);

#if USE_DECOMP_THREAD
		// 압축해제 쓰레드에 작업이 등록될때까지 대기
		while (_TryToRegisterDecompJob(transaction) == false)
			yield return null;
#else
		//byte[] decompressedData = null;
		//Timer timer = new Timer();
		//timer.Start();
		//int ret = lzma.decompressAssetBundle(data, ref decompressedData);
		//if (ret != 0)
		//{
		//	onResult(new ABDResultInfo(ABDResultType.ErrorOccur, ABDErrorType.NetworkError, "Decompress Error(" + ret + ")"));
		//	yield break;
		//}
		//float etime = timer.GetElapsedTime();
		//_Log(transaction.fileName + " - " + (float)www.downloadedBytes / (1024 * 1024) + "MB UnzipTime:" + etime);

		Timer timer = new Timer();
		timer.Start();
		
		_UnzipAndSave(data, "Download/", transaction.fileName);
		
		float etime = timer.GetElapsedTime();
		float MB = (float)data.Length / (1024 * 1024);
		_Log(transaction.fileName + " - " + MB + "MB UnzipTime:" + etime + " (rate:" + etime / MB + ")");
#endif
		
		if (_decompState == DecompState.ErrorOccur)
		{
			onResultCallback(_decompResult);
			yield break;
		}

		if (transaction._bundleIdx == _bestBundleIdxForProgBar)
			_bestBundleIdxForProgBar = -1;

		transaction.Clear();
		_transactions.Remove(transaction);


		onResultCallback(new ABDResultInfo(ABDResultType.Success, ABDErrorType.None));
	}


	// 연속으로 발생한 네트웍 에러 카운터
	int _continuousNetworkErrorCnt = 0;
	bool _isShowingNetErrorMsgBox = false;

	void _OnErrorOccur(ABDErrorType error, string errorDesc = null, string errorFileName = null, ABDTransaction currTransaction=null)
	{
		errorDesc = _RefineErrorDesc(errorDesc);

		if (error == ABDErrorType.NetworkError
			&& MainFrame.Instance != null) // MainFrame없는 (MsgBox불가) 환경(UnitTest)일땐 재시도하지 않고 바로 에러 처리.
		{
			
			if (currTransaction != null)
				currTransaction.continuousNetworkErrorCnt++;
			else
				_continuousNetworkErrorCnt++;

			int continuousNetworkErrorCnt = (currTransaction != null) ? currTransaction.continuousNetworkErrorCnt : _continuousNetworkErrorCnt;

			FrDebug.Log("continuousNetworkErrorCnt: " + continuousNetworkErrorCnt);

			// 연속 네트웍 에러가 한번이라면 자동 재시도 (또는 다른 트랜젝션에 의해 재시도 창이 떠있는 경우라면)
			if (continuousNetworkErrorCnt == 1 || _isShowingNetErrorMsgBox)
			{
				if (_state == ABDState.DownloadMasterFile)
					StartCoroutine(_StartDownloadMasterFile());
				else if(_state == ABDState.DownloadBundleFiles)
					StartCoroutine(_DownloadBundleCoroutine(currTransaction, 2.0f, _OnEachBundleDownloadComplete));
			}
			else // 그 이상이라면 재시도 확인창
			{
				_isShowingNetErrorMsgBox = true;
				string networkErrorMsg = I18N.Translate("네트웍_연결_이상");
				if(!networkErrorMsg.Contains("."))
					networkErrorMsg += ".";
				string errorMsg = networkErrorMsg + @" " + I18N.Translate("다시_시도하시겠습니까") + @"\n[88cccc]\n" + errorDesc + @"[-]\n[888888][sub]" + errorFileName;
				GuiManager.Instance.ShowMsgBox(I18N.Translate("다운로드"), errorMsg, MsgBoxType.YesNo).SetResultCb(delegate(UiResult uiResult)
				{
					_isShowingNetErrorMsgBox = false;

					if (uiResult.btId == ButtonId.OK)
					{
						_continuousNetworkErrorCnt = 0;
						if (currTransaction != null)
							currTransaction.continuousNetworkErrorCnt = 0;

						if (_state == ABDState.DownloadMasterFile)
							StartCoroutine(_StartDownloadMasterFile());
						else if (_state == ABDState.DownloadBundleFiles)
							StartCoroutine(_DownloadBundleCoroutine(currTransaction, 0, _OnEachBundleDownloadComplete));
					}
					else
					{
						MainFrame.Instance.QuitApplication();
					}
				});
			}
			return;
		}
		
		if(errorFileName == null)
			errorFileName = (currTransaction==null) ? string.Empty : currTransaction.bundleEntry.bundleName;

		_ChangeState(ABDState.End, new ABDResultInfo(ABDResultType.ErrorOccur, error, errorDesc, errorFileName));
	}

	public void GetProgress(out int index, out int totalCount, out int bestIdxForProgBar, out List<ABDTransaction> transactions, out int decompJobCnt, out int decompJobSize)
	{
		index = _nextBundleIdx;
		totalCount = _downloadList==null ? 0 : _downloadList.Count;
		transactions = _transactions;
		bestIdxForProgBar = _bestBundleIdxForProgBar;
		decompJobCnt = _decompQueue.Count;
		decompJobSize = _decompQueueDataSize;
	}

	bool _TryToRegisterDecompJob(ABDTransaction transaction)
	{
		// 만약 decompQueue제한으로 큐잉 대기중인 transaction이 있다면, 다른 transaction은 우선순위가 밀림.
		if (_decompQueueWaitingIdx != -1 && transaction._bundleIdx != _decompQueueWaitingIdx)
			return false;

		lock (_decompQueue)
		{
			// DecompQueue에 MAX값 이상 대기중인 데이터가 존재하면 등록 실패. (Decompress가 진행되어 Queue용량이 줄어들어야 등록됨)
			if (_decompQueue.Count > 0 && (_decompQueueDataSize + transaction.bundleEntry.compressedSize) > DECOMP_QUEUE_DATA_SIZE_MAX)
			{
				_decompQueueWaitingIdx = transaction._bundleIdx;
				return false;
			}
			_decompQueueWaitingIdx = -1;

			// 작업을 등록한다.
			DecompJob job = new DecompJob();
			job.bundleIdx = transaction._bundleIdx;
			job.compressedData = transaction.compressedData;
			job.crc = transaction.bundleEntry.crc;
			job.savePath = transaction.bundleEntry.GetBundleLocalSaveFilePath();
			_decompQueue.Add(job);
			_decompQueueDataSize += job.compressedData.Length;
		}
		return true;
	}

	static void _StaticDecompressThreadLoop()
	{
		instance._DecompressThreadLoop();
	}

	/// <summary>
	/// 압축 풀어주는 쓰레드 핸들러
	/// </summary>
	void _DecompressThreadLoop()
	{
		_TestLog("Start Decompressing Thread.");
		while (true)
		{
			// 다음 작업을 꺼낸다.
			DecompJob job = null;
			lock (_decompQueue)
			{
				if (_decompQueue.Count > 0)
				{
					job = _decompQueue[0];
					_decompQueue.RemoveAt(0);
					_decompQueueDataSize -= job.compressedData.Length;
				}
			}

			// 작업이 없을 땐 루프
			if (job == null)
			{
				if (_doQuitDecompThread)
					break;
				Thread.Sleep(10);
				continue;
			}

			// 압축 풀기 시작
			_decompState = DecompState.Decompressing;

			_TestLog("Unzip Start! " + job.bundleIdx);
			try
			{
				_decompResult = _DecompressBundleAndSave(job.compressedData, job.savePath, job.crc);
			}
			catch (Exception e)
			{
				ABDErrorType errType = FrUtil.IsDiskFullException(e) ? ABDErrorType.DiskFull : ABDErrorType.BundleFileWrong;
				_decompResult = new ABDResultInfo(ABDResultType.ErrorOccur, errType, e.Message, Path.GetFileName(job.savePath));
			}

			_TestLog("Unzip End! " + job.bundleIdx);

			_decompState = (_decompResult.type==ABDResultType.Success) ? DecompState.None : DecompState.ErrorOccur;

			if(_decompState == DecompState.ErrorOccur)
				break;
		}
		_TestLog("Exit Decompressing Thread.");
	}

	int _parseResponseCodeFromWWW(string statusLine)
	{
		int ret = 0;

		string[] components = statusLine.Split(' ');
		if (components.Length < 3)
		{
			_TestLog("invalid response status: " + statusLine);
		}
		else
		{
			if (!int.TryParse(components[1], out ret))
			{
				_TestLog("invalid response code: " + components[1]);
			}
		}

		return ret;
	}

	ABDResultInfo _DecompressBundleAndSave(byte[] data, string filePath, int crc)
	{
		if(_useLZMA)
		{
			int uncompressedSize = 0;
			int ret = lzma.FrDecompressBuffer(data, ref _decompOutBuf, out uncompressedSize);
			if (ret != 0)
				return new ABDResultInfo(ABDResultType.ErrorOccur, ABDErrorType.BundleFileWrong, "decompress error " + ret, Path.GetFileName(filePath));

			//long startTime = DateUtil.GetDeviceTimeForOffline();
			int crcCompute = CRC32.GetHash(_decompOutBuf, 0, uncompressedSize);
			//_Log(Path.GetFileName(filePath) + " CRC Compute Time(ms): " + (DateUtil.GetDeviceTimeForOffline() - startTime));

			if(crc != crcCompute)
				return new ABDResultInfo(ABDResultType.ErrorOccur, ABDErrorType.BundleFileWrong, "CRC mismatch", Path.GetFileName(filePath));

			FileManager.SaveBytes(filePath, _decompOutBuf, uncompressedSize);
		}
		else
		{
			//ionic 안쓰는 버전으로 재작성 필요.
			//using (MemoryStream inStream = new MemoryStream(data, 0, data.Length))
			//{
			//	inStream.Seek(0, SeekOrigin.Begin);

			//	using (ZipFile zip = ZipFile.Read(inStream))
			//	{
			//		if (File.Exists(filePath))
			//			File.Delete(filePath);

			//		zip.ExtractExistingFile = ExtractExistingFileAction.OverwriteSilently;
			//		zip.ExtractAll(Path.GetDirectoryName(filePath));
			//	}
			//}
		}
		return new ABDResultInfo(ABDResultType.Success);
	}

	string _RefineErrorDesc(string errorDesc)
	{
		if (errorDesc == null)
			return null;
		if(errorDesc.ToLower().Contains("resolve host")) // 꽤 장황한 메시지이므로 간결하게 줄인다.
			return "Network Unreachable.";
		return errorDesc;
	}

	static void _TestLog(string s)
	{
		//Debug.Log(s);
	}

}
