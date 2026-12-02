#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System.Collections;

[ExecuteInEditMode]
public class UIAlignHelper : MonoBehaviour {

	public static bool _autoArrange;

	public int _columns = 10;
	public int _widgetWidth = 0;
	public int _widgetHeight = 0;
	public float _XInterval = 100;
	public float _YInterval = 100;

	public Transform[] _objects;

#if UNITY_EDITOR
	void OnEnable()
	{
		EditorApplication.update += UpdateInEditMode;
	}

	void OnDisable()
	{
		EditorApplication.update -= UpdateInEditMode;
	}

	void UpdateInEditMode()
	{
		if (_autoArrange)
			ReArrange();
	}

	public void ReArrange()
	{
		if (_objects == null || _objects.Length < 1 || _objects[0] == null || _columns==0)
			return;

		Transform baseObj = _objects[0];

		for (int i = 0; i < _objects.Length; i++)
		{

			int x = i % _columns;
			int y = i / _columns;

			if (_objects[i] != null)
			{
				UIWidget w = _objects[i].GetComponent<UIWidget>();
				if (_widgetWidth > 0 && w != null)
					w.width = _widgetWidth;
				if (_widgetHeight > 0 && w != null)
					w.height = _widgetHeight;
				if (i != 0)
					_objects[i].localPosition = baseObj.localPosition + new Vector3(_XInterval * x, -_YInterval * y, 0);
			}
		}
	}

#endif
}


