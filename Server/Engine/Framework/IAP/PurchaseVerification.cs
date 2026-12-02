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
					_credential_GP = new ServiceAccountCredential(new ServiceAccountCredential.Initializer(cr.client_email)
					{
						Scopes = new[] {
							AnalyticsService.Scope.AnalyticsManageUsersReadonly,
							AnalyticsService.Scope.AnalyticsReadonly
						}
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
				if (pp.DeveloperPayload != request.i_Receipt.developerPayload)
				{
					request.ErrorNo = 4004;//PurchaseVerificationFailed
					return;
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
