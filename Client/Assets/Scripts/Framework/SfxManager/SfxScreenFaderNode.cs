using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[ExecuteInEditMode]
public class SfxScreenFaderNode : MonoBehaviour
{
	public GuiLayer m_layer = GuiLayer.Undefined;

	public Color m_color = Color.clear;

	public enum EndOp
	{
		Transparent,
		Keep,
	}
	public EndOp _endOp;
	//Color m_prevColor = Color.clear;

	//Color m_appliedColor = Color.clear;

	//public static int s_count = 0;

	//public static List<SfxFaderController> s_activeFaderControllers = new List<SfxFaderController>();

	void Awake()
	{
		//s_count++;

		//s_activeFaderControllers.Add(this);
	}
	void OnDestroy()
	{
		//s_count = Mathf.Max(0, s_count - 1);
		//s_activeFaderControllers.Remove(this);

		// FIXME: 구조수정 필요.
		// 현재 Application.isPlaying을 체크하는 이유:
		// ScreenFaderNode가 edit mode에서도 동작하기 때문에 editMode->PlayMode되기 직전에
		// 씬에 있던 MainFrame이 삭제되고 이 ScreenFaderNode가 삭제되면서 다음 코드를 실행 -> SfxScreenFader에 의해
		// PlayMode가 되기 전에 MainFrame이 다시 생성되는 일이 발생한다.
		// 
		if (_endOp == EndOp.Transparent && Application.isPlaying && !MainFrame.isApplicationQuiting)
			SfxScreenFader.GetInstance(m_layer).SetColorNow(Color.clear);
	}

	void Start()
	{
		//SfxScreenFader.GetInstance(m_layer).SetColorNow(m_color);
		//m_appliedColor = StaticSetFaderColor(m_layer, m_color);
	}

	//static Color StaticSetFaderColor(GuiLayer layer, Color color)
	//{
	//	float maxAlpha = 0;
	//	for (int i = 0; i < s_activeFaderControllers.Count; i++)
	//	{
	//		SfxFaderController c = s_activeFaderControllers[i];
	//		if (c.m_layer == layer && c.m_color.a > maxAlpha)
	//			maxAlpha = c.m_color.a;
	//	}
	//	Color color2 = new Color(color.r, color.g, color.b, maxAlpha);
	//	SfxScreenFader.GetInstance(layer).SetColorNow(color2);
	//	return color2;
	//}

	void UpdateInEditMode()
	{
		Update();
	}

	void Update()
	{
		//if (m_prevColor != m_color || m_appliedColor != m_color)
		//{
		//	m_prevColor = m_color;
			SfxScreenFader.GetInstance(m_layer).SetColorNow(m_color);
		//	m_appliedColor = StaticSetFaderColor(m_layer, m_color);
		//}
	}
}
