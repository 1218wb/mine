
#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.

using UnityEngine;
using System.Collections;
using System;
using System.Net;
using System.Text;
using System.IO;
using System.Collections.Generic;

public partial class MainFrame
{
#if UKYANG_NETWORK_TEST
	bool _showTestUI;

	GUIStyle _guiStyle;
	GUIStyle _buttonStyle;
	string _testTitle = string.Empty;
	string _resultMsg = string.Empty;
	bool _autoRedirect = true;
	string _postText =  "{\"clientVer\":102,\"osType\":1,\"marketType\":0,\"_reqNo_\":0 }";
	string _postUri = "http://playearth.iptime.org:81/version/check";
	string[] _websocketUris = new string[] {
		"ws://kow-sea.gamevil.com/websocket",
		"ws://kow-us.gamevil.com/websocket",
		"ws://kow-eu.gamevil.com/websocket",
		"ws://kow-qa.gamevil.com/websocket",
		"ws://playearth.iptime.org:81/websocket",
		"ws://playearth.iptime.org:80/websocket",
		"ws://echo.websocket.org/echo" };
	int _websocketUriIdx = 0;

	int SIZE(int sizeIn1280)
	{
		return sizeIn1280 * Screen.width / 1280;
	}

	void OnGUI()
	{
		if (_showTestUI)
			_FillRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.5f));

		GUILayout.BeginHorizontal();
		{
			GUILayout.Space(Screen.width / 2);
			GUI.color = Color.yellow;
			if (GUILayout.Button(string.Empty, GUILayout.Width(SIZE(40)), GUILayout.Height(SIZE(30))))
				_showTestUI = !_showTestUI;
			GUI.color = Color.white;
		}
		GUILayout.EndHorizontal();

		if (!_showTestUI)
			return;
		
		if (_guiStyle == null)
			_guiStyle = new GUIStyle();
		if (_buttonStyle == null)
			_buttonStyle = new GUIStyle(GUI.skin.button);

		_buttonStyle.fontSize = _guiStyle.fontSize = SIZE(20);
		_buttonStyle.normal.textColor = _guiStyle.normal.textColor = Color.white;
		_buttonStyle.hover.textColor = _guiStyle.hover.textColor = Color.white;

		GUI.color = Color.white;
		//GUILayout.Label("Ping google:" + _pingTestResult, _guiStyle);

		_DrawNetworkStatus();

		GUILayout.Space(SIZE(10));

		_DrawNetworkTest();

		
	}

	string _pingTestResult = string.Empty;

	void InitDevTest()
	{
		//StartCoroutine(StartPing());
	}

	void _DrawNetworkStatus()
	{
		GUILayout.Label("[ServerTime] " + DateUtil.FormatTime_HMMSS(ClockManager.utcNow.Ticks), _guiStyle);

		if (Networks.netBehaviours[NetworkIndex.Main] != null)
		{
			NetBehaviour netBe = Networks.netBehaviours[NetworkIndex.Main];

			GUILayout.Label("[Websocket] OpenState:" + NetServiceWebsocket2.Instance.IsOpened() + " State:" + NetServiceWebsocket2.Instance.status, _guiStyle);

			StringBuilder sb = new StringBuilder();
			List<NetManager.SendInfo> sendQueue = Networks.netManagers[NetworkIndex.Main]._sendQueue;
			lock (sendQueue)
			{
				for (int i = 0; i < Mathf.Min(10, sendQueue.Count); i++)
				{
					NetManager.SendInfo sendInfo = sendQueue[i];
					sb.Append(@" [" + i + @"] " + sendInfo.rd.protocolId);
				}
			}
			GUILayout.Label("[Net State] " + string.Format(@"State:{0} StateTime:{1} Waiting Protocol:{2}", netBe._state.ToString(), (int)netBe._stateTime, sb.ToString()), _guiStyle);
		}

	}

	WebSocket _ws = null;

	void _DrawNetworkTest()
	{
		GUILayoutOption W = GUILayout.Width(SIZE(200));
		GUILayoutOption H = GUILayout.Height(SIZE(50));

		GUILayout.BeginHorizontal();
		{
			if (GUILayout.Button("Send HTTP Post", _buttonStyle, W, H))
			{
				_testTitle = "Send HTTP Post";
				_resultMsg = string.Empty;
				HTTPRequest http = new HTTPRequest(new Uri(_postUri), false, true, (req, resp) =>
				{
					if (resp == null) { _resultMsg = "unreachable"; return; }
					else if (200 != resp.StatusCode) { _resultMsg = "StatusCode:" + resp.StatusCode; return; }
					_resultMsg = Encoding.UTF8.GetString(resp.Data);
					resp.Dispose();
				});
				http.RawData = Encoding.ASCII.GetBytes(_postText);
				http.MethodType = HTTPMethods.Post;
				http.Send();
			}
		}
		GUILayout.EndHorizontal();

		GUILayout.BeginHorizontal();
		{
			if (GUILayout.Button("Toggle Test URI", _buttonStyle, W, H))
				_websocketUriIdx = (_websocketUriIdx == _websocketUris.Length-1) ? 0 : _websocketUriIdx+1;
			GUILayout.Label(_websocketUris[_websocketUriIdx], _guiStyle);
			string wsState = string.Empty;
			if (_ws == null)
				wsState = "None";
			else if (_ws.IsOpen)
				wsState = "Opened";
			else
				wsState = "Closed";
			GUILayout.Label(" STATE: " + wsState, _guiStyle);
			GUILayout.FlexibleSpace();
		}
		GUILayout.EndHorizontal();

		GUILayout.Space(SIZE(10));

		GUILayout.BeginHorizontal();
		{
			if (GUILayout.Button("Open WS", _buttonStyle, W, H))
			{
				_testTitle = "Open Websocket";
				_resultMsg = string.Empty;
				_ws = new WebSocket(new Uri(_websocketUris[_websocketUriIdx]));
				_ws.OnOpen += delegate(WebSocket sender)
				{
					_resultMsg = "Websocket has opened.";
				};
				_ws.OnClosed += delegate(WebSocket sender, UInt16 code, string message)
				{
					_resultMsg = "Websocket has closed. Code:" + code + " msg:" + message;
				};
				_ws.OnError += delegate(WebSocket sender, Exception e)
				{
					_resultMsg = "Websocket has an error:" + (e == null ? "null" : e.Message);
				};
				_ws.OnMessage += delegate(WebSocket sender, string message)
				{
					_resultMsg = "Websocket recv:" + message;
				};
				_ws.Open();
			}
			if (GUILayout.Button("Close WS", _buttonStyle, W, H))
			{
				_testTitle = "Close Websocket";
				if (_ws != null)
					_ws.Close();
			}
			if (GUILayout.Button("Send WS", _buttonStyle, W, H))
			{
				_testTitle = "Send Websocket Message";
				if (_ws != null)
					_ws.Send("hello world!! " + Time.time);
			}
			GUILayout.FlexibleSpace();
		}
		GUILayout.EndHorizontal();

		GUILayout.Space(SIZE(10));

		if (_resultMsg.Length > 203)
			_resultMsg = _resultMsg.Substring(0, 200) + "...";

		GUILayout.Label("---------- " + _testTitle + " Result ------------", _guiStyle);
		GUILayout.Label(_resultMsg, _guiStyle);
	}

