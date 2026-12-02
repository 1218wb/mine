#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

#if UNITY_EDITOR

public class SimpleUnitTest
{
    public static void DoTest()
    {
		Debug.Log("toMoney: " + I18N.ToMoneyString(12312310000));
		Debug.Log("$: " + I18N.ToMoneyStringKMBT(91200));
		Debug.Log("K: " + I18N.ToMoneyStringKMBT(112000));
		Debug.Log("K: " + I18N.ToMoneyStringKMBT(110000));
		Debug.Log("K: " + I18N.ToMoneyStringKMBT(100000));
		Debug.Log("M: " + I18N.ToMoneyStringKMBT(112000000));
		Debug.Log("M: " + I18N.ToMoneyStringKMBT(110000000));
		Debug.Log("M: " + I18N.ToMoneyStringKMBT(100000000));
		Debug.Log("B: " + I18N.ToMoneyStringKMBT(112000000000));
		Debug.Log("B: " + I18N.ToMoneyStringKMBT(110000000000));
		Debug.Log("B: " + I18N.ToMoneyStringKMBT(100000000000));
		Debug.Log("T: " + I18N.ToMoneyStringKMBT(112000000000000));
		Debug.Log("T: " + I18N.ToMoneyStringKMBT(110000000000000));
		Debug.Log("T: " + I18N.ToMoneyStringKMBT(100000000000000));

	}
}

#endif