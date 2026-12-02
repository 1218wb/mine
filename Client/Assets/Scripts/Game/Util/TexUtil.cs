using UnityEngine;
using System.Collections;

public class TexUtil
{
	//static public int NOT_DEFINED = -1;

	//static public UIAtlas LoadAtlas(string resName)
	//{
	//	UIAtlas atlas = Object.Instantiate(Resources.Load(resName)) as UIAtlas;
	//	return atlas;
	//}
	//static public UITexture LoadTexture(UIWindow parent, string resName, int x, int y, int width, int height, UIWidget.Pivot pivot)
	//{
	//	UITexture w = NGUITools.AddWidget<UITexture>(parent.gameObject);
	//	w.mainTexture = Resources.Load(resName, typeof(Texture)) as Texture;
	//	w.name = "texSample";

	//	w.pivot = pivot;
	//	if (w.mainTexture)
	//	{
	//		w.width = (width == TexUtil.NOT_DEFINED) ? w.mainTexture.width : width;
	//		w.height = (height == TexUtil.NOT_DEFINED) ? w.mainTexture.height: height;
	//	}
	//	w.transform.localPosition = new Vector3(x, y, 0);
	//	return w;
	//}
	//static public UISprite LoadSprite(UIAtlas atlas, string spriteName, int x, int y, int width, int height, UIWidget.Pivot pivot)
	//{
	//	GameObject go = new GameObject();
	//	go.transform.localPosition = new Vector3(x, y, 0);

	//	UISprite w = NGUITools.AddWidget<UISprite>(go);
	//	w.name = "spSample";
	//	w.atlas = atlas;
	//	w.spriteName = spriteName;

	//	if (w.atlas != null && !string.IsNullOrEmpty(w.spriteName))
	//	{
	//		UISpriteData sp = w.atlas.GetSprite(w.spriteName);
	//		if (sp != null && sp.hasBorder)
	//			w.type = UISprite.Type.Sliced;
	//	}

	//	w.pivot = pivot;
	//	w.width = width;
	//	w.height = height;
	//	return w;
	//}
}
