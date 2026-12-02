using Google.Apis.AndroidPublisher.v3;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Newtonsoft.Json;
using System;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Web.Script.Serialization;

#if NOT_USE
namespace Engine.Framework.Utils
{
	public class GoogleJsonWebToken
	{
		//private static ILogger Log = LogManager.GetCurrentClassLogger();
		public const string SCOPE_AUTH_ANDROIDPUBLISHER = "https://www.googleapis.com/auth/androidpublisher";

		public static dynamic GetAccessToken(string clientIdEMail, string keyFilePath, string szScope)
		{
			// certificate
			var certificate = new X509Certificate2(keyFilePath, "notasecret");



			// header
			var header = new { alg = "RS256", typ = "JWT" };



			// claimset
			var times = GetExpiryAndIssueDate();
			var claimset = new
			{
				iss = clientIdEMail,
				scope = szScope,
				aud = "https://accounts.google.com/o/oauth2/token",
				iat = times[0],
				exp = times[1],
			};

			JavaScriptSerializer ser = new JavaScriptSerializer();



			// encoded header
			var headerSerialized = ser.Serialize(header);
			var headerBytes = Encoding.UTF8.GetBytes(headerSerialized);
			var headerEncoded = Base64UrlEncode(headerBytes);



			// encoded claimset
			var claimsetSerialized = ser.Serialize(claimset);
			//Log.DebugFormat("claimset[{0}]", claimsetSerialized);
			Logger.Instance.WriteInfo($"claimset[{claimsetSerialized}]");

			var claimsetBytes = Encoding.UTF8.GetBytes(claimsetSerialized);
			var claimsetEncoded = Base64UrlEncode(claimsetBytes);

			// input
			var input = headerEncoded + "." + claimsetEncoded;
			var inputBytes = Encoding.UTF8.GetBytes(input);

			// signiture
			var rsa = certificate.PrivateKey as RSACryptoServiceProvider;
			var cspParam = new CspParameters
			{
				KeyContainerName = rsa.CspKeyContainerInfo.KeyContainerName,
				KeyNumber = rsa.CspKeyContainerInfo.KeyNumber == KeyNumber.Exchange ? 1 : 2
			};
			var aescsp = new RSACryptoServiceProvider(cspParam) { PersistKeyInCsp = false };
			var signatureBytes = aescsp.SignData(inputBytes, "SHA256");
			var signatureEncoded = Base64UrlEncode(signatureBytes);



			// jwt
			var jwt = headerEncoded + "." + claimsetEncoded + "." + signatureEncoded;
			//Log.DebugFormat("jwt[{0}]", jwt);
			Logger.Instance.WriteInfo($"jwt[{jwt}]");

			var client = new WebClient();
			client.Encoding = Encoding.UTF8;
			var uri = "https://accounts.google.com/o/oauth2/token";
			var content = new NameValueCollection();

			content["assertion"] = jwt;
			content["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer";

			string response = Encoding.UTF8.GetString(client.UploadValues(uri, "POST", content));

			//Log.DebugFormat("response[{0}]", response);
			Logger.Instance.WriteInfo($"response[{response}]");

			var result = ser.Deserialize<dynamic>(response);

			return result;
		}



		private static string Base64UrlEncode(byte[] input)
		{
			var output = Convert.ToBase64String(input);
			output = output.Split('=')[0]; // Remove any trailing '='s
			output = output.Replace('+', '-'); // 62nd char of encoding
			output = output.Replace('/', '_'); // 63rd char of encoding
			return output;
		}



		private static int[] GetExpiryAndIssueDate()
		{
			var utc0 = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
			var issueTime = DateTime.UtcNow;

			var iat = (int)issueTime.Subtract(utc0).TotalSeconds;
			var exp = (int)issueTime.AddMinutes(55).Subtract(utc0).TotalSeconds;

			return new[] { iat, exp };
		}

		public static bool RequestVerifyFromGoogleStore(string productId, string token)
		{
			try
			{
				string currentPath = System.IO.Directory.GetCurrentDirectory();
				//Log.DebugFormat("currentPath[{0}]", currentPath);
				Logger.Instance.WriteInfo($"currentPath[{currentPath}]");

				string packageName = "com.iufactory.iuworld";

				//var auth = GoogleJsonWebToken.GetAccessToken("iu-server@iu-world-12474324.iam.gserviceaccount.com", @"../resources/iu-world-12474324-e6fb87483ccc.p12", GoogleJsonWebToken.SCOPE_AUTH_ANDROIDPUBLISHER);
				var auth = GoogleJsonWebToken.GetAccessToken("test-585@golden-poker-global.iam.gserviceaccount.com", @"../resources/golden-poker-global-7ffea30667d5.p12", GoogleJsonWebToken.SCOPE_AUTH_ANDROIDPUBLISHER);

				string URL = "https://www.googleapis.com/androidpublisher/v3/applications/" + packageName + "/purchases/products/" + productId+ "/tokens/" + token + "?access_token=" + auth["access_token"];

				HttpWebRequest req = (HttpWebRequest)WebRequest.Create(URL);
				req.Method = "GET";
				req.Accept = "application/json";
				WebResponse res = req.GetResponse();
				StreamReader reader = new StreamReader(res.GetResponseStream(), Encoding.UTF8);
				string result = reader.ReadToEnd();

				Debug.WriteLine(result);

				// 검증 및 처리...


				return true;
			}
			catch (Exception e)
			{
				//Log.DebugFormat("Exception[{0}]", e.ToString());
				Debug.WriteLine(e.ToString());
				Logger.Instance.WriteInfo($"Exception[{e.ToString()}]");

				return false;
			}
		}

		public static string PackageName = "com.iufactory.iuworld";

		// 구매 검증
		// https://stackoverflow.com/questions/12427479/am-i-getting-the-steps-right-for-verifying-a-users-android-in-app-subscription/41454381#41454381

		public static void test(string productId, string purchaseToken)
		{
			String serviceAccountEmail = "iu-server@iu-world-12474324.iam.gserviceaccount.com";

			var certificate = new X509Certificate2(@"../resources/iu-world-12474324-e6fb87483ccc.p12", "notasecret", X509KeyStorageFlags.Exportable);

			ServiceAccountCredential credential = new ServiceAccountCredential(
			   new ServiceAccountCredential.Initializer(serviceAccountEmail)
			   {
				   Scopes = new[] { "https://www.googleapis.com/auth/androidpublisher" }
			   }.FromCertificate(certificate));


			var service = new AndroidPublisherService(
		   new BaseClientService.Initializer()
		   {
			   HttpClientInitializer = credential,
			   ApplicationName = "GooglePlay API Sample",
		   });
			// try catch this function because if you input wrong params ( wrong token) google will return error.
			//var request = service.Inappproducts.List("com.iufactory.iuworld");
			//var purchaseState = request.Execute();
			//Console.WriteLine(JsonConvert.SerializeObject(purchaseState));

			try
			{
				Google.Apis.AndroidPublisher.v3.Data.ProductPurchase pp = service.Purchases.Products.Get(PackageName, productId, purchaseToken).Execute();

				Console.WriteLine(JsonConvert.SerializeObject(pp));
			}
			catch(Google.GoogleApiException e)
			{
				Console.WriteLine(e.Message);
			}
			catch(Exception e)
			{
				Console.WriteLine(e.Message);
				///Google.Apis.Requests.RequestError RequestError
			}
			//Google.Apis.AndroidPublisher.v3.Data.SubscriptionPurchase sp = service.Purchases.Subscriptions.Get(PackageName, productId, purchaseToken).Execute();
			//Console.WriteLine(JsonConvert.SerializeObject(sp));
		}
	}
}
#endif