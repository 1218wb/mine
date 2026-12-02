using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System;


public class AssetBundleFileInfo
{
	public string bundleDir; //번들 경로
	public string sourceName; // 원본파일이름(폴더이름 또는 개별 에셋 이름)
	public string bundleName; // 번들파일이름
	public int crc; // CRC
	public int size; // 파일용량
	public int compressedSize; // 압축용량
	public string hash; //에셋파일해쉬
	public bool m_downloadCompleted = false; //다운로드 완료됬는가?
	public bool m_downloading = false; // 다운로드 중인가

	public int GetCompressedSize() { return compressedSize == 0 ? size : compressedSize; }

	string[] _cachedBundleDependences = null;

	public string[] GetCachedBundleDependences()
	{
		if (_cachedBundleDependences == null)
			_cachedBundleDependences = AssetBundleLoadModule.m_AssetBundleManifest.GetAllDependencies(bundleName);
		return _cachedBundleDependences;
	}

	public AssetBundleFileInfo(string bundleDir, string bundleName, string sourceName, int crc, int size, int compressedSize, string hash)
	{
		this.bundleDir = bundleDir;
		this.sourceName = sourceName;
		this.bundleName = bundleName;
		this.crc = crc;
		this.size = size;
		this.compressedSize = compressedSize;
		this.hash = hash;
	}

	//public string GetAssetBundleMaterFileString()
	//{
	//	return string.Format(@"{0}\t{1}\t{2}\t{3}\t{4}",this.m_bundlePath, this.m_fileName, this.m_bundleName, this.m_crc, this.m_size);
	//}

	public string GetBundleLocalSaveFilePath()
	{
		return string.Format(@"{0}Assets/{1}", AssetBundleConfig.m_LocalPath, bundleName);
	}
	public string GetLoadBundleFilePath()
	{
		return string.Format(@"{0}Assets/{1}", AssetBundleConfig.m_LocalPath, bundleName);
	}

	public string GetBundleLocalSaveRootDirectory()
	{
		return string.Format(@"{0}Assets", AssetBundleConfig.m_LocalPath);
	}
}

public class AssetBundleMasterInfo
{
	public string bundleVersion = @"0";
	public Dictionary<string, AssetBundleFileInfo> bundleEntries = new Dictionary<string, AssetBundleFileInfo>();

	public AssetBundleMasterInfo()
	{

	}

	public AssetBundleMasterInfo(AssetBundleMasterInfo info)
	{
		this.bundleVersion = info.bundleVersion;
		this.bundleEntries = info.bundleEntries;
	}

	public void LoadFromFile(string filePath)
	{
		string[] stringLineArray = FileManager.LoadTextLineArray(filePath);

		if (stringLineArray == null || stringLineArray.Length <= 0)
		{
			//마스터파일이 불량일경우에는 지워준다.
			if (File.Exists(filePath))
				File.Delete(filePath);
		}
		else
		{
			//정상적으로 마스터 파일을 불러왔을경우
			LoadFromStringArray(stringLineArray);
		}
	}

	public void LoadFromStringArray(string[] stringArray)
	{
		this.bundleEntries.Clear();

		if (stringArray == null || stringArray.Length == 0)
			throw new Exception("Invalid Bundle MasterFile.");

		//if (stringArray == null || stringArray.Length <= 0)
		//{
		//	//마스터파일이 불량일경우에는 지워준다.
		//	if (File.Exists(AssetBundleConfig.m_LocalPath + @"BundleMasterFileInfo.bundlelist"))
		//	{
		//		File.Delete(AssetBundleConfig.m_LocalPath + @"BundleMasterFileInfo.bundlelist");
		//	}
		//}
		//else
		{
			//정상적으로 마스터 파일을 불러왔을경우
			this.bundleVersion = stringArray[0];

			char[] delimiters = { '\t' };
			string key = string.Empty;
			for (int index = 1; index < stringArray.Length; index++)
			{
				// 순서        : 파일경로, 파일이름, 폴더이름, CRC, 파일용량, 번들해시
				// lzma버전은: 파일경로, 파일이름, 폴더이름, CRC, 파일용량, 압축용량, 번들해시
				string[] items = stringArray[index].Split(delimiters);

				key = string.Format(@"{0}/{1}", items[0], items[2]).ToLower();

				if (items.Length == 5) // 파일경로, 파일이름, 폴더이름, CRC, 파일용량
				{
					this.bundleEntries.Add(key, new AssetBundleFileInfo(items[0], items[1], items[2], Int32.Parse(items[3]), Int32.Parse(items[4]), 0, string.Empty));
				}
				else if (items.Length == 6) // 파일경로, 파일이름, 폴더이름, CRC, 파일용량, 번들해시
				{
					this.bundleEntries.Add(key, new AssetBundleFileInfo(items[0], items[1], items[2], Int32.Parse(items[3]), Int32.Parse(items[4]), 0, items[5]));
				}
				else if (items.Length == 7) // 파일경로, 파일이름, 폴더이름, CRC, 파일용량, 압축용량, 번들해시
				{
					this.bundleEntries.Add(key, new AssetBundleFileInfo(items[0], items[1], items[2], Int32.Parse(items[3]), Int32.Parse(items[4]), Int32.Parse(items[5]), items[6]));
				}
			}
		}
	}

}


public static class AssetBundleFileUtil 
{
	static String ErrorMsg_NoPatchFileExists;
	static String ErrorMsg_HashMismatch;
	public static void InitUtil()
	{
		// WorkerThread에서는 I18N.Translate를 호출할 수 없으므로 미리 에러메시지들을 구해둔다.
		ErrorMsg_NoPatchFileExists = I18N.Translate("패치파일_존재안함");
		ErrorMsg_HashMismatch = I18N.Translate("패치파일_해쉬값불일치");
	}

	public static bool CheckFileConsistency(AssetBundleFileInfo info, bool calcBundleCRC, out string retError)
	{
		if (ErrorMsg_NoPatchFileExists == null)
			throw new Exception("call InitUtil() first!");

		retError = null;

		string path = string.Format(@"{0}/{1}", AssetBundleConfig.m_LocalPath + @"Assets", info.bundleName);

		if (!File.Exists(path))
		{
			retError = ErrorMsg_NoPatchFileExists;
			return false;
		}
		else
		{
			if (calcBundleCRC)
			{
				FileInfo fileInfo = new FileInfo(path);
				if (!fileInfo.Exists)
				{
					retError = ErrorMsg_NoPatchFileExists;
					return false;
				}
				
				// 아예 파일사이즈가 다르다. 일찌감치 실패시킨다.
				if (info.size != (int)fileInfo.Length)
					return false;

				using (FileStream inStream = fileInfo.OpenRead())
				{
					byte[] bytes = new byte[fileInfo.Length];

					int currRead;
					int totalRead = 0;
					while ((currRead = inStream.Read(bytes, totalRead, (int)fileInfo.Length - totalRead)) > 0)
						totalRead += currRead;

					//해쉬값이 없을경우에만 예전처럼 CRC 값을 비교해서 사용한다.
					//파일이 있을 경우 CRC값을 비교해서 해쉬도 다르고 CRC도 다를경우에 파일을 받는다.
					int crcCompute = CRC32.GetHash(bytes);
					if (info.crc != crcCompute)
					{
						retError = ErrorMsg_HashMismatch;
						return false;
					}
				}
			}
		}

		return true;
	}
}
