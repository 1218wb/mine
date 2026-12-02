/// <summary>
/// Name: DiplomacyModel
/// Descript: Diplomacy model script class.
/// First Create: 2017/02/08
/// Auth: jhlee
/// 
/// </summary>
using System;
using UnityEngine;

namespace Logic.Util
{
    public static class TextUtil
    {
	    public static string GetStringWithColorTag( string str, Color32 color )
        {
            return string.Format( @"[{0}]{1}[-]", FrUtil.ToRGBHex( color ), str );
        }
    }
}
