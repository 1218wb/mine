using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class GeneralOption : GameOptionBase<GeneralOption>
{
	public override bool UseCrypt() { return true; }

	public string LastFbNickname;
	public string LastFbUserId;
}
