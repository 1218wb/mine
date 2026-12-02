using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class NetError
{
	public Protocol.ErrorCode code;
	public string description;
	public string stackInfo;
	public string cmd; // NetError와는 상관없지만 편의상 Response에서 같이 추출함.
	public int _reqNo_; // NetError와는 상관없지만 편의상 Response에서 같이 추출함.
}

public enum ServerErrorHandlingType
{
	Default,
	SoftRetry, // 패킷 재전송을 유도한다. 재접속은 하지 않는다. 
	Quit, // 게임을 종료한다.
	GoToTitle,
}

public enum AccountTypes
{
	Default,
	Dev = 1,
	Guest = 2,
	Facebook = 3,
	Google = 4,
	GameCenter = 5,
}

public enum SvRoomStates
{
	None,
	StartBuffer,
	PredealShow,
	WaitHandAction,
	WinnerShow,
	WaitBuyIn,
}

public enum ShopRecommendType
{
	None,
	Hot,
	Best,
}

public enum CreateAccountOps
{
	None,
	Translation, // 게스트 -> FB 변환
	Overwrite, // 게스트 버림
}

public enum FriendStates
{
	Pending = 0,
	Accepted = 1,
	Declined = 2,
	Blocked = 3,
}

public enum FriendStatesEx
{
	None,
	RequestSent = 1,
	RequestRecv = 2,
	IsFriend = 3,
	WillRemove = 4,
}

public enum FriendOpTypes
{
	Request = 0,
	Accept = 1,
	Decline = 2,
	Cancel = 3,
	Remove = 4,
	AddNow = 5, // 개발자용
	RemoveNow = 6, // 개발자용
}

public enum FriendOpResult
{
	Success = 0,
	Failed,
	YourFriendsLimitReached,
	TheUserFriendsLimitReached,
	YourRequestSendLimitReached,
}

[System.Flags]
public enum RoomDevOptionFlags
{
	IgnoreActionTimeout = 1 << 0,
	FastAI= 1 << 1,
	LetFirstUserLose = 1<<2,
}
