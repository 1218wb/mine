using UnityEngine;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using System;

public static class CryptUtil
{
	public static string Encrypt(string toEncrypt, string key)
	{
		byte[] toEncryptArray = UTF8Encoding.UTF8.GetBytes(toEncrypt);
		byte[] resultArray = Encrypt(toEncryptArray, key);
		return Convert.ToBase64String(resultArray, 0, resultArray.Length);
	}

	public static byte[] Encrypt(byte[] toEncryptArray, string key)
	{
		byte[] keyArray = UTF8Encoding.UTF8.GetBytes(key);
		RijndaelManaged rDel = new RijndaelManaged();
		rDel.Key = keyArray;
		rDel.Mode = CipherMode.ECB;
		rDel.Padding = PaddingMode.PKCS7;
		ICryptoTransform cTransform = rDel.CreateEncryptor();
		byte[] resultArray = cTransform.TransformFinalBlock(toEncryptArray, 0, toEncryptArray.Length);
		return resultArray;
	}

	public static string Decrypt(string toDecrypt, string key)
	{
		byte[] keyArray = UTF8Encoding.UTF8.GetBytes(key);
		byte[] toEncryptArray = Convert.FromBase64String(toDecrypt);
		RijndaelManaged rDel = new RijndaelManaged();
		rDel.Key = keyArray;
		rDel.Mode = CipherMode.ECB;
		rDel.Padding = PaddingMode.PKCS7;
		ICryptoTransform cTransform = rDel.CreateDecryptor();
		byte[] resultArray = cTransform.TransformFinalBlock(toEncryptArray, 0, toEncryptArray.Length);
		return UTF8Encoding.UTF8.GetString(resultArray);
	}

	public static string GetMD5Hash(this string input)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(input);
		return GetMD5Hash(bytes);
	}

	public static string GetMD5Hash(this byte[] input)
	{
		var hash = MD5.Create().ComputeHash(input);
		var sb = new StringBuilder();
		foreach (var b in hash)
			sb.Append(b.ToString(@"x2"));
		return sb.ToString();
	}
}