#if SEPERATE_HTTP_TEST
	void _DrawNetworkTest()
	{
		GUILayoutOption W = GUILayout.Width(SIZE(200));
		GUILayoutOption H = GUILayout.Height(SIZE(50));

		GUILayout.BeginHorizontal();
		{
			if (GUILayout.Button("[Get] Test1", _buttonStyle, W, H))
			{
				_testTitle = "[Get] Test1";
				_resultMsg = string.Empty;
				_DoRequestGet_BestHTTP();
			}
			if (GUILayout.Button("[Post] Test1", _buttonStyle, W, H))
			{
				_testTitle = "[Post] Test1";
				_resultMsg = string.Empty;
				_DoRequestPost_BestHTTP();
			}

			GUILayout.FlexibleSpace();
		}
		GUILayout.EndHorizontal();

		GUILayout.Space(SIZE(10));

		GUILayout.BeginHorizontal();
		{
			if (GUILayout.Button("[Get] Test2", _buttonStyle, W, H))
			{
				_testTitle = "[Get] Test2";
				_resultMsg = string.Empty;
				_DoRequestGet_DotNet();
			}
			if (GUILayout.Button("[Post] Test2", _buttonStyle, W, H))
			{
				_testTitle = "[Post] Test2";
				_resultMsg = string.Empty;
				_DoRequestPost_DotNet();
			}
			if (GUILayout.Button("AutoRedirect", _buttonStyle, W, H))
				_autoRedirect = !_autoRedirect;
			GUILayout.Label(_autoRedirect ? "true" : "false", _guiStyle);
			GUILayout.FlexibleSpace();
		}
		GUILayout.EndHorizontal();

		GUILayout.Space(SIZE(10));

		GUILayout.BeginHorizontal();
		{
			if (GUILayout.Button("[Get] Test3", _buttonStyle, W, H))
			{
				_testTitle = "[Get] Test3";
				_resultMsg = string.Empty;
				StartCoroutine(_DoRequestGet_WWW());
			}
			if (GUILayout.Button("[Post] Test3", _buttonStyle, W, H))
			{
				_testTitle = "[Post] Test3";
				_resultMsg = string.Empty;
				StartCoroutine(_DoRequestPost_WWW());
			}
			GUILayout.FlexibleSpace();
		}
		GUILayout.EndHorizontal();

		if (_resultMsg.Length > 203)
			_resultMsg = _resultMsg.Substring(0, 200) + "...";

		GUILayout.Label("---------- " + _testTitle + " Result ------------", _guiStyle);
		GUILayout.Label(_resultMsg, _guiStyle);
	}

	IEnumerator StartPing()
	{
		// ping www.google.com

		float timeTaken = 0.0F;
		float maxTime = 2.0F;

		while (true)
		{
			Ping testPing = new Ping("216.58.221.4");

			timeTaken = 0.0F;

			while (!testPing.isDone)
			{

				timeTaken += Time.deltaTime;


				if (timeTaken > maxTime)
				{
					_pingTestResult = string.Empty;
					break;
				}

				yield return null;
			}
			if (timeTaken <= maxTime)
			{
				_pingTestResult = "(ping: " + timeTaken.ToString("f2") + ")";
				yield return new WaitForSeconds(1);
			}
			yield return null;
		}
	}

	void _DoRequestGet_BestHTTP()
	{
		HTTPRequest http = new HTTPRequest(new Uri("http://www.google.com"), false, true, (req, resp) =>
		{
			if (resp == null)
			{
				_resultMsg = "unreachable";
				return;
			}
			else if (200 != resp.StatusCode)
			{
				_resultMsg = "StatusCode:" + resp.StatusCode;
				return;
			}

			_resultMsg = Encoding.UTF8.GetString(resp.Data);
			resp.Dispose();
		});
		http.Send();
	}

	void _DoRequestPost_BestHTTP()
	{
		HTTPRequest http = new HTTPRequest(new Uri(_postUri), false, true, (req, resp) =>
		{
			if (resp == null)
			{
				_resultMsg = "unreachable";
				return;
			}
			else if (200 != resp.StatusCode)
			{
				_resultMsg = "StatusCode:" + resp.StatusCode;
				return;
			}

			_resultMsg = Encoding.UTF8.GetString(resp.Data);
			resp.Dispose();
		});

		http.RawData = Encoding.ASCII.GetBytes(_postText);

		http.MethodType = HTTPMethods.Post;

		http.Send();
	}

	void _DoRequestGet_DotNet()
	{
		HttpWebRequest wReq;
		HttpWebResponse wRes;
		try
		{
			wReq = (HttpWebRequest)WebRequest.Create(new Uri("http://www.google.com"));
			wReq.Method = "GET";
			wReq.AllowAutoRedirect = _autoRedirect;
			wReq.UserAgent = "Mozilla/5.0 (Windows NT 6.1) AppleWebKit/535.2 (KHTML, like Gecko) Chrome/15.0.874.121 Safari/535.2";
			wReq.ContentType = "application/x-www-form-urlencoded";

			using (wRes = (HttpWebResponse)wReq.GetResponse())
			{
				Stream respPostStream = wRes.GetResponseStream();
				StreamReader readerPost = new StreamReader(respPostStream);

				_resultMsg = readerPost.ReadToEnd();
			}
		}
		catch (WebException ex)
		{
			_resultMsg = "Exception:" + ex.ToString();
		}

	}

	void _DoRequestPost_DotNet()
	{
		HttpWebRequest wReq;
		HttpWebResponse wRes;
		try
		{
			wReq = (HttpWebRequest)WebRequest.Create(new Uri(_postUri));
			wReq.Method = "POST";
			wReq.AllowAutoRedirect = true;
			wReq.UserAgent = "Mozilla/5.0 (Windows NT 6.1) AppleWebKit/535.2 (KHTML, like Gecko) Chrome/15.0.874.121 Safari/535.2";
			wReq.ContentType = "application/x-www-form-urlencoded";

			byte[] byteArray = Encoding.UTF8.GetBytes(_postText);
			Stream dataStream = wReq.GetRequestStream();
			dataStream.Write(byteArray, 0, byteArray.Length);
			dataStream.Close();

			using (wRes = (HttpWebResponse)wReq.GetResponse())
			{
				Stream respPostStream = wRes.GetResponseStream();
				StreamReader readerPost = new StreamReader(respPostStream, Encoding.GetEncoding("UTF-8"), true);

				_resultMsg = readerPost.ReadToEnd();
			}
		}
		catch (WebException ex)
		{
			_resultMsg = "Exception:" + ex.ToString();
		}

		
	}

	IEnumerator _DoRequestGet_WWW()
	{
		WWW www = new WWW("http://www.google.com");

		// wait for request to complete
		yield return www;

		// and check for errors
		if (www.error == null)
		{
			_resultMsg = www.text;
		}
		else
		{
			_resultMsg = "WWW Error: " + www.error;
		}
	}

	IEnumerator _DoRequestPost_WWW()
	{
		WWW www = new WWW(_postUri, Encoding.UTF8.GetBytes(_postText));

		// wait for request to complete
		yield return www;

		// and check for errors
		if (www.error == null)
		{
			_resultMsg = www.text;
		}
		else
		{
			_resultMsg = "WWW Error: " + www.error;
		}
	}
