using UnityEngine;
using System.Collections;

[ExecuteInEditMode]
public class SfxShaderChange : MonoBehaviour
{
	[SerializeField]
	Shader[] m_altShaders = null; // alternative shaders. 실시간 쉐이더 변경용

	[SerializeField]
	int m_altShaderIndex = 0; // 0이면 이전의 쉐이더, 1이상 이면 m_altShaders의 인덱스 + 1을 의미한다

	public float m_shaderIndexAnim = 0; // 애니메이션에서 컨트롤 가능하게 끔 함.

	Material m_origMaterial = null; // 원래의 material 기억
	Material m_newMaterial = null;

	public Shader[] altShaders
	{
		get { return m_altShaders; }
		set
		{
			m_altShaders = value;
			_TryChangeShader();
		}
	}
	public int altShaderIndex
	{
		get { return m_altShaderIndex; }
		set
		{
			if (m_altShaderIndex == value)
				return;
			m_altShaderIndex = value;
			m_shaderIndexAnim = m_altShaderIndex;
			_TryChangeShader();
		}
	}

	void _TryChangeShader()
	{
		if (!m_origMaterial)
			_SaveOrigMaterial();

		UIWidget w = gameObject.GetComponent<UIWidget>();
		if (!w)
			return;
		FrDebug.Log("TryChangeShader:" + m_altShaderIndex);
		if (m_altShaderIndex == 0)
		{
			if (m_origMaterial)
				w.material = m_origMaterial;
		}
		else
		{
			int arrayIndex = m_altShaderIndex - 1;
			FrDebug.Log("1");
			if (arrayIndex < m_altShaders.Length)
			{
				FrDebug.Log("2");
				Shader shader = m_altShaders[arrayIndex];
				FrDebug.Log(shader.name);
				Texture prevTex = w.material ? w.material.mainTexture : null;
				m_newMaterial = new Material(shader);
				m_newMaterial.mainTexture = prevTex;
				w.material = m_newMaterial;
				FrDebug.Log("new material:" + w.material.name);
			}
			else
			{
				w.material = m_origMaterial;
				m_newMaterial = null;
				FrDebug.Log("new material:" + w.material.name);
			}
		}
	}

	void _SaveOrigMaterial()
	{
		UIWidget w = gameObject.GetComponent<UIWidget>();
		if (!w)
		{
			m_origMaterial = null;
			return;
		}
		m_origMaterial = w.material;
	}

	void Awake()
	{
		m_shaderIndexAnim = m_altShaderIndex;
	}

	void Start()
	{
		FrDebug.Log("start:" + m_altShaderIndex);
		_TryChangeShader();
	}

	void Update()
	{
		
		if (Application.isPlaying)
		{
			OnUpdate();

			
		}
	}

	
#if UNITY_EDITOR
	void UpdateInEditMode()
	{
		OnUpdate();
	}
#endif

	void OnUpdate()
	{
		UIWidget w = gameObject.GetComponent<UIWidget>();
		if (w && m_newMaterial)
		{
			if (w.material)
			{
				if (w.material.mainTexture != m_newMaterial.mainTexture)
					m_origMaterial = w.material;

				if (w.material.mainTexture == m_newMaterial.mainTexture && w.material != m_newMaterial)
				{
					FrDebug.Log("force set new material");
					w.material = m_newMaterial;
				}
			}
			else
			{
				m_origMaterial = null;
			}

			
			//FrDebug.Log("now mtrl:" + w.material.name);
		}

		if (!_IsFloatShaderIndexChanged())
			return;
		if (w)
			SetWidgetDirtyFlag(w);
	}

	bool _IsFloatShaderIndexChanged()
	{
		// Animation에서 변경한 float값 디텍팅.
		int currShaderCount = 1 + (m_altShaders==null ? 0 : m_altShaders.Length);
		int intIndex = Mathf.Min((int)m_shaderIndexAnim, currShaderCount);
		if (m_altShaderIndex != intIndex)
		{
			FrDebug.Log("_IsFloatShaderIndexChanged");
			altShaderIndex = intIndex;
			return true;
		}
		return false;
	}

	void SetWidgetDirtyFlag(UIWidget w)
	{
		// 트릭. mChanged를 true로 할 방법이 없으므로 이렇게 해결.
		UIWidget.Pivot savedPivot = w.pivot;
		w.pivot = (savedPivot == UIWidget.Pivot.TopLeft) ? UIWidget.Pivot.Right : UIWidget.Pivot.TopLeft;
		w.pivot = savedPivot;
	}

}
