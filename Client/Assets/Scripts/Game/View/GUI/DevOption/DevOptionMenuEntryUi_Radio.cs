using UnityEngine;
using System.Collections;

public class DevOptionMenuEntryUi_Radio : DevOptionMenuEntryUi
{
	public UISmartTab _tab;

	public void Setup(string[] captions, bool enabled, int selected, System.Action<int> onChange)
	{
		OldTabDef[] tabDefs = new OldTabDef[captions.Length];

		for(int i=0; i<captions.Length; i++)
			tabDefs[i] = new OldTabDef(captions[i]);

		//_tab.Setup(selected, tabDefs);
		
		//_tab.onTabChanged.Add(new EventDelegate(delegate()
		//	{
		//		onChange(_tab.tabIdx);
		//	}));
	}
}
