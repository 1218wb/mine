#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.

using UnityEngine;
using System.Collections;
using System.Text;
using UnityEditor;
using System;

public static class BuildUtil
{
	public static string AndroidSdkRoot
	{
		get { return EditorPrefs.GetString("AndroidSdkRoot"); }
		set { EditorPrefs.SetString("AndroidSdkRoot", value); }
	}

	public static string JdkRoot
	{
		get { return EditorPrefs.GetString("JdkPath"); }
		set { EditorPrefs.SetString("JdkPath", value); }
	}

	public static string AndroidNdkRoot
	{
		get { return EditorPrefs.GetString("AndroidNdkRoot"); }
		set { EditorPrefs.SetString("AndroidNdkRoot", value); }
	}

	public static void SetupSDKRoots()
	{
		if (FrApplication.IsAndroid)
		{
			//
			// 만약 시스템 환경변수로 SDK경로가 등록되어 있다면 유니티 SDK설정을 자동화할 수 있다.
			//
			Debug.Log("Current AndroidSdkRoot:" + AndroidSdkRoot);
			string path = Environment.GetEnvironmentVariable("ANDROID_SDK_HOME");
			if (!string.IsNullOrEmpty(path))
			{
				AndroidSdkRoot = path;
				Debug.Log("Change AndroidSdkRoot:" + AndroidSdkRoot);
			}
			path = Environment.GetEnvironmentVariable("JAVA_HOME");
			if (!string.IsNullOrEmpty(path))
				JdkRoot = path;
			path = Environment.GetEnvironmentVariable("ANDROID_NDK_HOME");
			if (!string.IsNullOrEmpty(path))
				AndroidNdkRoot = path;
		}
	}

	/// <summary>
	/// Executes a shell command synchronously.
	/// </summary>
	/// <param name="command">string command</param>
	/// <returns>string, as output of the command.</returns>
	public static string ExecuteCommand(string command, string workingDir = null)
	{
		if (FrApplication.IsIPhone)
			return ExecuteCommandForMac(command, workingDir);
		else
			return ExecuteCommandForWindow(command, workingDir);
	}

	/// <summary>
	/// Executes a shell command synchronously.
	/// </summary>
	/// <param name="command">string command</param>
	/// <returns>string, as output of the command.</returns>
	public static string ExecuteCommandForWindow(string command, string workingDir = null)
	{
		//--int exitCode = 0;
		string result = string.Empty;

		System.Diagnostics.Process proc = new System.Diagnostics.Process();
		try
		{
			//Debug.Log("Running command: " + command);
			// create the ProcessStartInfo using "cmd" as the program to be run,
			// and "/c " as the parameters.
			// Incidentally, /c tells cmd that we want it to execute the command that follows,
			// and then exit.
			System.Diagnostics.ProcessStartInfo procStartInfo =
				new System.Diagnostics.ProcessStartInfo("c:\\windows\\system32\\cmd", "/c " + command);
			// The following commands are needed to redirect the standard output.
			// This means that it will be redirected to the Process.StandardOutput StreamReader.
			procStartInfo.RedirectStandardOutput = true;
			procStartInfo.RedirectStandardError = true;
			procStartInfo.UseShellExecute = false;
			// Do not create the black window.
			procStartInfo.CreateNoWindow = true;
			if (workingDir != null)
				procStartInfo.WorkingDirectory = workingDir;

			//procStartInfo.StandardOutputEncoding = Encoding.GetEncoding(850);
			//procStartInfo.StandardErrorEncoding = Encoding.GetEncoding(850);
			// Now we create a process, assign its ProcessStartInfo and start it

			proc.StartInfo = procStartInfo;
			proc.Start();

			// Get the output into a string
			result = proc.StandardOutput.ReadToEnd();
			string error = proc.StandardError.ReadToEnd();

			if(!string.IsNullOrEmpty(error))
				Debug.Log(error);
			// Display the command output.
			//Debug.Log(result + "\n" + error);

			proc.WaitForExit();
		}
		catch (System.Exception e)
		{
			// Log the exception
			FrDebug.Log("Got exception: " + e.Message);
		}
		finally
		{
			//exitCode = proc.ExitCode;

			proc.Dispose();
			proc = null;
		}
		return result;
	}

	public static string ExecuteCommandForMac(string command, string workingDir = null)
	{
		System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo("/bin/bash");
		startInfo.WorkingDirectory = "/";
		startInfo.UseShellExecute = false;
		startInfo.RedirectStandardInput = true;
		startInfo.RedirectStandardOutput = true;

		System.Diagnostics.Process process = new System.Diagnostics.Process();
		process.StartInfo = startInfo;
		if (workingDir != null)
			startInfo.WorkingDirectory = workingDir;

		process.Start();

		process.StandardInput.WriteLine(command);
		process.StandardInput.WriteLine("exit");  // if no exit then WaitForExit will lockup your program
		process.StandardInput.Flush();

		string line = process.StandardOutput.ReadLine();

		process.WaitForExit();

		return line;
	}
	public static string FormatVersionString(int value)
	{
		return string.Format("{0}.{1}.{2}", value / 100, (value % 100) / 10, (value % 10));
	}

	public static string GetCmdArgAsString(string argKey, string defaultVal = null)
	{
		string[] args = Environment.GetCommandLineArgs();

		int argIdx = args.FindIndex(a => string.Compare(a, argKey, StringComparison.OrdinalIgnoreCase) == 0);
		if (argIdx != -1 && args.Length > argIdx + 1)
			return args[argIdx + 1];

		return defaultVal;
	}

	public static int GetCmdArgAsInt(string argKey, int defaultVal = 0)
	{
		string[] args = Environment.GetCommandLineArgs();

		int argIdx = args.FindIndex(a => string.Compare(a, argKey, StringComparison.OrdinalIgnoreCase) == 0);
		if (argIdx != -1 && args.Length > argIdx + 1)
			return int.Parse(args[argIdx + 1]);
		
		return defaultVal;
	}

	public static bool GetCmdArgAsBool(string argKey, bool defaultVal = false)
	{
		string[] args = Environment.GetCommandLineArgs();

		int argIdx = args.FindIndex(a => string.Compare(a, argKey, StringComparison.OrdinalIgnoreCase) == 0);
		if (argIdx != -1 && args.Length > argIdx + 1)
		{
			if (args[argIdx + 1] == "true")
				return true;
		}

		return defaultVal;
	}

	public static bool HasCmdArg(string argKey)
	{
		string[] args = Environment.GetCommandLineArgs();

		int argIdx = args.FindIndex(a => string.Compare(a, argKey, StringComparison.OrdinalIgnoreCase) == 0);
		return (argIdx != -1);
	}
}
