using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

[ExecuteInEditMode]
[AddComponentMenu("NGUI/Custom/Sfx Digit Board")]
public class SfxDigitBoard : UIWidget
{
	// 지정된 숫자값
	[SerializeField]
	long m_number = 0;

	long m_lastNumber = long.MinValue;

	// 와인딩 모드시 m_number를 향해 증가되고 있는 숫자값. 이 값은 정수로 캐스팅되어 화면에 출력된다.
	float m_windingNumber = 0;
	const long kMaxAvailableNumber = 100000000;

	// 와인딩 모드 (숫자 증가 연출용)
	[SerializeField]
	bool m_isWindingMode = false;

	// 와인딩 모드에서 숫자가 지정될 때마다 0부터 증가할 것인가
	[SerializeField]
	bool m_startFromZero = true;

	// 증가 속도. 초당 증가할 값
	[SerializeField]
	float m_windingSpeed = 1;

	// 번호 스프라이트 아틀라스
	[SerializeField]
	UIAtlas m_atlas;

	// 사용할 숫자 스프라이트 세트의 공통 prefix를 지정한다
	[SerializeField]
	string m_digitSpriteNamePrefix = string.Empty;

	// 숫자열 앞에 보여줄 스프라이트
	[SerializeField]
	string m_captionSpriteName = string.Empty;

	// 숫자 증가시 루프 사운드 효과
	[SerializeField]
	AudioClip m_windingAudioClip;

	// winding delay. enable된 후 이 시간 후에 winding이 시작된다. 애니메이션에 의해 초기값이 눈에 띄지 않을 때 사용.
	[SerializeField]
	float m_windingDelayTime = 0;

	[SerializeField]
	float m_gap = 0.0f; // relativeSize.y에 대한 비율. 음수값을 지정하여 숫자사이의 간격을 줄이기 위함

	protected List<UISpriteData> m_sprites = new List<UISpriteData>();

	protected Rect m_uvBounds; // m_sprites들의 bounds를 모두 포함하는 rectangle. 픽셀값.

	protected bool m_hasCapSprite;
	protected float m_capSpriteWidthRate; // 전체 width중 caption스프라이트의 width

	bool m_needRebuildContent = true;
	bool m_isMinus = false;

	float m_localTime = 0;

	public UIAtlas atlas
	{
		get
		{
			return m_atlas;
		}
		set
		{
			if (m_atlas != value)
			{
				m_atlas = value;
				m_needRebuildContent = true;
				m_sprites.Clear();

				material = (m_atlas != null) ? m_atlas.spriteMaterial : null;

				_RebuildContent();
			}
		}
	}

	public AudioClip windingAudioClip
	{
		get { return m_windingAudioClip; }
		set { m_windingAudioClip = value; }
	}

	protected override void OnInit()
	{
		if (m_isWindingMode && m_startFromZero)
			m_windingNumber = 0;
		base.OnInit();
	}

	protected override void OnDisable()
	{
		material = null;
		base.OnDisable();
	}

	override protected void OnDestroy()
	{
		StopAudio();

		if (panel != null)
		{
			panel.RemoveWidget(this);
			panel = null;
		}
	}

	void StopAudio()
	{
	}

	void _RebuildContent()
	{
		m_sprites.Clear();
		m_hasCapSprite = false;
		m_capSpriteWidthRate = 0f;

		if (m_atlas == null || material == null)
			return;

		List<string> names = _BuildSpriteNames();
		_BuildSprites(names);
		_UpdateUVBounds();
		m_lastNumber = m_number;
		m_needRebuildContent = false;
		mChanged = true;
	}

	List<string> _BuildSpriteNames()
	{
		List<string> names = new List<string>();

		long n = m_isWindingMode ? (long)m_windingNumber : m_number;

		for (int i = 0; i < 100; i++)
		{

			long digit = n % 10;
			names.Insert(0, m_digitSpriteNamePrefix + digit.ToString());
			//FrDebug.Log("BuildSpriteName:" + m_digitSpriteNamePrefix + digit.ToString());
			if (n < 10)
				break;
			n = n / 10;
		}

		if (m_isMinus == true)
		{
			names.Insert(0, string.Format(@"{0}{1}", m_digitSpriteNamePrefix, @"-"));
		}

		if (m_captionSpriteName != @"None")
		{
			names.Insert(0, m_captionSpriteName);
			m_hasCapSprite = true;
		}

		return names;
	}

