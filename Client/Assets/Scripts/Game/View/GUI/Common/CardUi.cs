using HoldemLogic;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CardUi : MonoBehaviour
{
	public UILabel _number;
	public UILabel _suit;
	public UILabel _bigSuit;
	//--public UISprite _picture;
	public UISprite _highlight;
	public UISprite _faceSp;
	public string _frontFaceSpName;
	public string _backFaceSpName;

	public CardId CardId { get; private set; }

	float _alpha = 1;
	Color _color = Color.white;
	float _heading = float.MinValue;
	float _yAngle = float.MinValue;

	public float Alpha
	{
		get { return _alpha; }
		set { _alpha = value; GetComponent<UIWidget>().alpha = _alpha; }
	}

	
	public float Heading
	{
		get { if (_heading == float.MinValue) _heading = transform.rotation.eulerAngles.z; return _heading; }
		set { _heading = value; transform.rotation = Quaternion.Euler(new Vector3(0, 0, _heading)); }
	}

	public float YAngle
	{
		get { if (_yAngle == float.MinValue) _yAngle = transform.rotation.eulerAngles.y; return _yAngle; }
		set { _yAngle = value; transform.rotation = Quaternion.Euler(new Vector3(0, _yAngle, 0)); }
	}

	public Color Color
	{
		get { return _color;  }
		set { _color = value;
			GetComponent<UIWidget>().color = value;
			//--_picture.color = value;
		}
	}

	public void Setup(CardId cardId, bool highlight = false)
	{
		this.CardId = cardId;

		if (this.CardId == CardId.Invalid)
		{
			_number.text = string.Empty;
			_suit.text = string.Empty;
			_bigSuit.text = string.Empty;
			//--_picture.enabled = false;
			_faceSp.spriteName = _backFaceSpName;
			return;
		}
		_faceSp.color = Color.white;
		_faceSp.spriteName = _frontFaceSpName;

		switch (cardId.Rank)
		{
			case CardRankType.Ace:
				_number.text = "A"; break;
			case CardRankType.Jack:
				_number.text = "J"; break;
			case CardRankType.Queen:
				_number.text = "Q"; break;
			case CardRankType.King:
				_number.text = "K"; break;
			default:
				_number.text = (cardId.RankInt+2).ToString(); break;
		}
		
		Color color = Color.black;
		switch (cardId.Suit)
		{
			case CardSuitType.Spade:
				_bigSuit.text = _suit.text = "♠";
				color = Color.black;
				break;
			case CardSuitType.Club:
				_bigSuit.text = _suit.text = "♣";
				color = Color.black;
				break;
			case CardSuitType.Heart:
				_bigSuit.text = _suit.text = "♥";
				color = Color.red;
				break;
			case CardSuitType.Diamond:
				_bigSuit.text = _suit.text = "◆";
				color = Color.red;
				break;
			default:
				_bigSuit.text = _suit.text = "?";
				break;
		}
		_suit.color = color;
		_bigSuit.color = color;
		_number.color = color;

		//bool usePicture = (cardId.Rank == CardRankType.Jack || cardId.Rank == CardRankType.Queen || cardId.Rank == CardRankType.King);
		_bigSuit.enabled = true;// !usePicture;
		//--_picture.enabled = usePicture;
		//if (usePicture)
		//{
		//	switch(cardId.Rank)
		//	{
		//		case CardRankType.Jack:
		//			_picture.spriteName = "CardPicture_Jack";
		//			break;
		//		case CardRankType.Queen:
		//			_picture.spriteName = "CardPicture_Queen";
		//			break;
		//		case CardRankType.King:
		//			_picture.spriteName = "CardPicture_King";
		//			break;
		//	}
		//}

		_highlight.gameObject.SetActive(highlight);
	}

	public void SetDarken()
	{
		_faceSp.color = toDarkColor(_faceSp.color);
		_suit.color = toDarkColor(_suit.color);
		_bigSuit.color = toDarkColor(_bigSuit.color);
		_number.color = toDarkColor(_number.color);
	}
	public void SetLighten()
	{
		Setup(this.CardId);
		_faceSp.color = Color.white;
	}

	Color toDarkColor(Color color)
	{
		return new Color(color.r * 0.5f, color.g * 0.5f, color.b * 0.5f);
	}

	public void SetHighlight(bool state)
	{
		_highlight.gameObject.SetActive(state);
	}

	public void IncDepth(int more)
	{
		UIWidget[] widgets = GetComponentsInChildren<UIWidget>(true);

		for (int i = 0; i < widgets.Length; i++)
			widgets[i].depth = widgets[i].depth + more;
	}
}
