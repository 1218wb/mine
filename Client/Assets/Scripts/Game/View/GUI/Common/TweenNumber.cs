using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

public class TweenNumber : UITweener
{
	public long from;
	public long to;

	public UILabel label;
	//public bool localize;

	string _prefix;
	string _suffix;

	long _value;

	public delegate string NumberFormatterCb(long num);

	public NumberFormatterCb NumberFormatter;

	void Cache()
	{
		label = GetComponent<UILabel>();
			
	}

	/// <summary>
	/// Tween's current value.
	/// </summary>

	public long value
	{
		get
		{
			return _value;
		}
		set
		{
			_value = value;

				
			updateLabel();
				
		}
	}

	void updateLabel()
	{
		if (!label) Cache();
		if(label)
			label.text = (NumberFormatter!=null) ? NumberFormatter(value) : value.ToString();
	}

	long lerp(long a, long b, float factor)
	{
		return (long)System.Math.Round( (double)a * (1f - factor)  + (double)b * factor);
	}
	/// <summary>
	/// Tween the value.
	/// </summary>
	protected override void OnUpdate(float factor, bool isFinished) { value = lerp(from, to, factor); }

	/// <summary>
	/// Start the tweening operation.
	/// </summary>
	static public TweenNumber Begin(GameObject go, float duration, long val)
	{
		TweenNumber comp = UITweener.Begin<TweenNumber>(go, duration);
		comp.from = comp.value;
		comp.to = val;

		if (duration <= 0f)
		{
			comp.Sample(1f, true);
			comp.enabled = false;
		}
		return comp;
	}

	public override void SetStartToCurrentValue() { from = value; }
	public override void SetEndToCurrentValue() { to = value; }
}

