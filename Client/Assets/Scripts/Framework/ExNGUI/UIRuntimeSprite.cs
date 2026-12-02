using UnityEngine;
using System.Collections;

/// <summary>
/// UITexture에 SimpleTextureAtlas와 연동하기 위한 기능을 추가한 것.
/// 원본 Texture를 출력하는 대신 원본 Texture가 패킹된 Atlas텍스쳐의 특정 UV를 그리게 된다.
/// </summary>
public class UIRuntimeSprite : UITexture
{
	public UIRuntimeAtlas _atlas;
	//int _spriteKey = Invalid.id;

	Texture2D _sourceTexture;

	public UIRuntimeAtlas RuntimeAtlas
	{
		get { return _atlas; }
		set { _atlas = value;  }
	}


	public void SetSourceTexture(Texture2D tex)
	{
		if (_sourceTexture == tex)
			return;
		
		if (_sourceTexture != null)
			_atlas.UnRegister(_sourceTexture);

		_sourceTexture = tex;

		if (_sourceTexture == null)
			return;

		Rect uvRect = Rect.zero;
		if (_atlas.Register(_sourceTexture, out uvRect))
		{
			base.mainTexture = _atlas._renderTarget;
			base.uvRect = uvRect;
		}
		else
		{
			base.mainTexture = _sourceTexture;
			base.uvRect = new Rect(0, 0, 1, 1);
		}
	}

	void ClearSourceTexture()
	{
		if (_sourceTexture != null)
			_atlas.UnRegister(_sourceTexture);
		_sourceTexture = null;
	}

	protected override void OnDisable()
	{
		// 다른 활성 RuntimeSprite들에게 최대한 양보하기 위해 등록해제.
		if (_sourceTexture != null)
			_atlas.UnRegister(_sourceTexture);

		base.OnDisable();
	}
	protected override void OnEnable()
	{
		if (_sourceTexture != null)
		{
			// Disable시에 해제 했으니 다시 복원한다.
			Rect uvRect = Rect.zero;
			if (_atlas.Register(_sourceTexture, out uvRect))
			{
				base.mainTexture = _atlas._renderTarget;
				base.uvRect = uvRect;
			}
		}
		base.OnEnable();
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();

		if (_sourceTexture != null)
			_atlas.UnRegister(_sourceTexture);
	}
}