	void _BuildSprites(List<string> names)
	{
		m_sprites.Clear();
		for (int i = 0; i < names.Count; i++)
		{
			string s = names[i];
			m_sprites.Add(m_atlas.GetSprite(s));
		}
	}

	void _UpdateUVBounds()
	{
		float w = 0;
		float h = 0;
		m_capSpriteWidthRate = 0;

		float capWidth = 0;
		for (int i = 0; i < m_sprites.Count; i++)
		{
			UISpriteData s = m_sprites[i];
			if(s==null)
				continue;

			w += s.width;
			if (m_hasCapSprite && i == 0)
				capWidth = s.width;

			h = Mathf.Max(h, s.height);
		}
		m_capSpriteWidthRate = capWidth / w;

		mWidth = (int)w;
		mHeight = (int)h;

		m_uvBounds = new Rect(0, 0, w, h);
		m_uvBounds = NGUIMath.ConvertToPixels(m_uvBounds, mainTexture.width, mainTexture.height, true);

//		if (m_atlas.mCoordinates == UIAtlas.Coordinates.TexCoords)
//		{
//		    Texture tex = mainTexture;
//		    m_uvBounds = NGUIMath.ConvertToPixels(m_uvBounds, tex.width, tex.height, true);
//		}
	}

	public string captionSpriteName { get { return m_captionSpriteName; } set { m_captionSpriteName = value; _RebuildContent(); } }

	public long number
	{
		get
		{
			if(m_isMinus == true)
			{
				return m_number * -1;
			}
			return m_number;
		}
		set
		{
//			RbDebug.Assert(value <= kMaxAvailableNumber, "Warning : num very high. MaxAvailableNum 100000000. value : " + value);
			if (m_startFromZero)
				m_windingNumber = 0;
			CheckMinus(value);
			m_number = Math.Abs(value);
			m_localTime = 0;
			_RebuildContent();
		}
	}

	public bool isEndWinding
	{
		get
		{
			return (m_number == (long)m_windingNumber);
		}
	}

	// 와인딩 모드에서 숫자가 지정될 때마다 0부터 증가할 것인가
	public bool startFromZero { get { return m_startFromZero; } set { m_startFromZero = value; } }

	// 와인딩 모드 (숫자 증가 연출용)
	public bool windingMode { get { return m_isWindingMode; } set { m_isWindingMode = value; if(m_startFromZero) m_windingNumber = 0; _RebuildContent(); } }

	// 증가 속도. 초당 증가할 값
	public float windingSpeed { get { return m_windingSpeed; } set { m_windingSpeed = value; } }

	// winding delay. enable된 후 이 시간 후에 winding이 시작된다. 애니메이션에 의해 초기값이 눈에 띄지 않을 때 사용.
	public float windingDelayTime { get { return m_windingDelayTime; } set { m_windingDelayTime = value; } }

	// 숫자 간의 간격을 조절한다
	public float gap { get { return m_gap; } set { m_gap = value; _RebuildContent(); } }

	// 와인딩 모드에 상관없이 입력값으로 즉시 갱신된다
	public void SetNumber(long num)
	{
		//RbDebug.Assert(num <= kMaxAvailableNumber, "Warning : num very high. MaxAvailableNum 100000000. Num : " + num);
		CheckMinus(num);
		m_number = Math.Abs(num);
		m_windingNumber = m_number;
		m_localTime = 0;

		if (windingMode == false)
		{
			//
			StopAudio();
		}
	}

	// 와인딩 모드로 숫자를 지정한다. num x basicSpeed 값이 maxTimeout값 미만라면 basicSpeed로 값이 증가, 이상이라면 maxTimeout을 이용하며
	// 스피드 모드대신 timeout모드로 증가된다.
	public void SetNumberWindingSmart(long num, float basicSpeed, float maxTimeout)
	{
		float timeout = Math.Abs(num) * basicSpeed;
		timeout = Math.Min(maxTimeout, timeout);
		SetNumberWinding(num, timeout);
	}

	// 와인딩 모드로 숫자와 타임아웃값을 지정한다
	public void SetNumberWinding(long num, float windingTimeout)
	{
		long temp = Math.Abs(num);
		float delta = m_startFromZero ? (float)temp : Mathf.Abs(m_windingNumber - (float)temp);

		// 목표값까지의 타임아웃값을 스피드로 변환
		float windingSpeed = delta / Mathf.Max(windingTimeout, 0.001f);

		SetNumberWindingWithSpeed(num, windingSpeed);
	}

