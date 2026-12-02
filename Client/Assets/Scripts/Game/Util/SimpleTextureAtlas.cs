using UnityEngine;
using System.Collections;
using System;


/// <summary>
/// 런타임시 여러장의 작은 텍스쳐들을 모아 하나의 아틀라스 텍스쳐를 구성.
/// - Drawcall이 소모하는 것을 막기 위함.
/// - RenderTarget을 사용하여 동적으로 아틀라스 텍스쳐를 구성한다.
/// - 고정 사이즈만 지원한다.
/// </summary>
public class SimpleTextureAtlas
{
	int _renderTargetSize;
	int _cellSize;
	int _divisions;

	Material _mat;

	public RenderTexture _renderTarget { get; private set; }
	public string name { get; private set; }

	struct Slot
	{
		public bool used; // 사용중인가
		public Texture tex; // Restore동작시 Atlas를 복구하기 위해 필요.
		public Rect uvRect;
		public int slotKey; // 사용하지 않는 Slot을 해제시키기 위해 필요.
		public int refCnt;
	}
	Slot[] _slots = null;
	int _activeCnt = 0;
	//Texture2D _maskTex;
	
	/// <summary>
	/// SimpleTextureAtlas를 생성한다.
	/// </summary>
	/// <param name="renderTargetSize">아틀라스 텍스쳐 크기. 반드시 2의 승수</param>
	/// <param name="cellSize">셀의 크기. 2의 승수가 아니라도 된다.</param>
	public SimpleTextureAtlas(string name, int renderTargetSize, int cellSize, int method = 0, Texture2D maskTex = null)
	{
		this.name = name;
		_renderTargetSize = renderTargetSize;
		_cellSize = cellSize;
		_divisions = _renderTargetSize / cellSize;
		_slots = new Slot[_divisions * _divisions];
		_activeCnt = 0;

		Shader shader = Shader.Find(method==0 ? @"FR Unlit/Texture" : method==1 ? @"FR Unlit/Alpha Blended" : @"FR Unlit/Transparent Masked");
		_mat = new Material(shader);
		//if(maskTexPath != null)
		//{
		//	_maskTex = FrResources.Instance.Load(maskTexPath, typeof(Texture2D)) as Texture2D;
		//	_mat.SetTexture("_Mask", _maskTex);
		//}
		_mat.SetTexture("_Mask", maskTex);

		_renderTarget = new RenderTexture(_renderTargetSize, _renderTargetSize, 0, RenderTextureFormat.ARGB32);
	}

	public void Destroy()
	{
	}

	public void RegisterAndAssign(int slotKey, Texture srcTex, UITexture uiTex)
	{
		if (srcTex == null || uiTex == null)
			return;
		Rect uvRect = Rect.zero;
		if (Register(slotKey, srcTex, out uvRect))
		{
			uiTex.mainTexture = _renderTarget;
			uiTex.uvRect = uvRect;
		}
		else
		{
			// Atlas가 가득 찬 경우
			uiTex.mainTexture = srcTex;
			uiTex.uvRect = new Rect(0, 0, 1, 1);
		}
	}

	public void RegisterByIdx(int idx, Texture srcTex, out Rect uvRect)
	{
		uvRect = _slots[idx].uvRect;
		Slot slot = new Slot() { tex = srcTex, refCnt = 1, used = true };
		_BlitTexForSlot(srcTex, idx, out uvRect);
		slot.uvRect = uvRect;

		_slots[idx] = slot;
	}

	public bool Register(int slotKey, Texture srcTex, out Rect uvRect)
	{
		uvRect = Rect.zero;

		//if (srcTex == null)
		//	return false;

		// 빈슬롯을 찾아 등록하고 텍스쳐도 RenderTarget의 해당 지점에 복사.
		int emptySlot = -1;
		for (int i = 0; i < _slots.Length; i++)
		{
			if (_slots[i].used)
			{
				if (_slots[i].slotKey == slotKey)
				{
					uvRect = _slots[i].uvRect;
					_slots[i].refCnt++;
#if UNITY_EDITOR
					//Debug.Log("Atlas[" + name + "] Register. activeCnt: " + _activeCnt);
#endif
					return true;
				}
				else
					continue;
			}

			// 빈슬롯 찾음.
			if(emptySlot == -1)
				emptySlot = i;
		}

		if(emptySlot != -1)
		{
			Slot slot = new Slot() { tex = srcTex, slotKey = slotKey, refCnt = 1, used = true };
			
			_BlitTexForSlot(srcTex, emptySlot, out uvRect);
			slot.uvRect = uvRect;

			_slots[emptySlot] = slot;
			_activeCnt++;
#if UNITY_EDITOR
			//Debug.Log("Atlas[" + name + "] Register. activeCnt: " + _activeCnt);
#endif
			return true;
		}
#if UNITY_EDITOR
		Debug.LogWarning("Atlas[" + name + "] is full.");
#endif
		return false;
	}

	public void Unregister(int key)
	{
		for (int i = 0; i < _slots.Length; i++)
		{
			if (_slots[i].used && _slots[i].slotKey == key)
			{
				_slots[i].refCnt--;
				if (_slots[i].refCnt <= 0)
				{
					_slots[i].tex = null;
					_slots[i].used = false;
					_activeCnt--;
				}
#if UNITY_EDITOR
				//Debug.Log("Atlas[" + name + "] Unregister. activeCnt: " + _activeCnt);
#endif
				break;
			}
		}
	}

	void OnApplicationPause(bool paused)
	{
		if (!paused)
			_RestoreTextures();
	}

	void _RestoreTextures()
	{
		for (int i = 0; i < _slots.Length; i++)
		{
			if (_slots[i].used && _slots[i].tex)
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

		if(tex != null)
			_BlitTex(tex, uvRect);
	}

	void _BlitTex(Texture tex, Rect uvRect)
	{
		RenderTexture.active = _renderTarget;
		GL.PushMatrix();
		GL.LoadOrtho();
		_mat.SetTexture(@"_MainTex", tex);
		_mat.SetPass(0);

		GL.Begin(GL.QUADS);
		GL.TexCoord2(0, 0);
		GL.Vertex3(uvRect.xMin, uvRect.yMin, 0);
		GL.TexCoord2(0, 1);
		GL.Vertex3(uvRect.xMin, uvRect.yMax, 0);
		GL.TexCoord2(1, 1);
		GL.Vertex3(uvRect.xMax, uvRect.yMax, 0);
		GL.TexCoord2(1, 0);
		GL.Vertex3(uvRect.xMax, uvRect.yMin, 0);
		GL.End();

		GL.PopMatrix();
	}
}
