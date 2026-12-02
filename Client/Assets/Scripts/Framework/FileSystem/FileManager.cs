using UnityEngine;
using System.IO;

/// <summary>
/// 파일 저장 및 로드를 담당한다.
/// 
/// TODO: IOS, Android의 파일시스템 구조 및 특성을 파악한 뒤, API를 멋지게 채우자.
/// </summary>
public class FileManager
{

	public static void DeletePersistentDataPath()
	{
		//Directory.Delete(FrApplication.safeDataPath, true);

		DeleteAllFilesRecursively(FrApplication.safeDataPath);
	}
	public static void DeleteAllFilesRecursively(string dirName)
	{
		if (!Directory.Exists(dirName))
			return;
		DirectoryInfo dirInfo = new DirectoryInfo(dirName);

		foreach (FileInfo fi in dirInfo.GetFiles())
		{
			try
			{
				fi.Delete();
			}
			catch (System.Exception e)
			{
				Debug.LogError(e.Message);
			}
		}

		foreach (DirectoryInfo di in dirInfo.GetDirectories())
		{
			DeleteAllFilesRecursively(di.FullName);
			try
			{
				di.Delete();
			}
			catch (System.Exception e)
			{
				Debug.LogError(e.Message);
			}
		}
	}

	///// <summary>
	///// 파일 삭제. 현재 Offline모드에서 제한적으로 사용.
	///// </summary>
	//public static void DeleteFile(bool isOffline, string accountName,string fileName)
	//{
	//	string filePath = _MakeFilePathForAccount(fileName, accountName, isOffline);
	//	DeleteFile(filePath);
	//}

	/// <summary>
	/// 파일 삭제. 현재 Offline모드에서 제한적으로 사용.
	/// </summary>
	public static void DeleteFile(string filePath)
	{
		File.Delete(filePath);
		File.Delete(filePath + ".tmp"); // 만약 있으면 삭제
	}

	///// <summary>
	///// 파일 저장. 현재 Offline모드에서 제한적으로 사용. 무결성을 위해 tmp파일에 기록한 뒤, 덮어쓴다.
	///// </summary>
	//public static void SaveText(string fileName, string text, string accountName, bool isOffline)
	//{
	//	string filePath = _MakeFilePathForAccount(fileName, accountName, isOffline);
	//	SaveText(filePath, text);
	//}

	//static string _MakeFilePathForAccount(string fileName, string accountName, bool isOffline)
	//{
	//	FrDebug.Assert(accountName != null);
	//	string offMode = isOffline ? "_offline" : string.Empty;

	//	return string.Format("{0}/{1}{2}_{3}", FrApplication.safeDataPath, accountName, offMode, fileName);
	//}

	/// <summary>
	/// 텍스트 파일 저장. 무결성을 위해 tmp파일에 기록한 뒤, 덮어쓴다.
	/// </summary>
	public static void SaveText(string filePath, string text)
	{
		string dirName = Path.GetDirectoryName(filePath);
		Directory.CreateDirectory(dirName);

		string tempPath = filePath + ".tmp";

		using (StreamWriter writer = File.CreateText(tempPath))
		{
			writer.Write(text);
			writer.Close();

			File.Copy(tempPath, filePath, true);
			File.Delete(filePath + ".tmp");
		}
	}

	public static void SaveBytes(string filePath, byte[] bytes, int count=-1)
	{
		string dirName = Path.GetDirectoryName(filePath);
		Directory.CreateDirectory(dirName);

		string tempPath = filePath + ".tmp";

		using (FileStream fs = File.Create(tempPath))
		{
			fs.Write(bytes, 0, count==-1 ? bytes.Length : count);
			fs.Close();

			File.Copy(tempPath, filePath, true);
			File.Delete(filePath + ".tmp");
		}
	}

	/// <summary>
	/// 파일 로드. 현재 Offline모드에서 제한적으로 사용.
	/// </summary>
	public static string LoadText(string filePath)
	{
		if (!File.Exists(filePath))
			return null;

		using (FileStream stream = File.Open(filePath, FileMode.Open))
		{
			using (StreamReader reader = new StreamReader(stream))
			{
				string s = reader.ReadToEnd();
				reader.Close();
				stream.Close();
				//FrDebug.Log("FileManager - " + filePath + " - read string:" + s);
				return s;
			}
		}
	}

	public static byte[] LoadBytes(string filePath)
	{
		if (!File.Exists(filePath))
			return null;

		byte[] buffer;

		using (FileStream stream = File.Open(filePath, FileMode.Open))
		{
			int length = (int)stream.Length;
			buffer = new byte[length];
			int currRead;
			int totalRead = 0;
			while ((currRead = stream.Read(buffer, totalRead, length - totalRead)) > 0)
				totalRead += currRead;

			stream.Close();
		}
		return buffer;
	}


    public static string[] LoadTextLineArray(string filePath)
    {
        if (!File.Exists(filePath))
            return null;

        string[] s = File.ReadAllLines(filePath);

        //FrDebug.Log("FileManager - " + filePath + " - read string:" + s);
        return s;
    }

	//static byte[] _UnZip(MemoryStream output)
	//{
	//	var cms = new MemoryStream();
	//	output.Seek(0, SeekOrigin.Begin);
	//	using (var gz = new GZipStream(output, CompressionMode.Decompress))
	//	{
	//		var buf = new byte[1024];
	//		int byteCount = 0;
	//		while ((byteCount = gz.Read(buf, 0, buf.Length)) > 0)
	//		{
	//			cms.Write(buf, 0, byteCount);
	//		}
	//	}
	//	return cms.ToArray();
	//}
}
