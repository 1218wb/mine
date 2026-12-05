using Google.Apis.Analytics.v3;
using Google.Apis.AndroidPublisher.v3;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.Framework.IAP
{

	public class PurchaseVerification
	{
		public static PurchaseVerification Instance = new PurchaseVerification();

		public class Request
		{
			public GoogleInAppPurchaseData i_Receipt;
			public bool i_IsSampleData;
			public string i_AppId;
			public int i_ExpectedPurchaseId; // BeginPurchase에서 발급한 구매ID. developerPayload의 purchaseId와 같아야 한다. 0이면 검사 생략.
			//public string ProductId;
			//public string PurchaseToken;
			//public string DevPayload;

			public int ErrorNo;
			public string ExceptionDesc;

			public Engine.Framework.Callback Callback { get; protected set; }

			public virtual void DoRequest(Engine.Framework.Callback callback)
			{
				this.Callback = callback;
				PurchaseVerification.Instance.DoRequest(this);
			}
		}

		public class Layer : Framework.Layer
		{
		}

		private bool isOpen = false;

		private Thread thread;

		private BlockingCollection<PurchaseVerification.Request> requests = new BlockingCollection<PurchaseVerification.Request>();
		private ConcurrentQueue<PurchaseVerification.Request> responses = new ConcurrentQueue<PurchaseVerification.Request>();

		public void DoRequest(PurchaseVerification.Request request)
		{
			requests.Add(request);
		}

		public void Run()
		{
			if (isOpen == true) return;



			isOpen = true;

			thread = new Thread(() =>
			{
				try
				{
					runThread();
				}
				catch (Exception e)
				{
					Console.WriteLine(e);
				}
			});
			thread.Name = "PurchaseVerification";
			thread.Start();
		}

		public void Close()
		{
			isOpen = false;

			thread.Join();
		}

		virtual protected bool IsOk()
		{
			return isOpen;
		}

		void runThread()
		{
			var task = new Engine.Framework.Task(Singleton<PurchaseVerification.Layer>.Instance);
			task.UID = 0;
			while (IsOk())
			{
				Request request = null;

				while (requests.TryTake(out request, 500))
				{
					try
					{
						verifyPurchase(request);
					}
					catch (Exception e)
					{
						Debug.WriteLine(e.Message);
						request.ErrorNo = 4004;//PurchaseVerificationFailed
						request.ExceptionDesc = e.Message;
					}
					finally
					{
						task.PostMessage(request.Callback);
					}
				}
			}
		}

		class ApisClientInfo
		{
			public string ServiceAccountEmail;
			public string CertificationFilePath;
			public string PackageName;
		}

		ApisClientInfo uiWorld = new ApisClientInfo()
		{
			PackageName = "com.iufactory.iuworld",
			CertificationFilePath = "../resources/iu-world-12474324-e6fb87483ccc.p12",
			ServiceAccountEmail = "iu-server@iu-world-12474324.iam.gserviceaccount.com"
		};
		ApisClientInfo goldenPoker = new ApisClientInfo()
		{
			PackageName = "com.redpingames.goldenpoker",
			CertificationFilePath = "../resources/golden-poker-redpin-1c9e8b53f937.json",
			ServiceAccountEmail = ""
		};

		class PersonalServiceAccountCred
		{
			public string private_key;
			public string client_email;
		}

		/// <summary>
		/// developerPayload 문자열에서 purchaseId를 찾는다. 형식을 알 수 없으면 null.
		/// 지원: {"purchaseId":N} 그대로인 경우, {"developerPayload":"..."}로 한 번 감싼 경우(값이 JSON 또는 base64 JSON).
		/// </summary>
		static int? TryExtractPurchaseId(string payload, int depth = 0)
		{
			if (string.IsNullOrEmpty(payload) || depth > 2)
				return null;
			try
			{
				var token = Newtonsoft.Json.Linq.JToken.Parse(payload);
				if (token is Newtonsoft.Json.Linq.JObject obj)
				{
					var idToken = obj["purchaseId"];
					if (idToken != null && idToken.Type == Newtonsoft.Json.Linq.JTokenType.Integer)
						return (int)idToken;
					var inner = obj["developerPayload"];
					if (inner != null && inner.Type == Newtonsoft.Json.Linq.JTokenType.String)
					{
						string innerS = (string)inner;
						int? r = TryExtractPurchaseId(innerS, depth + 1);
						if (r.HasValue)
							return r;
						try
						{
							string decoded = Encoding.UTF8.GetString(Convert.FromBase64String(innerS));
							return TryExtractPurchaseId(decoded, depth + 1);
						}
						catch (Exception) { }
					}
				}
			}
			catch (Exception) { }
			return null;
		}

		ServiceAccountCredential _credential_IU = null;
		ServiceAccountCredential _credential_GP = null;

		void verifyPurchase(Request request)
		{
			request.ErrorNo = 4004;//PurchaseVerificationFailed

			bool isIuWOrld = request.i_AppId.Contains("iuworld");
			ApisClientInfo clientInfo = isIuWOrld ? uiWorld : goldenPoker;

			ServiceAccountCredential curCredential = null;

			if (isIuWOrld)
			{
				if (_credential_IU == null)
				{
					var certificate = new X509Certificate2(clientInfo.CertificationFilePath, "notasecret", X509KeyStorageFlags.Exportable);
					_credential_IU = new ServiceAccountCredential(new ServiceAccountCredential.Initializer(clientInfo.ServiceAccountEmail)
					{
						Scopes = new[] { "https://www.googleapis.com/auth/androidpublisher" }
					}.FromCertificate(certificate));
				}
				curCredential = _credential_IU;
			}
			else
			{
				if (_credential_GP == null)
				{
					var json = File.ReadAllText(clientInfo.CertificationFilePath);
					var cr = JsonConvert.DeserializeObject<PersonalServiceAccountCred>(json); // "personal" service account credential

					// Create an explicit ServiceAccountCredential credential
					// 기존: Analytics 읽기 scope로 발급해 AndroidPublisher API 호출이 권한 부족으로 실패했다(검증 전부 실패).
					_credential_GP = new ServiceAccountCredential(new ServiceAccountCredential.Initializer(cr.client_email)
					{
						Scopes = new[] { AndroidPublisherService.Scope.Androidpublisher }
					}.FromPrivateKey(cr.private_key));
				}
				curCredential = _credential_GP;
			}

			var service = new AndroidPublisherService(
				new BaseClientService.Initializer()
				{
					HttpClientInitializer = curCredential,
					ApplicationName = "Holdem Server",
				});

			//참고: 다음처럼 목록도 얻을 수 있음.
			//var request = service.Inappproducts.List("com.iufactory.iuworld");
			//var purchaseState = request.Execute();
			//Console.WriteLine(JsonConvert.SerializeObject(purchaseState));

			Google.Apis.AndroidPublisher.v3.Data.ProductPurchase pp = service.Purchases.Products.Get(clientInfo.PackageName, request.i_Receipt.productId, request.i_Receipt.purchaseToken).Execute();
			if (pp.OrderId != request.i_Receipt.orderId)
			{
				request.ErrorNo = 4004;//PurchaseVerificationFailed
				return;
			}

			if (!request.i_IsSampleData)
			{
				// 구매 상태: 0 구매 완료, 1 취소, 2 보류. 완료가 아니면 지급하지 않는다.
				if (pp.PurchaseState != 0)
				{
					request.ErrorNo = 4004;//PurchaseVerificationFailed
					return;
				}

				if (pp.DeveloperPayload != request.i_Receipt.developerPayload)
				{
					request.ErrorNo = 4004;//PurchaseVerificationFailed
					return;
				}

				// developerPayload에서 purchaseId를 찾을 수 있으면 이번 구매ID와 같아야 한다.
				// (이전 구매의 영수증을 새 구매ID에 재사용하는 것 방지)
				// [임시] payload 형식이 클라 결제 라이브러리에 따라 다를 수 있어(Unity IAP가 감싸는 경우, 최신 라이브러리는 비어 있음)
				//        purchaseId를 찾지 못하면 이 검사는 생략한다. 재사용 방지는 EndPurchaseQuery의 token 중복 검사가 담당.
				if (request.i_ExpectedPurchaseId != 0)
				{
					int? payloadPurchaseId = TryExtractPurchaseId(pp.DeveloperPayload);
					if (payloadPurchaseId.HasValue && payloadPurchaseId.Value != request.i_ExpectedPurchaseId)
					{
						request.ErrorNo = 4004;//PurchaseVerificationFailed
						return;
					}
				}

				// 이미 소비된 상품.
				if (pp.ConsumptionState == 1)
				{
					request.ErrorNo = 4004;//PurchaseVerificationFailed
					return;
				}
			}

			//Console.WriteLine(JsonConvert.SerializeObject(pp));

			request.ErrorNo = 0;
		}
	}
}