	// 와인딩 모드로 정수값과 속도를 지정한다
	public void SetNumberWindingWithSpeed(long num, float windingSpeed)
	{
		//RbDebug.Assert(num <= kMaxAvailableNumber, "Warning : num very high. MaxAvailableNum 100000000. Num : " + num);
		m_isWindingMode = true;
		CheckMinus(num);
		m_number = Math.Abs(num);
		if (m_startFromZero)
			m_windingNumber = 0;
		m_windingSpeed = windingSpeed;
		m_localTime = 0;
		_RebuildContent();
	}

	// 사용할 숫자 스프라이트 세트의 공통 prefix를 지정한다
	public string digitSpriteNamePrefix { get { return m_digitSpriteNamePrefix; } set { m_digitSpriteNamePrefix = value; _RebuildContent(); } }

	public override Material material
	{
		get
		{
			Material mat = base.material;

			if (mat == null)
			{
				mat = (m_atlas != null) ? m_atlas.spriteMaterial : null;
				material = mat;
				_RebuildContent();
			}
			return mat;
		}
	}

//	override public void MakePixelPerfect()
//	{
//		Texture tex = mainTexture;
//		Vector3 scale = cachedTransform.localScale;
//
//		if (tex != null && m_sprites.Count > 0 && m_sprites[0] != null)
//		{
//			//UIAtlas.Sprite sprite = m_sprites[0];
//
//			if (m_needRebuildContent)
//				_RebuildContent();
//
//			//float widthSum = 0;
//
//			//foreach (UIAtlas.Sprite s in m_sprites)
//			//{
//			//    if (s == null)
//			//        continue;
//
//			//    //Rect rect = NGUIMath.ConvertToPixels(s.outer, tex.width, tex.height, true);
//			//    Rect rect = s.outer;
//			//    widthSum += rect.width;
//			//}
//			//if (widthSum == 0)
//			//    widthSum = 100;
//
//			float pixelSize = atlas.pixelSize;
//			//scale.x = Mathf.RoundToInt(m_uvBounds.height * pixelSize);
//
//			int x = Mathf.RoundToInt(atlas.pixelSize * (sp.width + sp.paddingLeft + sp.paddingRight));
//			int y = Mathf.RoundToInt(atlas.pixelSize * (sp.height + sp.paddingTop + sp.paddingBottom));
//
//			scale.x = Mathf.RoundToInt(m_atlasm_uvBounds.height * pixelSize);
//			scale.y = scale.x;
//			scale.z = 1f;
//			cachedTransform.localScale = scale;
//		}
//
//		int width = Mathf.RoundToInt(scale.x);
//		int height = Mathf.RoundToInt(scale.y);
//
//		Vector3 pos = cachedTransform.localPosition;
//		pos.z = Mathf.RoundToInt(pos.z);
//
//		if (width % 2 == 1 && (pivot == Pivot.Top || pivot == Pivot.Center || pivot == Pivot.Bottom))
//		{
//			pos.x = Mathf.Floor(pos.x) + 0.5f;
//		}
//		else
//		{
//			pos.x = Mathf.Round(pos.x);
//		}
//
//		if (height % 2 == 1 && (pivot == Pivot.Left || pivot == Pivot.Center || pivot == Pivot.Right))
//		{
//			pos.y = Mathf.Ceil(pos.y) - 0.5f;
//		}
//		else
//		{
//			pos.y = Mathf.Round(pos.y);
//		}
//
//		cachedTransform.localPosition = pos;
//	}

	protected override void OnStart()
	{
		if (m_atlas != null)
		{
			//UpdateUVs(true);
			_RebuildContent();
		}
	}

	protected override void OnUpdate()
	{
		if (m_isWindingMode)
		{
			m_localTime += Time.deltaTime;

			if (m_localTime >= m_windingDelayTime)
				updateWinding();
			return;
		}

		if (m_lastNumber != m_number || m_needRebuildContent)
		{
			_RebuildContent();
		}
		//_RebuildContent();

		base.OnUpdate();
	}