#endif
	void _FillRect(Rect rc, Color color, bool space = false)
	{
		GUILayout.Space(0);
		if (Event.current.type == EventType.Repaint)
		{
			Texture2D tex = whiteTexture;
			Rect rect = GUILayoutUtility.GetLastRect();
			GUI.color = color;
			GUI.DrawTexture(new Rect(rc.xMin, rect.yMax + rc.yMin, rc.width, rc.height), tex);
			GUI.color = Color.white;
		}
		if (space)
			GUILayout.Space(rc.yMax);
	}

	static Texture2D _whiteTex;
	public static Texture2D whiteTexture
	{
		get
		{
			if (_whiteTex == null) _whiteTex = _CreateWhiteTex();
			return _whiteTex;
		}
	}

	static Texture2D _CreateWhiteTex()
	{
		Texture2D tex = new Texture2D(1, 1);
		tex.name = "[Generated] White Texture";
		tex.hideFlags = HideFlags.DontSave;
		tex.filterMode = FilterMode.Point;
		tex.SetPixel(0, 0, Color.white);
		tex.Apply();
		return tex;
	}

#else
//	#if !FR_LIVE_MODE
//	bool checkMemoryDetail = false;
//	void OnGUI()
//	{
//		if (DeveloperConfig.checkmemoryProfile == true)
//		{

//			GUILayout.Space(20f);

//			GUILayoutOption w = GUILayout.Width(180);
//			GUILayoutOption h = GUILayout.Height(70);

//			if (GUILayout.Button("checkMemory detail " + ((checkMemoryDetail) ? "On" : "off"), w, h))
//			{
//				checkMemoryDetail = !checkMemoryDetail;
//			}

//			if (GUILayout.Button("Texture MemoryProfile", w, h))
//			{
//				string sb = FrUtil.ProfileResource(typeof(Texture2D), checkMemoryDetail);
//				FrDebug.Log(sb);
//			}

//			if (GUILayout.Button("Mesh MemoryProfile", w, h))
//			{
//				string sb = FrUtil.ProfileResource(typeof(Mesh), checkMemoryDetail);
//				FrDebug.Log(sb);
//			}

//			if (GUILayout.Button("System MemoryProfile", w, h))
//			{
//			   string sb = FrUtil.GetSystemInfo(checkMemoryDetail);
//			   FrDebug.Log(sb);
//			}
//		} 

//	}
//#endif
#endif
}

