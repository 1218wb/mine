using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[ExecuteInEditMode]
public class SfxScreenFader : MonoBehaviour
{
	public Color m_colorRGB = Color.clear;
	[Range(0, 1)]
	public float m_wantAlpha = 0f;
	[Space(5)]
	public float m_currAlpha = 0f;
	public float m_prevAlpha = 0f;
	
	float m_lerpTimer = 0f;
	float m_fadeSpeed = 0f;
	GuiLayer _guiLayer = GuiLayer.World;

	Material m_material;
	Mesh m_mesh;
	MeshFilter m_filter;
	MeshRenderer m_renderer;

	Vector3[] verts = new Vector3[4];
	int[] indices = new int[6];
	Color[] colors = new Color[4];

	bool m_needRefresh = false;

	static List<SfxScreenFader> s_instances = new List<SfxScreenFader>();

	//Camera m_camera = null;
	//public float m_screenHeight = 0;
	//public float m_screenWidth = 0;

	// Scene Fader는 SystemMsgBoxUi 레이어
	const int RenderQueueForSceneFading = ClientViewDefine.BaseRenderQueue + (int)GuiLayer.SystemMsgBoxUi - 1;

	List<CallbackType> m_callbacks = new List<CallbackType>();

	static SfxScreenFader _nullObject;

	static SfxScreenFader nullObject
	{
		get
		{
			if (_nullObject == null)
			{
				GameObject go = new GameObject(@"Null.SfxScreenFader", typeof(SfxScreenFader));
				_nullObject = go.GetComponent<SfxScreenFader>();
			}
			return _nullObject;
		}
	}

	public void SetGuiLayer(GuiLayer layer)
	{
		if(_guiLayer != layer)
		{
			_guiLayer = layer;
			_UpdateMaterialRenderQueueNo();	
		}
	}

	public void _UpdateMaterialRenderQueueNo()
	{
		if (m_material != null)
		{
			// 레이어에 해당하는 renderQueue보다 1이 낮게 설정 (예외적으로 _guiLayer = Undefined의 경우, Scene fading용으로 사용된다)
			if (_guiLayer == GuiLayer.Undefined)
				m_material.renderQueue = RenderQueueForSceneFading;
			else
				m_material.renderQueue = ClientViewDefine.BaseRenderQueue + (int)_guiLayer - 1;
		}
	}

	void Reset()
	{
		m_colorRGB = Color.clear;
		m_currAlpha = m_prevAlpha = m_wantAlpha = 0;
		m_lerpTimer = 0;
		m_fadeSpeed = 0;
	}
	public void SetColorNow(Color color)
	{
		if (m_colorRGB.r != color.r || m_colorRGB.g != color.g || m_colorRGB.b != color.b || m_wantAlpha != color.a)
		{
			m_colorRGB = color;
			m_wantAlpha = m_currAlpha = color.a;
			UpdateMesh();
		}
	}

	public void StartFadeOut(float timeout, CallbackType cb = null)
	{
		StartFade(Color.black, 1f, timeout, cb);
	}
	public void StartFadeIn(float timeout, CallbackType cb = null)
	{
		StartFade(Color.black, 0f, timeout, cb);
	}

	public void StartFade(Color colorRGB, float wantAlpha, float timeout, CallbackType cb = null)
	{
		
		// RGB값은 즉시 갱신
		if (m_colorRGB.r != colorRGB.r || m_colorRGB.g != colorRGB.g || m_colorRGB.b != colorRGB.b)
		{
			m_colorRGB = colorRGB;
			m_needRefresh = true;
		}
		StartFade(wantAlpha, timeout, cb);
	}

	public void StartFade(float wantAlpha, float timeout, CallbackType cb = null)
	{
		m_wantAlpha = wantAlpha;

		if (timeout == 0f)
		{
			m_prevAlpha = m_currAlpha = m_wantAlpha;
			m_needRefresh = true;
		}
		else
		{
			m_prevAlpha = m_currAlpha;
			m_fadeSpeed = 1f / Mathf.Max(timeout, 0.0001f);
			m_lerpTimer = 0;
		}

		if (cb != null)
			m_callbacks.Add(cb);

		//if (needUpdate)
			UpdateMesh();
	}

	public bool IsFinished()
	{
		return (m_currAlpha == m_wantAlpha);
	}

	static SfxScreenFader _FindFaderForLayer(GuiLayer layer)
	{
		for (int i = 0; i < s_instances.Count; i++)
		{
			SfxScreenFader fader = s_instances[i];
			if (fader._guiLayer == layer)
			{
				return fader;
			}
		}
		return null;
	}

	static Transform _rootTransform;