	bool updateWinding()
	{
		//// winding 루프 사운드
		if (m_number == (int)m_windingNumber)
		{
//			if (ClientViewConst._soundMgrCtrl != null &&
//				ClientViewConst._soundMgrCtrl._effectloopSound2)
//			{
//				ClientViewConst._soundMgrCtrl.StopLoopEffectSound2();
//			}
		}
		else
		{
//			if (m_windingAudioClip && Application.isPlaying)
//				ClientViewConst._soundMgrCtrl.PlayLoopEffectSound2(m_windingAudioClip);
		}

		//// 숫자 증가
		if (m_lastNumber != (int)m_windingNumber || m_number != (int)m_windingNumber || m_needRebuildContent)
		{
			bool increase = (float)m_number >= m_windingNumber ? true : false;
			float deltaNumber = m_windingSpeed * Time.deltaTime;
			if (increase)
			{
				m_windingNumber = m_windingNumber + deltaNumber;
				if (m_windingNumber > m_number)
					m_windingNumber = m_number;
			}
			else
			{
				m_windingNumber = m_windingNumber - deltaNumber;
				if (m_windingNumber < m_number)
					m_windingNumber = m_number;
			}

			_RebuildContent();
			return true;
		}
		return false;
	}

	void CheckMinus(long number)
	{
		if (number < 0)
		{
			m_isMinus = true;
		}
		else
		{
			m_isMinus = false;
		}
	}

	/// <summary>
	/// 스프라이트들의 높이를 한변으로 하는 정사각형을 scale기준값으로 함. 따라서 y는 항상 1, x는 스프라이트들의 높이에 대한 너비 비율
	/// </summary>
//	public override Vector2 relativeSize
//	{
//		get
//		{
//			if (m_uvBounds.height == 0)
//				return Vector2.one;
//
//			float width = m_uvBounds.width;
//
//			// m_gap에 의해 width가 증가한다. (srite1 + gap + sprite2 + gap + ... + sprite10)
//			if (m_hasCapSprite)
//			{
//				// 캡션이 있으면 gap은 sprite개수 - 1 만큼 존재
//				if (m_sprites.Count > 0)
//				{
//					float capWidth = width * m_capSpriteWidthRate;
//					float digitsWidth = width * (1f - m_capSpriteWidthRate);
//
//					// gap은 digit sprite개수만큼 존재
//					int digitCount = m_sprites.Count - 1;
//					digitsWidth *= (digitCount + (digitCount * m_gap)) / digitCount;
//					width = capWidth + digitsWidth;
//				}
//			}
//			else
//			{
//				// gap은 sprite개수 - 1 만큼 존재
//				if (m_sprites.Count > 0)
//					width *= (m_sprites.Count + (m_sprites.Count - 1) * m_gap) / m_sprites.Count;
//			}
//
//			float x = width / m_uvBounds.height;
//
//			x = Math.Max(0.0f, x);//x + (m_sprites.Count-1) * x * m_gap);
//
//			return new Vector2(x, 1);
//		}
//	}

	override public void OnFill(List<Vector3> verts, List<Vector2> uvs, List<Color> cols)
	{
		if (m_uvBounds.width == 0 || m_uvBounds.height == 0)
			return;

		//FrDebug.Log("OnFill - sprite: " + m_sprites.Count + " relSize:" + relativeSize);
		float xPos = 0;
		float scaleDown = 1f / m_uvBounds.height;

		Texture tex = mainTexture;

		for(int i=0; i<m_sprites.Count; i++)
		{
			UISpriteData s = m_sprites[i];
			if (s == null)
				continue;
			Rect uv = new Rect(s.x, s.y, s.width, s.height);
//			Rect uv = uvPixel;
//			if (m_atlas.coordinates == UIAtlas.Coordinates.Pixels)
			uv = NGUIMath.ConvertToTexCoords(uv, tex.width, tex.height);
//			else
//				uvPixel = NGUIMath.ConvertToPixels(uvPixel, tex.width, tex.height, true);
			Vector2 uv0 = new Vector2(uv.xMin, uv.yMin);
			Vector2 uv1 = new Vector2(uv.xMax, uv.yMax);

			float width = s.width * scaleDown;
			if(i!=0)
				xPos += m_gap * width;
			verts.Add(new Vector3(xPos + width, 0f, 0f));
			verts.Add(new Vector3(xPos + width, -1f, 0f));
			verts.Add(new Vector3(xPos, -1f, 0f));
			verts.Add(new Vector3(xPos, 0f, 0f));

			uvs.Add(uv1);
			uvs.Add(new Vector2(uv1.x, uv0.y));
			uvs.Add(uv0);
			uvs.Add(new Vector2(uv0.x, uv1.y));

			cols.Add(color);
			cols.Add(color);
			cols.Add(color);
			cols.Add(color);

			xPos += width;
		}
	}

}