using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Framework.IAP
{
	public class GoogleSkuDetails
	{
		public string productId;
		public string type;
		public string price;
		public long price_amount_micros;
		public string price_currency_code;
		public string title;
		public string description;
	}

	public class GoogleInAppPurchaseData
	{
		public string orderId;
		public string packageName;
		public string productId;
		public long purchaseTime; // unix timestamp
		public int purchaseState; // 항상 1
		public string developerPayload;
		public string purchaseToken;
	}

	public class GoogleDeveloperPayload
	{
		public int purchaseId;
	}

}
