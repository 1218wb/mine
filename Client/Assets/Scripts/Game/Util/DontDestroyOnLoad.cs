using UnityEngine;
using System.Collections;

public class DontDestroyOnLoad : MonoBehaviour {
	private void Awake ()
	{
		if (Application.isPlaying && transform.parent == null)
			DontDestroyOnLoad(transform.gameObject);
	}
}