	/// <summary>
	/// 
	/// </summary>
	public static SfxScreenFader GetInstance(GuiLayer layer)
	{
		SfxScreenFader fader = _FindFaderForLayer(layer);
		if (fader == null)
		{
			GameObject go = null;

//#if UNITY_EDITOR
//            go = GameObject.Find(m_objNames[iInstance]);
//            if (go) // 스크립트가 변경되어 s_instances가 초기화된 경우
//            {
//                s_instances[iInstance] = go.GetComponent<SfxScreenFader>();
//                if (!s_instances[iInstance])
//                    FrDebug.Log(string.Format("SfxScreenFader{0} component no exist", iInstance));
//                return s_instances[iInstance];
//            }
//#endif
			if (_rootTransform == null)
			{
				if (UiCtrl.rootUiCtrl == null)
				{
					MainframeUtil.CreateMainFrameTree();
					if (UiCtrl.rootUiCtrl == null)
						return nullObject;
				}

				_rootTransform = UiCtrl.rootUiCtrl.transform.Find(@"ScreenFaders");
				if (_rootTransform == null) 
				{
					_rootTransform = NGUITools.AddChild(UiCtrl.rootUiCtrl.gameObject).transform;
					_rootTransform.name = @"ScreenFaders";
				}
			}
			string faderObjName = @"ScreenFader(" + layer.ToString() + @")";
			Transform faderTrans = _rootTransform.Find(faderObjName);
			if (faderTrans == null)
			{
				// GO 생성 및 Fader 컴포넌트 부착
				go = new GameObject();
				go.layer = Layers.UI;
				go.name = faderObjName;

				go.transform.parent = _rootTransform;
				//go.hideFlags = HideFlags.HideInHierarchy;

				fader = go.AddComponent<SfxScreenFader>();
				//FrDebug.Log("After AddCompo..");

				fader.SetGuiLayer(layer);
			}
			else
			{
				fader = faderTrans.GetComponent<SfxScreenFader>();
			}
			if(s_instances.IndexOf(fader)==-1)
				s_instances.Add(fader);
		}

		//fader.SetGuiLayer(layer);
		return fader;
	}

	public static void ClearAllFaders(float timeout)
	{
		for (int i = 0; i < s_instances.Count; i++)
		{
			s_instances[i].StartFadeIn(timeout);
		}
	}

	void Awake()
	{
		//FrDebug.Log("Fader.Awake()");
		//if (m_layer != SfxLayerType.Null)
		//{
		//    int iFader = ConvLayerToFaderIndex(m_layer);
		//    s_instances[iFader] = this;
		//}
	}

	void OnEnable()
	{
		Reset();
	}

	void OnDestroy()
	{
		s_instances.Remove(this);
	}

	void Start()
	{
		//m_camera = UICamera.mainCamera;
		//if (m_camera)
		//{
		//	m_screenHeight = m_camera.orthographicSize*2;
		//	m_screenWidth = m_screenHeight * m_camera.aspect;
		//	transform.localPosition = Vector3.zero;
		//	transform.localScale = new Vector3(m_screenWidth, m_screenHeight, 1);
		//}
		transform.localPosition = Vector3.zero;
		transform.localScale = new Vector3(1280+2, 1280+2, 1);

		string name = @"FR Misc/ScreenFader_Layer0";
		Shader shader = Shader.Find(name);
		if (!shader)
			FrDebug.Log(@"Cannot Find Shader: " + name);

		m_material = new Material(shader);

		_UpdateMaterialRenderQueueNo();
		
		m_filter = gameObject.GetComponent<MeshFilter>();
		if (!m_filter)
			m_filter = gameObject.AddComponent<MeshFilter>();
		m_renderer = gameObject.GetComponent<MeshRenderer>();
		if (!m_renderer)
			m_renderer = gameObject.AddComponent<MeshRenderer>();
		m_renderer.material = m_material;

		m_mesh = new Mesh();
		float sx = 1;
		float sy = 1;
		verts[0] = new Vector3(sx * .5f, sy * .5f, 0f);
		verts[1] = new Vector3(sx * .5f, sy * -.5f, 0f);
		verts[2] = new Vector3(sx * -.5f, sy * -.5f, 0f);
		verts[3] = new Vector3(sx * -.5f, sy * .5f, 0f);

		Color color = new Color(0, 0, 0, m_currAlpha);
		colors[0] = color;
		colors[1] = color;
		colors[2] = color;
		colors[3] = color;

		indices[0] = 0;
		indices[1] = 1;
		indices[2] = 2;
		indices[3] = 2;
		indices[4] = 3;
		indices[5] = 0;

		m_mesh.vertices = verts;
		m_mesh.triangles = indices;
		m_mesh.colors = colors;

		m_mesh.RecalculateBounds();
		//FrDebug.Log("Mesh bounds:" + m_mesh.bounds.ToString());
		m_filter.mesh = m_mesh;

		m_renderer.enabled = (m_currAlpha == 0f) ? false : true;
		
	}

