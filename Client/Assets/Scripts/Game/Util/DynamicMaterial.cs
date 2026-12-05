using UnityEngine;
using System.Collections;
#if UNITY_EDITOR
using UnityEditor;
#endif

[System.Serializable]
public struct UVAnimDef
{
	public Vector2 speed;
	public string[] properties;
}

public struct TexSTDef
{
	public Vector4 origin;
	public Vector4 speed;
	public string property;
}

[ExecuteInEditMode]
public class DynamicMaterial : MonoBehaviour
{
	[System.Serializable]
	public struct UVAnim2Property
	{
		public Vector2 tiling;
		public Vector2 speed;
		public string[] properties;
	}

	[System.Serializable]
	public struct ColorProperty
	{
		public Color color;
		public string[] properties;
	}

	public Material _material;
	//public Vector2 _speed = Vector2.zero;
	public UVAnimDef[] _uvAnims = new UVAnimDef[0];
	public UVAnim2Property[] _uvAnims2 = new UVAnim2Property[0];
	public ColorProperty[] _color = new ColorProperty[0];
	//public TexSTDef[] _TexSTDefs = new TexSTDef[0];

	Material _mtrlInst = null;
	//Shader _shader = null;

	public int _renderQueue = -1;
	public bool _useUnscaledTime = false;
	public bool _inheritPanelAlpha = false;

	public Material materialInstance { get { return _mtrlInst; } }

	UIPanel _parentPanel = null;

	void Awake()
	{
		if (_material != null)
		{
			_mtrlInst = new Material(_material);
			_mtrlInst.name = _material.name + @"[By DyamicMaterial]";
			if(_renderQueue != -1)
				_mtrlInst.renderQueue = _renderQueue;
			//_shader = _mtrlInst.shader;
			
		}
	}

	void Start () {
	
	}

	void OnEnable()
	{
#if UNITY_EDITOR
		if(!Application.isPlaying)
			EditorApplication.update += UpdateInEditMode;
#endif
	}
	void OnDisable()
	{
#if UNITY_EDITOR
		if (!Application.isPlaying)
			EditorApplication.update -= UpdateInEditMode;
#endif
	}

	[ContextMenu("Execute")]
	public void Execute()
	{
		if (_mtrlInst != null)
			NGUITools.Destroy(_mtrlInst);
		if (_material != null) {
			_mtrlInst = new Material(_material);
			_mtrlInst.name = _material.name + @"[By DyamicMaterial]";
			if (_renderQueue != -1)
				_mtrlInst.renderQueue = _renderQueue;
		}

		UseDynamicMaterial[] use = GameObject.FindObjectsByType<UseDynamicMaterial>(UnityEngine.FindObjectsSortMode.InstanceID);
		for (int i = 0; i < use.Length; i++)
		{
			if (use[i]._dynMtrl == this)
				use[i].Reset();
		}
	}

	void Update()
	{
		if(Application.isPlaying)
			OnUpdate(_useUnscaledTime ? Time.unscaledTime : Time.time);

		if(_inheritPanelAlpha)
		{
			if(_parentPanel == null)
				_parentPanel = NGUITools.FindInParents<UIPanel>(gameObject);

			if (_parentPanel != null)
			{
				for (int i = 0; i < _color.Length; i++)
					_color[i].color.a = _parentPanel.alpha;
			}
		}
	}

#if UNITY_EDITOR
	void UpdateInEditMode()
	{
		if (!Application.isPlaying)
			OnUpdate((float)EditorApplication.timeSinceStartup);
	}
#endif

	void OnUpdate(float globalTime)
	{
		if (_mtrlInst != null)
		{
			if (_uvAnims != null)
			{
				for (int i = 0; i < _uvAnims.Length; i++)
				{
					UVAnimDef def = _uvAnims[i];

					Vector2 offset = Vector2.zero;
					offset.x = (globalTime * def.speed.x) % 1.0f;
					offset.y = (globalTime * def.speed.y) % 1.0f;

					for (int p = 0; p < def.properties.Length; p++)
					{
						if (!string.IsNullOrEmpty(def.properties[p]))
							_mtrlInst.SetTextureOffset(def.properties[p], offset);
					}
				}
			}
			if (_uvAnims2 != null)
			{
				for (int i = 0; i < _uvAnims2.Length; i++)
				{
					UVAnim2Property def = _uvAnims2[i];

					Vector4 st = Vector4.zero;
					st.x = def.tiling.x;
					st.y = def.tiling.y;
					st.z = (globalTime * def.speed.x) % 1.0f;
					st.w = (globalTime * def.speed.y) % 1.0f;

					for (int p = 0; p < def.properties.Length; p++)
					{
						if (!string.IsNullOrEmpty(def.properties[p]))
							_mtrlInst.SetVector(def.properties[p], st);
					}
				}
			}
			if (_color != null)
			{
				for (int i = 0; i < _uvAnims2.Length; i++)
				{
					ColorProperty def = _color[i];

					for (int p = 0; p < def.properties.Length; p++)
					{
						if (!string.IsNullOrEmpty(def.properties[p]))
							_mtrlInst.SetColor(def.properties[p], def.color);
					}
				}
			}
		}
	}

	void OnDestroy()
	{
		if (_mtrlInst != null)
		{
			NGUITools.Destroy(_mtrlInst);
			_mtrlInst = null;
		}
	}
}
