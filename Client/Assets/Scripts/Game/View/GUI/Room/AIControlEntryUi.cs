using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AIControlEntryUi : MonoBehaviour {

	public UILabel _Index;

	public int SeatIdx { get; set; }

	public delegate void OnClickAICb(int idx, string name);
	public OnClickAICb OnClickAI;

	// Use this for initialization
	void Start () {
		_Index.text = SeatIdx.ToString();
	}
	
	// Update is called once per frame
	void Update () {
		
	}

	public void OnClickBt()
	{
		OnClickAI(SeatIdx, UISmartButton.current._btId);
	}
}
