//----------------------------------------------
// NGUI의 UILocalize를 기반으로 LangType과 Db에 의해 변경되도록 수정
//----------------------------------------------

using UnityEngine;

/// <summary>
/// Simple script that lets you localize a UIWidget.
/// </summary>

[RequireComponent(typeof(UIWidget))]
[AddComponentMenu(@"FR NGUI/FR Localize")]
public class FrUILocalize : MonoBehaviour
{
	/// <summary>
	/// Localization key.
	/// </summary>

	public string key;

	LangType mLanguage;
	bool mStarted = false;

	/// <summary>
	/// This function is called by the Localization manager via a broadcast SendMessage.
	/// </summary>

	void OnLocalize(LangType langType) { if (mLanguage != langType) Localize(); }

	/// <summary>
	/// Localize the widget on enable, but only if it has been started already.
	/// </summary>

	void OnEnable() { if (mStarted /*&& SettingMgr.Instance._settingData != null*/) Localize(); }

	/// <summary>
	/// Localize the widget on start.
	/// </summary>

	void Start ()
	{
		mStarted = true;
		/*if (SettingMgr.Instance._settingData != null)*/ Localize();
	}

	/// <summary>
	/// Force-localize the widget.
	/// </summary>

	public void Localize ()
	{
		UIWidget w = GetComponent<UIWidget>();
		UILabel lbl = w as UILabel;
		UISprite sp = w as UISprite;

		// If no localization key has been specified, use the label's text as the key
		if (mLanguage != LangType.INVALID && string.IsNullOrEmpty(key) && lbl != null)
		{
			key = lbl.text;
		}

		ExceptionUtil.Throw(@"Not implemented.");

		// If we still don't have a key, leave the value as blank
		string val = string.Empty; //-- string.IsNullOrEmpty(key) ? "" : CapDbMgr.GetCap(key);

		if (lbl != null)
		{
			// If this is a label used by input, we should localize its default value instead
			UIInput input = NGUITools.FindInParents<UIInput>(lbl.gameObject);
			if (input != null && input.label == lbl) input.defaultText = val;
			else lbl.text = val;
		}
		else if (sp != null)
		{
			sp.spriteName = val;
			sp.MakePixelPerfect();
		}
		mLanguage = I18N.CurrentLang;
	}
}
