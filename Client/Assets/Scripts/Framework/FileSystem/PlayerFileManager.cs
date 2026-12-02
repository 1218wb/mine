using System.IO;
using System.Text;
using System.Security.Cryptography;

public static class PlayerFileManager
{
	public static void DeleteFile(string fileName)
	{
		string filePath = _BuildPathForAccount(fileName);
		FileManager.DeleteFile(filePath);
	}

	public static void SaveText(string fileName, string text, string encryptKey = null)
	{
		string filePath = _BuildPathForAccount(fileName);

		if (encryptKey == null)
			FileManager.SaveText(filePath, text);
		else
		{
			byte[] bytes = _Encrypt(text, encryptKey);
			FileManager.SaveBytes(filePath, bytes);
		}
	}

	public static string LoadText(string fileNameHint, string decriptKey = null)
	{
		string text = _InternalLoadText(fileNameHint, decriptKey, false);

		// 기존유저를 고려해서 이전 스타일의 hash값으로 구성된 파일이름으로 다시 시도해 본다.
		if (text == null)
		{
			text = _InternalLoadText(fileNameHint, decriptKey, true);
			if (text != null)
			{
				try
				{
					int folderDelim = fileNameHint.IndexOf('/');
					if (folderDelim != -1)
					{
						string folderName = fileNameHint.Substring(0, folderDelim);
						string oldFolder = _BuildPathForAccount(folderName, true);
						string newFolder = _BuildPathForAccount(folderName, false);
						File.Move(oldFolder, newFolder);
					}
					else
					{
						string oldFile = _BuildPathForAccount(fileNameHint, true);
						string newFile = _BuildPathForAccount(fileNameHint, false);
						File.Move(oldFile, newFile);
					}
				}
				catch (System.Exception e) { FrDebug.Log("PlaerFileManager.LoadText() Rename failed: " + e.Message); }
			}
		}
		return text;
	}

	static string _InternalLoadText(string fileNameHint, string decriptKey, bool useOldStyleAccountHash)
	{
		string filePath = _BuildPathForAccount(fileNameHint, useOldStyleAccountHash);
		if (decriptKey == null)
			return FileManager.LoadText(filePath);
		else
		{
			byte[] bytes = FileManager.LoadBytes(filePath);
			if (bytes.IsNullOrEmpty())
				return null;
			try
			{
				string text;
				_Decrypt(out text, bytes, decriptKey);
				return text;
			}
			catch (System.Exception)
			{
				FileManager.DeleteFile(filePath);
				FrDebug.Error("Delete File cause Failed to Decrypt:" + fileNameHint);
				return null;
			}
		}
	}

	//public static void SaveBytes(string fileName, byte[] bytes)
	//{
	//	string filePath = _BuildPathForAccount(fileName);
	//	FileManager.SaveBytes(filePath, bytes);
	//}

	//public static byte[] LoadBytes(string fileName)
	//{
	//	string filePath = _BuildPathForAccount(fileName);
	//	return FileManager.LoadBytes(filePath);
	//}

	static string _BuildPathForAccount(string fileName, bool useOldStyleAccountHash = false)
	{
		if(useOldStyleAccountHash)
			return string.Format("{0}/SOH_{1}_{2}", FrApplication.safeDataPath, FrontInfo.oldStyleAccountHash, fileName);
		else
			return string.Format("{0}/SOH_{1}_{2}", FrApplication.safeDataPath, FrontInfo.accountHash, fileName);
	}

	static byte[] _Encrypt(string text, string password)
	{
		byte[] bytes = UTF8Encoding.UTF8.GetBytes(text);
		byte[] encBytes = _Encrypt(bytes, password);
		return encBytes;
	}

	static byte[] _salt = new byte[] { 1, 1, 1, 1, 2, 2, 2, 2 };

	static byte[] _Encrypt(byte[] bytes, string password)
	{
		//byte[] keyArray = UTF8Encoding.UTF8.GetBytes(password);
		//byte[] salt = Encoding.ASCII.GetBytes(password.Length.ToString());
		Rfc2898DeriveBytes secretKey = new Rfc2898DeriveBytes(password, _salt);
		RijndaelManaged cipher = new RijndaelManaged();
		ICryptoTransform encryptor = cipher.CreateEncryptor(secretKey.GetBytes(32), secretKey.GetBytes(16));

		byte[] resultArray = encryptor.TransformFinalBlock(bytes, 0, bytes.Length);
		return resultArray;
	}

	static void _Decrypt(out string resultText, byte[] srcBytes, string password)
	{
		byte[] decryptedBytes;
		_Decrypt(out decryptedBytes, srcBytes, password);
		resultText = UTF8Encoding.UTF8.GetString(decryptedBytes);
	}

	static void _Decrypt(out byte[] resultBytes, byte[] srcBytes, string password)
	{
		//byte[] keyArray = UTF8Encoding.UTF8.GetBytes(password);
		//byte[] salt = Encoding.ASCII.GetBytes(password.Length.ToString());
		Rfc2898DeriveBytes secretKey = new Rfc2898DeriveBytes(password, _salt);
		RijndaelManaged cipher = new RijndaelManaged();
		ICryptoTransform decryptor = cipher.CreateDecryptor(secretKey.GetBytes(32), secretKey.GetBytes(16));
		resultBytes = decryptor.TransformFinalBlock(srcBytes, 0, srcBytes.Length);
	}



}