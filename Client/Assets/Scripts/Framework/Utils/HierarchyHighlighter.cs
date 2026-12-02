using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HierarchyHighlighter : MonoBehaviour {

	public enum Type {
		Root, Layer,
	}
	public Type _type;

	public static Color[] TypeColors = new Color[] {
		new Color(0,1,0,0.2f),
		new Color(1,1,0,0.2f),
		};

	// Use this for initialization
	void Start () {
		
	}
	
	// Update is called once per frame
	void Update () {
		
	}
}
