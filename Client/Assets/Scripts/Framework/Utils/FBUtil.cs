using Facebook.Unity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

public static class FBUtil
{
	static public void LogIn(FacebookDelegate<ILoginResult> callback)
	{
		FB.LogInWithReadPermissions(new List<string>() { "public_profile", /*"email",*/ "user_friends" }, callback);
	}
}
