using UnityEngine;
using System;
using System.Collections.Generic;

public class TextureInfo
{
    public int width;
    public int height;
}

public static class TextureLoader
{
	//public static bool Load(UITexture ut, string txPath, TextureInfo textureInfo = null)
	//{
	//	return TextureLoader.Load(ut, txPath, /*Color.white, */textureInfo);
	//}

    public static void Load(UITexture ut, Texture2D img, /*Color color, */TextureInfo textureInfo = null)
    {
            if (img != null)
             {
                if( textureInfo != null)
                {
                    textureInfo.width = img.width;
                    textureInfo.height = img.height;
                }

				if (ut.mainTexture != null )
                 {
                     if (ut.mainTexture.name == img.name)
                     {
                         return;
                     }

                     ut.mainTexture = null;
                     UnityEngine.Object.Destroy(ut.mainTexture);
                     //RbResources.Instance.UnloadUnusedAssets();
                 }

                 //FrDebug.Log(LogCat.TextureLoader, "img.format : " + img.format);
                 ut.mainTexture = img;

                // ut.color = color;
             }
    }

	public static bool Load(this UIRuntimeSprite ut, string txPath)
	{
		Texture2D img = FrResources.Instance.Load(txPath, typeof(Texture2D)) as Texture2D;
		if (img == null)
			img = FrResources.Instance.Load(@"Images/Common/Dummy", typeof(Texture2D)) as Texture2D;
		if (img == null)
			return false;
		ut.SetSourceTexture(img);
		return true;
	}

	public static bool Load(this UITexture ut, string txPath, TextureInfo textureInfo = null)
	{
		Texture2D img = FrResources.Instance.Load(txPath, typeof(Texture2D)) as Texture2D;
		if (img == null)
		{
			Texture2D dummyImg = FrResources.Instance.Load(@"Images/Common/Dummy", typeof(Texture2D)) as Texture2D;
			if(dummyImg != null)
				TextureLoader.Load(ut, dummyImg);
			return false;
		}
		TextureLoader.Load(ut, img, textureInfo);
		return true;
	}

	public static Material CreateMaterialWithImage(string imagePath)
	{
		Texture2D img = FrResources.Instance.Load(imagePath, typeof(Texture2D)) as Texture2D;
		Material mat = new Material(Shader.Find(@"Unlit/Transparent Colored"));
		mat.mainTexture = img;
		return mat;
	}
}