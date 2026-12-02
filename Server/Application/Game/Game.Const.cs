using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game
{
	public static class Const
	{
		public static readonly RemoteConfig RemoteConfig = new RemoteConfig() { HeartbitSecs = 60, KeepAliveSecs = 5 };

		public enum AccountTypes
		{
			Default,
			Dev = 1,
			Guest = 2,
			Facebook = 3,
			Google = 4,
		}

		public static string[] AccountIdPrefixes { get; } = { "TE_", "DV_", "GE_", "FB_", "GO_" };

		public enum CreateAccountOps
		{
			None,
			Translation,
			Overwrite,
		}

		public enum FriendStates
		{
			Pending = 0,
			Accepted = 1,
			Declined = 2,
			WillRemove = 3, // 해제,추가 반복의 어뷰징 또는 스팸성 반복 추가를 방지하기 위한 1일 유예기간용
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

		public enum LangType
		{
			ENG = 0, // 영어
			KOR = 1, // 한국어
			JPN = 2, // 일본어
			SCN = 3, // 간체
			TCN = 4, // 번체
			SPA = 5, // 스페인어
			GER = 6, // 독일어
			FRE = 7, // 프랑스어
			RUS = 8, // 러시아어
			POR = 9, // 포르투칼어
			VIE = 10, // 베트남어
			THA = 11, // 태국어
			ARA = 12, // 아랍어
			INVALID = -1
		}

		public static readonly string[] LangCode = {
			"en", // 영
			"ko", // 한
			"jp", // 일
			"sc", // 간체
			"tc", // 번체
			"es", // 스페인
			"ge", // 독일
			"fr", // 프
			"ru", // 러
			"pt", // 포르투갈
			"vn", // 베트남
			"th", // 태국
			"ar", // 아랍어
		};
		public static readonly string[] LangCode_UpperCase = {
			"EN", // 영
			"KO", // 한
			"JP", // 일
			"SC", // 간체
			"TC", // 번체
			"ES", // 스페인
			"GE", // 독일
			"FR", // 프
			"RU", // 러
			"PT", // 포르투갈
			"VN", // 베트남
			"TH", // 태국
			"AR", // 아랍어
		};
	}
}
