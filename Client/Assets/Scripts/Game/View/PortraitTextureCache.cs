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
		}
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
			Texture2D tex;
			if (_smallImageDic.TryGetValue(portraitEx, out tex))
				_smallImageDic.Remove(portraitEx);
			if (_bigImageDic.TryGetValue(portraitEx, out tex))
				_bigImageDic.Remove(portraitEx);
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
				_smallImageDic.Add(portraitEx, tex);
				_bigImageDic.Add(portraitEx, tex);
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
			if (string.IsNullOrEmpty(graphResult.Error) && graphResult.Texture != null)
			{
				graphResult.Texture.mipMapBias = -1;
				req.State = Request.States.Succsss;
				if (req.BigSize)
					_bigImageDic.Add(req.FbUserId, graphResult.Texture);
				else
					_smallImageDic.Add(req.FbUserId, graphResult.Texture);
				OnPortraitLoad(req.FbUserId, graphResult.Texture, req.BigSize);
			}
			else
			{
				req.State = Request.States.Error;
				if (req.BigSize)
					_bigImageDic.Add(req.FbUserId, _defaultPortrait);
				else
					_smallImageDic.Add(req.FbUserId, _defaultPortrait);
			}
		}




	}
}
