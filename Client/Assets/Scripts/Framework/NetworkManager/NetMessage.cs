using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum NetResult { Default, Handled };

public delegate NetResult NetErrorCallback(Protocol.Sync.Error error);

public interface INetMessage
{
	Google.Protobuf.IMessage ProtoMsg { get; }
	bool SupressWaitingCursor { get; }
	bool NoResponse { get; }
	NetResult HandleGlobalError(Protocol.Sync.Error msg);
}

public class NetMessage<T> : INetMessage where T : Google.Protobuf.IMessage, new()
{
	public T msg { get { return _msg; } }

	protected T _msg;

	public NetMessage()
	{
		_msg = new T();
	}

	public NetMessage(T msg)
	{
		_msg = msg;
	}

	/// <summary>
	/// Waiting커서를 감출것인지를 지정.
	/// </summary>
	public bool SupressWaitingCursor { get; protected set; }

	/// <summary>
	/// 응답이 없는 패킷임을 지정.
	/// </summary>
	public bool NoResponse { get; protected set; }

	public NetErrorCallback ErrorCallback { get; set; }

	///<summary>
	/// 전역 에러 처리.
	/// 만약 특정 에러에 대한 처리를 이곳에서 한 경우, 추가 처리가 없도록 NetResult.Handled를 리턴해야 한다.
	/// 기본 동작은 모든 에러코드에 대해 로컬라이즈 시도 후 메시지 또는 에러 코드를 출력하는 것이다.
	///</summary>
	protected virtual NetResult OnError(Protocol.Sync.Error msg)
	{
		if (msg.ErrorCode != Protocol.ErrorCode.None)
		{
			NetUtil.ShowNetErrorMsgBox((int)msg.ErrorCode, msg.ErrorDesc, msg.StackInfo);
			return NetResult.Handled;
		}

		if (ErrorCallback != null)
		{
			return ErrorCallback(msg);
		}

		return NetResult.Default;
	}

	/// <summary>
	/// Send에 대한 콜백호출 직전 처리해야 할 일들. 
	/// 만약 특정 에러에 대한 처리를 이곳에서 한 경우, 추가 처리가 없도록 false를 리턴해야 한다.
	/// </summary>
	protected virtual bool OnResp()
	{
		return true;
	}

	/// <summary>
	/// Send()를 offlilneMode로 호출하는 경우, 이곳에서 서버처리를 흉내낼 수 있다.
	/// </summary>
	protected virtual void HandleOfflineRequest()
	{
	}

	// NetworkManager에서 사용
	public NetResult HandleGlobalError(Protocol.Sync.Error msg)
	{
		return OnError(msg);
	}

	// NetworkManager에서 사용
	public virtual void Send(CallbackType callback, NetErrorCallback errorCallback = null, bool onlineMode = true)
	{
		if (!onlineMode)
		{
			_OfflineSendingLog();

			HandleOfflineRequest();

			_OfflineRecvingLog();

			if (OnResp() &&
				callback != null)
			{
				callback();
			}
			return;
		}

		ErrorCallback = errorCallback;

		NetworkManager.Instance.SendNetMsg(this, () =>
		{
			if (OnResp() &&
				callback != null)
			{
				callback();
			}
		});
	}

	// NetworkManager에서 사용
	public Google.Protobuf.IMessage ProtoMsg { get { return msg; } }



	void _OfflineSendingLog()
	{
#if UNITY_EDITOR // APK에서 Google.Protobuf.JsonFormatter Reflection에러나므로 임시 제외
		string bodyJson = FrUtil.ProtoMsgToJson(_msg);
		FrDebug.Log(LogTags.Net, string.Format(" << OFFLINE!! {0} {1}", typeof(T).Name, bodyJson), LogColorTag.Cyan);
		NetMsgRecordStorage.Instance.AddRecord(true, 0, string.Format("OFFLINE!! {0}", typeof(T).Name), bodyJson);
#endif
	}

	void _OfflineRecvingLog()
	{
#if UNITY_EDITOR // APK에서 Google.Protobuf.JsonFormatter Reflection에러나므로 임시 제외
		string bodyJson = FrUtil.ProtoMsgToJson(_msg);
		FrDebug.Log(LogTags.Net, string.Format(" >> OFFLINE!! {0} {1}", typeof(T).Name, bodyJson), LogColorTag.Yellow);
		NetMsgRecordStorage.Instance.AddRecord(false, 0, string.Format("OFFLINE!! {0}", typeof(T).Name), bodyJson);
#endif
	}
}
