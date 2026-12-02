using UnityEngine;
using System.Collections;

[ExecuteInEditMode]
public class UI3DRoot : MonoBehaviour {

	//--Transform _trans;

	public static UI3DRoot Instance;

	void Awake()
	{
		//--_trans = transform;
		Instance = this;
	}
	void OnDestroy()
	{
		Instance = this;
	}
	//void OnEnable() { Instance = this; }
	//void OnDisable() { Instance = null; }

}
