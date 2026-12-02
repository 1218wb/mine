//----------------------------------------------
//            NGUI: Next-Gen UI kit
// Copyright © 2011-2014 Tasharen Entertainment
//----------------------------------------------

using UnityEngine;

/// <summary>
/// Sample script showing how easy it is to implement a standard button that swaps sprites.
/// </summary>

[AddComponentMenu("FR NGUI/UIToggleImage")]
public class UIToggleImage : MonoBehaviour
{
	public UIToggle target;
	public UISprite targetSprite;
	public string activateSprite;
	public string deactivateSprite;

	public void OnValueChange()
	{
		if(target.value == true)
		{
			targetSprite.spriteName = activateSprite;
		}
		else
		{
			targetSprite.spriteName = deactivateSprite;
		}
		targetSprite.MakePixelPerfect();
	}
}
