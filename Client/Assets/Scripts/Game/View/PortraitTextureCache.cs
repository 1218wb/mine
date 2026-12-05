using Facebook.Unity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.View
{
	//public enum PortraitSizeType
	//{
	//	Small,
	//	Big,
	//}

	public class PortraitTextureCache
	{
		static PortraitTextureCache _instance;

		public static PortraitTextureCache Instance
		{
			get
			{
				if(_instance == null)
				{
					_instance = new PortraitTextureCache();
				}
				return _instance;
			}
		}

		Dictionary<long, Texture2D> _smallImageDic = new Dictionary<long, Texture2D>();
		Dictionary<long, Texture2D> _bigImageDic = new Dictionary<long, Texture2D>();

		public delegate void OnPortraitLoadCb(long portraitNoOrFbUserId, Texture2D tex, bool bigSize);

		public OnPortraitLoadCb OnPortraitLoad = delegate(long portraitNoOrFbUserId, Texture2D tex, bool bigSize) {};

		Texture2D _defaultPortrait;

		class Request
		{
			public bool BigSize;
			public long FbUserId;
			public enum States
			{
				None,
				Sent,
				Error,
				Succsss,
			}
			public States State;
			public ResponseCallback Callback;
			public bool Canceled; // UnRegPortrait()로 취소됨. 늦게 온 응답은 캐시에 넣지 않고 버린다.
		}

		// FB에서 내려받아 이 캐시가 만든(소유한) 텍스처. 해제할 때 Destroy해야 메모리가 반환된다.
		// (Resources 텍스처, 기본 초상화, RegPortrait()로 외부에서 넘겨받은 텍스처는 Destroy하지 않는다)
		HashSet<Texture2D> _ownedTextures = new HashSet<Texture2D>();
		List<Request> _requests = new List<Request>();
		delegate void ResponseCallback(Request req, IGraphResult graphResult);

		public PortraitTextureCache()
		{
			_defaultPortrait = FrResources.Instance.Load("Images/Common/Avartar_Default", typeof(Texture2D)) as Texture2D;
		}

		public void OnUpdate()
		{
			int count = 0;
			for(int i=0; i<_requests.Count && count < 10; i++,count++)
			{
				var req = _requests[i];
				if (req.State == Request.States.None)
				{
					req.State = Request.States.Sent;
					
					int picSize = req.BigSize ? 170 : 64;

					FB.API($"/{req.FbUserId}/picture?width={picSize}&height={picSize}", HttpMethod.GET, (result) =>
					{
						responseCallback(req, result);
					});
				}
			}

			for (int i = _requests.Count-1; i >=0; --i)
			{
				var req = _requests[i];
				if (req.State == Request.States.Error || req.State == Request.States.Succsss)
				{
					_requests.RemoveAt(i);
				}
			}
		}

		public void RegPortrait(long portraitEx, Texture2D tex, bool bigSize)
		{
			for (int i = _requests.Count - 1; i >= 0; i--)
				if (_requests[i].FbUserId == portraitEx)
					_requests.RemoveAt(i);

			if (bigSize)
				_bigImageDic[portraitEx] = tex;
			else
				_smallImageDic[portraitEx] = tex;
		}

		public void UnRegPortrait(long portraitEx)
		{
			// 진행 중인 요청은 취소 표시 후 목록에서 뺀다(늦게 온 응답이 다시 캐시에 들어가 누수되지 않도록).
			for (int i = _requests.Count - 1; i >= 0; i--)
			{
				if (_requests[i].FbUserId == portraitEx)
				{
					_requests[i].Canceled = true;
					_requests.RemoveAt(i);
				}
			}

			Texture2D smallTex, bigTex;
			_smallImageDic.TryGetValue(portraitEx, out smallTex);
			_bigImageDic.TryGetValue(portraitEx, out bigTex);
			_smallImageDic.Remove(portraitEx);
			_bigImageDic.Remove(portraitEx);

			bool releaseSmall = smallTex != null && _ownedTextures.Contains(smallTex);
			bool releaseBig = bigTex != null && bigTex != smallTex && _ownedTextures.Contains(bigTex);
			if (!releaseSmall && !releaseBig)
				return;

			// 같은 초상화를 쓰는 다른 UI(랭킹 등)가 파괴된 텍스처를 들고 있지 않도록 기본 초상화로 바꾸라고 알린다.
			// 해당 UI는 다음 갱신 때 LoadPortraitAsync()로 다시 요청한다.
			if (releaseSmall)
				OnPortraitLoad(portraitEx, _defaultPortrait, false);
			if (releaseBig)
				OnPortraitLoad(portraitEx, _defaultPortrait, true);

			if (releaseSmall)
				destroyOwnedTexture(smallTex);
			if (releaseBig)
				destroyOwnedTexture(bigTex);
		}

		void destroyOwnedTexture(Texture2D tex)
		{
			if (tex == null || !_ownedTextures.Remove(tex))
				return;
			UnityEngine.Object.Destroy(tex);
		}

		// 캐시에 텍스처를 넣는다. 같은 키에 이미 다른 텍스처가 있으면(중복 응답 등) 기존 것을 유지하고 새 것은 버린다.
		// (기존 텍스처는 이미 UI에 넘겨졌을 수 있으므로 파괴하지 않는다)
		Texture2D putToCache(Dictionary<long, Texture2D> dic, long key, Texture2D tex, bool owned)
		{
			Texture2D existing;
			if (dic.TryGetValue(key, out existing) && existing != null && existing != _defaultPortrait)
			{
				if (owned && existing != tex)
					UnityEngine.Object.Destroy(tex);
				return existing;
			}
			dic[key] = tex;
			if (owned)
				_ownedTextures.Add(tex);
			return tex;
		}

		public Texture2D LoadPortraitAsync(long portraitEx, bool bigSize)
		{
			Texture2D tex;
			if (bigSize && _bigImageDic.TryGetValue(portraitEx, out tex))
				return tex;
			if (!bigSize && _smallImageDic.TryGetValue(portraitEx, out tex))
				return tex;

			if (portraitEx < GameConst.CustomPortraitMaxId)
			{
				tex = FrResources.Instance.Load(ResourcesPath.GetPortraitPath((int)portraitEx), typeof(Texture2D)) as Texture2D;
				// 한쪽 크기만 캐시된 상태에서 다른 크기를 요청하면 Add가 중복 키 예외를 내므로 인덱서로 넣는다.
				_smallImageDic[portraitEx] = tex;
				_bigImageDic[portraitEx] = tex;
				return tex;
			}
			else
			{
				if (_requests.Find(r => r.FbUserId == portraitEx && r.BigSize == bigSize) != null)
					return _defaultPortrait;

				_requests.Add(new Request() { FbUserId = portraitEx, BigSize = bigSize, Callback = responseCallback });

				return _defaultPortrait;
			}
		}

		void responseCallback(Request req, IGraphResult graphResult)
		{
			bool succeeded = string.IsNullOrEmpty(graphResult.Error) && graphResult.Texture != null;

			// UnRegPortrait()로 취소된 요청의 늦은 응답: 아무도 받지 않은 텍스처이므로 바로 파괴하고 캐시에 넣지 않는다.
			if (req.Canceled)
			{
				req.State = succeeded ? Request.States.Succsss : Request.States.Error;
				if (succeeded)
					UnityEngine.Object.Destroy(graphResult.Texture);
				return;
			}

			var dic = req.BigSize ? _bigImageDic : _smallImageDic;
			if (succeeded)
			{
				graphResult.Texture.mipMapBias = -1;
				req.State = Request.States.Succsss;
				// 같은 키가 이미 있으면(RegPortrait 등으로 먼저 들어온 경우) Add가 예외를 내므로 putToCache로 넣는다.
				Texture2D cached = putToCache(dic, req.FbUserId, graphResult.Texture, true);
				OnPortraitLoad(req.FbUserId, cached, req.BigSize);
			}
			else
			{
				req.State = Request.States.Error;
				if (!dic.ContainsKey(req.FbUserId))
					dic[req.FbUserId] = _defaultPortrait;
			}
		}




	}
}
