using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

//namespace Framework.ExNGUI
//{

// 현재는 고정 Cell만 지원
public class UIRuntimeAtlas : MonoBehaviour
{
	[Header("[아틀라스 텍스쳐 크기. 사용할 셀들을 모두 포함하는 크기여야 한다. 반드시 2의 승수]")]
	public int _renderTargetSize = 512;
	[Header("[셀의 크기. 2의 승수가 아니어도 된다]")]
	public int _cellSize = 100;
	[Header("[아틀라스로 렌더링하기 위한 쉐이더 지정]")]
	public string _shaderName = "FR Unlit/Transparent Masked";
	[Header("[마스킹 텍스쳐(옵션). 사용하는 경우 쉐이더에 '_Mask'파라메터가 있어야 한다.]")]
	public Texture2D _maskTex;
	[Header("[오버레이 텍스쳐(옵션). 사용하는 경우 쉐이더에 '_Overlay'파라메터가 있어야 한다.]")]
	public Texture2D _overlayTex;

	int _divisions;
	Material _mat;

	[Header("[렌더타겟 텍스쳐. 지정되지 않으면 'renderTargetSize'로 자동 생성된다]")]
	public RenderTexture _renderTarget;// { get; private set; }

	[System.Serializable]
	public struct Slot
	{
		public int refCnt; // 사용중인가
		public Texture tex; // Restore동작시 Atlas를 복구하기 위해 필요.
		public Rect uvRect;
	}

	[Space(5)]
	[Header("[아래 슬롯은 디버깅용. 직접 편집하지 말것.]")]
	public Slot[] _slots = null;
	int _activeCnt = 0;
	bool _renderTargetCleared = false;
	bool _renderTargetManualCreated = false;

	void Awake()
	{
		if (_renderTarget == null)
		{
			_renderTarget = new RenderTexture(_renderTargetSize, _renderTargetSize, 0, RenderTextureFormat.ARGB32);
			_renderTarget.autoGenerateMips = false;
			_renderTarget.Create();
			_renderTarget.filterMode = FilterMode.Bilinear;
			_renderTargetManualCreated = true;
		}
		else
			_renderTargetSize = _renderTarget.width;

		this.name = name;
		_divisions = _renderTargetSize / _cellSize;
		//_slots = new Slot[_divisions * _divisions];
		_activeCnt = 0;
		_slots = new Slot[_divisions * _divisions];

		Shader shader = Shader.Find(_shaderName);
		_mat = new Material(shader);
		
		if(_maskTex != null)
			_mat.SetTexture("_Mask", _maskTex);
		if (_overlayTex != null)
			_mat.SetTexture("_Overlay", _overlayTex);
	}

	private void OnDestroy()
	{
		if (_renderTargetManualCreated && _renderTarget.IsCreated())
			_renderTarget.Release();
		
	}
	public bool Register(Texture2D tex, out Rect uvRect)
	{
		uvRect = Rect.zero;

		int idx = findSlotIdx(tex);
		if (idx != -1)
		{
			_slots[idx].refCnt++;
			uvRect = _slots[idx].uvRect;
			return true;
		}

		idx = findEmptySlotIdx();
		if (idx == -1)
			return false;

		_slots[idx].tex = tex;
		_slots[idx].refCnt = 1;

		_BlitTexForSlot(tex, idx, out uvRect);

		_slots[idx].uvRect = uvRect;
		_activeCnt++;
		return true;
	}

	public void UnRegister(Texture2D tex)
	{
		int idx = findSlotIdx(tex);
		if (idx != -1)
		{
			
			_slots[idx].refCnt--;
			if (_slots[idx].refCnt == 0)
			{
				_slots[idx].tex = null;
				_activeCnt--;
			}
		}
	}

	int findSlotIdx(Texture2D tex)
	{
		for (int i = 0; i < _slots.Length; i++)
			if (_slots[i].tex == tex)
				return i;
		return -1;
	}
	int findEmptySlotIdx()
	{
		for (int i = 0; i < _slots.Length; i++)
			if (_slots[i].refCnt == 0)
				return i;
		return -1;
	}

	void OnApplicationPause(bool paused)
	{
		if (!paused)
			_RestoreTextures();
	}

	void _RestoreTextures()
	{
		_renderQ.Clear();

		for (int i = 0; i < _slots.Length; i++)
		{
			if (_slots[i].refCnt > 0 && _slots[i].tex)
			{
				Rect uvRect;
				_BlitTexForSlot(_slots[i].tex, i, out uvRect);
			}
		}
	}

	void _BlitTexForSlot(Texture tex, int slotIdx, out Rect uvRect)
	{
		float scale = (float)_cellSize / _renderTargetSize;

		int xPos = slotIdx % _divisions;
		int yPos = slotIdx / _divisions;

		uvRect = new Rect((float)xPos / _divisions, (float)yPos / _divisions, scale, scale);

		if (tex != null)
		{
			_renderQ.Add(new RenderContext() { Tex = tex, UV = uvRect });
			//_BlitTex(tex, uvRect);
		}
	}

	struct RenderContext
	{
		public Texture Tex;
		public Rect UV;
	}
	List<RenderContext> _renderQ = new List<RenderContext>();


	void OnRenderObject()
	{
		foreach (RenderContext ctx in _renderQ)
			_BlitTex(ctx.Tex, ctx.UV);

		_renderQ.Clear();
	}

	void _BlitTex(Texture tex, Rect uvRect)
	{
		tex.filterMode = FilterMode.Point;
		RenderTexture.active = _renderTarget;

		if (!_renderTargetCleared)
		{
			GL.Clear(false, true, new Color(0, 0, 0, 0f));
			_renderTargetCleared = true;
		}

		GL.PushMatrix();
		GL.LoadOrtho();

		_mat.SetTexture(@"_MainTex", tex);
		_mat.SetPass(0);

		GL.Begin(GL.QUADS);
		GL.Color(Color.white);
		GL.TexCoord2(0, 0);
		GL.Vertex3(uvRect.xMin, uvRect.yMin, 0);
		GL.TexCoord2(0, 1);
		GL.Vertex3(uvRect.xMin, uvRect.yMax, 0);
		GL.TexCoord2(1, 1);
		GL.Vertex3(uvRect.xMax, uvRect.yMax, 0);
		GL.TexCoord2(1, 0);
		GL.Vertex3(uvRect.xMax, uvRect.yMin, 0);
		GL.End();
		GL.Flush();

		GL.PopMatrix();
	}
}
//}
