using Holoville.HOTween;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{
	public class SpeechBubbleUi : MonoBehaviour
	{
		public UILabel _msg;

		public void Setup(string message)
		{
			_msg.text = message;
		}
	}
}
