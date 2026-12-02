using UnityEngine;
using System.Collections;
using System;

public static class SfxCmdLineHandler
{
	public static void Execute(Sfx sfx, string cmdLine)
	{
		string[] args = cmdLine.Split(' ');
		if (args.Length < 1)
			return;
		//string cmd = args[0];

		try
		{
			//if (cmd == @"locate") // [옮길 대상 오브젝트 이름], [목적지 오브젝트 이름 또는 목적지 GameObjectSlot이름]
			//{
			//	HandleAnimEventCommand_Locate(sfx, args[1], args[2]);
			//}
			//else if (cmd == @"show") // [알파를 1로 할 오브젝트]
			//{
			//	HandleAnimEventCommand_Show(sfx, args[1]);
			//}
			//else if (cmd == @"hide") // [알파를 0으로 변경할 오브젝트]
			//{
			//	HandleAnimEventCommand_Hide(sfx, args[1]);
			//}
			//else if (cmd.Equals(@"particleBurst", System.StringComparison.OrdinalIgnoreCase))
			//{
			//	HandleAnimEventCommand_ParticleBurst(sfx, args[1], args[2]);
			//}
			//else if (cmd.Equals(@"particleRestart", System.StringComparison.OrdinalIgnoreCase))
			//{
			//	HandleAnimEventCommand_ParticleRestart(sfx, args[1]);
			//}
			//else if (cmd.Equals(@"modelAnim", System.StringComparison.OrdinalIgnoreCase))
			//{
			//	HandleAnimEventCommand_ModelAnim(sfx, args);
			//}
			//else if (cmd.Equals(@"fadeout", System.StringComparison.OrdinalIgnoreCase))
			//{
			//	HandleAnimEventCommand_Fade(true, sfx, args);
			//}
			//else if (cmd.Equals(@"fadein", System.StringComparison.OrdinalIgnoreCase))
			//{
			//	HandleAnimEventCommand_Fade(false, sfx, args);
			//}
			//else if (cmd.Equals(@"loadSfx", System.StringComparison.OrdinalIgnoreCase))
			//{
			//	HandleAnimEventCommand_LoadSfx(false, sfx, args);
			//}

		}
		catch (System.Exception e)
		{
			FrDebug.Log("error: " + e.Message);
		}
	}



}