	void Update()
	{
		//if (m_camera)
		//{
		//	if (m_screenHeight != m_camera.pixelHeight || m_screenWidth != Screen.width)
		//	{
		//		m_screenHeight = m_camera.orthographicSize*2;
		//		m_screenWidth = m_screenHeight * m_camera.aspect;
		//		transform.localScale = new Vector3(m_screenWidth, m_screenHeight, 1);
		//	}

		//	//
		//	//transform.localScale = new Vector3(720, 1280, 0);
		//}
		if (m_currAlpha != m_wantAlpha)
		{
			if (Application.isPlaying)
			{
				m_lerpTimer += Time.deltaTime * m_fadeSpeed;
				m_lerpTimer = Mathf.Clamp(m_lerpTimer, 0f, 1f);
			}
			else
				m_lerpTimer = 1;
			//FrDebug.Log("LerpTimer:" + m_lerpTimer.ToString() + " speed" + m_fadeSpeed.ToString());
			m_currAlpha = Mathf.Lerp(m_prevAlpha, m_wantAlpha, m_lerpTimer);

			//float epsilon = 1.0f / 255.0f;
			//if(m_wantAlpha < m_prevAlpha && m_currAlpha < epsilon)
			//	m_currAlpha = 0;

			UpdateMesh();
		}

		if (m_currAlpha == m_wantAlpha)
		{
			for (int i = 0; i < m_callbacks.Count; i++)
			{
				m_callbacks[i]();
			}
			m_callbacks.Clear();

			
		}
	}

	void OnWillRenderObject()
	{
		if (m_needRefresh)
			UpdateMesh();

		
	}

	bool UpdateMesh()
	{
		if (!m_mesh)
		{
			m_needRefresh = true;
			return false;
		}
		//FrDebug.Log ("wantAlpha: " + m_wantAlpha + "     currAlpha:" + m_currAlpha);
		bool enableRenderer = (m_currAlpha == 0f) ? false : true;
		m_renderer.enabled = enableRenderer;
		if (enableRenderer)
		{
			Color color = new Color(m_colorRGB.r, m_colorRGB.g, m_colorRGB.b, m_currAlpha);
			colors[0] = color;
			colors[1] = color;
			colors[2] = color;
			colors[3] = color;

			m_mesh.Clear();
			m_mesh.vertices = verts;
			m_mesh.triangles = indices;
			m_mesh.colors = colors;
			m_needRefresh = false;
			return true;
		}
		m_needRefresh = true;
		return false;
	}

//	#if UNITY_EDITOR
//	void OnDrawGizmos()
//	{
//		if (NGUITools.GetActive(this))
//		{
//			Color outline = new Color(1f, 1f, 1f, 0.2f);

//			//float adjustment = (root != null) ? 0.25f : 0.001f;

//			Vector3 center = new Vector3(0, 0, (int)_guiLayer);
//			Vector3 size = new Vector3(m_screenWidth, m_screenHeight, 1f);

//			// Draw the gizmo
//			Gizmos.matrix = gameObject.transform.localToWorldMatrix;
//			Gizmos.color = (UnityEditor.Selection.activeGameObject == gameObject) ? Color.white : outline;
//			Gizmos.DrawWireCube(center, size);

//			// Make the widget selectable
//			size.z = 0.01f;
//			Gizmos.color = Color.clear;
//			Gizmos.DrawCube(center, size);
//		}
//	}
//#endif // UNITY_EDITOR
}

/// <summary>
/// Scene전환용 Fader.
/// 
/// Sfx로부터의 호출되는 SfxSceenFader들과 동작이 겹치지 않도록
/// 별도의 SfxScreenFader 인스턴스를 생성하여 (GuiLayer.Undefined Key를 사용) 사용한다.
/// 
/// 이 fader는 'GuiLayer.SystemMsgBoxUi' 레이어의 바로 밑을 가린다.
/// 
/// </summary>
public class SceneFader
{
	static public void StartFadeIn(float timeout, CallbackType cb = null)
	{
		
		SfxScreenFader.GetInstance(GuiLayer.Undefined).StartFadeIn(timeout, cb);
	}

	static public bool IsFinished()
	{
		return SfxScreenFader.GetInstance(GuiLayer.Undefined).IsFinished();
	}

	static public void StartFadeOut(float timeout, CallbackType cb = null)
	{
		SfxScreenFader.GetInstance(GuiLayer.Undefined).StartFadeOut(timeout, cb);
	}

}