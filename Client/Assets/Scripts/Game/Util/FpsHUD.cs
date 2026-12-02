using UnityEngine;
using System.Collections;

public class FpsHUD : MonoBehaviour
{
	public float _updateInternal = 0.5F;
	public int _decimal = 1;

	private float accum = 0f;
	private int frames = 0;
	private string sFPS = string.Empty;
	private GUIStyle style;

	public Rect _rect = new Rect(0, 0, 75, 50);

	float _timeLeft;

	void Start()
	{
		_timeLeft = _updateInternal;
	}

	void Update()
	{
		_timeLeft -= Time.deltaTime;
		accum += Time.timeScale / Time.deltaTime;
		++frames;

		if (_timeLeft <= 0.0)
		{
			// display two fractional digits (f2 format)
			float fps = accum / frames;
			sFPS = fps.ToString(@"f" + Mathf.Clamp(_decimal, 0, 10));
			_timeLeft = _updateInternal;
			accum = 0.0F;
			frames = 0;
		}
	}

	void OnGUI()
	{
		// Copy the default label skin, change the color and the alignement
		if (style == null)
		{
			style = new GUIStyle(GUI.skin.label);
			style.normal.textColor = Color.white;
			style.alignment = TextAnchor.MiddleCenter;
		}

		GUI.color = new Color(0, 0.5f, 0, 0.8f);
		Rect rect = new Rect(0, 0, 100, 30);
		GUI.Window(0, rect, delegate(int windowID)
		{
			GUI.Label(new Rect(0, 0, rect.width, rect.height), sFPS + @" FPS", style);
		},
		string.Empty);
		
	}

}