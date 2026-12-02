using UnityEngine;
using System.Collections;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System;

public class FrToolMenuItems
{

	[MenuItem("Tools/Create MainFrame")]
	static public void CreateMainFrame()
	{
		if (!MainframeUtil.CreateMainFrameTree())
		{
			FrEditorUtil.MsgBox("생성할 수 없습니다. MainFrame 또는 UIRoot이 이미 존재합니다");
		}
	}

	[MenuItem("Tools/Create UI3DRoot")]
	static public void CreateUI3DRoot()
	{
		if (!UI3DRootUtil.CreateUI3DTree())
		{
			FrEditorUtil.MsgBox("생성할 수 없습니다. UI3DRoot가 이미 존재합니다");
		}
	}

    //[MenuItem( "Tools/Create HemisphereLightGroup" )]
    //public static void CreateHemisphereLightGroup()
    //{
    //    if ( !FRTools.GameTool.HemisphereLightGroupCreator.Create() )
    //        FrEditorUtil.MsgBox( "생성 할 수 없습니다. 이미 HemisphereLightGroup이 존재 합니다." );
    //}
}
