using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CardButtonUi : MonoBehaviour
{
	public UILabel _title;
	public UISmartButton _button;
	public CardUi _cardUi;

	public UILabel Title {  get { return _title; } }
	public UISmartButton Button { get { return _button; }  }
	public CardUi CardUi { get { return _cardUi; } }
	
}
