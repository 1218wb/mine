#pragma warning disable  612, 618 // EditorUtility.ReconnectToLastPrefab

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using System.Linq;
using System.IO;

public class NestedPrefabReplaceHelper
{
	Dictionary<string, GameObject> _clonePrefabRelPathMap;
	
	public GameObject _workingPrefabInst; // 현재 교체작업중인 UI Prefab Instance.

	// 원본 nested prefab 에셋.
	public Object _srcNestedPrefabAsset;

	// ownerPrefab내의 기존 nested prefab들. 삭제될 운명.
	public List<GameObject> _oldNestPrefabs = new List<GameObject>();
	
	// oldPrefab들을 대체하기 위한 원본 prefab의 인스턴스들.
	public List<GameObject> _newNestPrefabs = new List<GameObject>();
	
	public Dictionary<int, Component> _workingComponents = new Dictionary<int, Component>();
	
	// 교체 대상 nested prefab의 component map
	//public Dictionary<int, Component> _nestedCompoMap =  new Dictionary<int, Component>();
	public Dictionary<int, GameObject> _nestedGameObjectMap = new Dictionary<int, GameObject>();

	bool _workingPrefabModifed = false;
	
	string _tagGuid;

	public List<string> _replacedLogs = new List<string>();

	bool _hierarchyPathDuplicationFound = false;

	public NestedPrefabReplaceHelper(string tagGuid, Object srcNestedPrefabAsset, GameObject workingPrefabInst)
	{
		_tagGuid = tagGuid;
		_srcNestedPrefabAsset = srcNestedPrefabAsset;
		_workingPrefabInst = workingPrefabInst;
	}

	/// <summary>
	/// 작업할 Component들을 workingPrefab으로부터 수집한다.
	/// 
	/// </summary>
	void _PrepareWorkingComponents()
	{
		//working prefab의 하위 모든 컴포넌트를 찾는다. 단, nestedPrefab하위의 component들은 제외한다.
		//
		
		// 제외시킬 nestedPrefab의 하위 component를 먼저 수집
		HashSet<int> nestedCompoSet = new HashSet<int>();
		foreach (GameObject go in _oldNestPrefabs)
			_AddChildComponents(nestedCompoSet, go);

		// working prefab의 컴포넌트들을 수집하되, 위의 nestedPrefab의 컴포넌트들을 제외시킨다.
		Component[] children = _workingPrefabInst.GetComponentsInChildren<Component>(true);
		foreach (Component c in children)
		{
            if (c == null)
            {
                FrDebug.Assert(false, " c is null");
                continue;
            }
			if (!nestedCompoSet.Contains(c.GetInstanceID()))
				_workingComponents[c.GetInstanceID()] = c;
		}
		Component[] selfComponents = _workingPrefabInst.GetComponents<Component>(); // 자기자신의 컴포너트도 추가
		foreach (Component c in selfComponents)
		{
			if (c == null)
			{
				FrDebug.Assert(false, " c is null");
				continue;
			}
			_workingComponents[c.GetInstanceID()] = c;
		}
	}

	
	public bool DoReplacePrefab()
	{
		_FindAllNestedPrefabs();

		// 찾아낸 nested prefab들 내부의 모든 child GameObject들을 찾는다.
		_FindChildGameObjectsInOldNestedPrefabs();

		// 작업할 Component들을 workingPrefab으로부터 수집한다.
		_PrepareWorkingComponents();
		
		// Field Value 교체작업을 실시한다.
		if (_ReplaceAndCorrectFieldValues())
			_workingPrefabModifed = true;

		return _workingPrefabModifed;
	}

	void _FindAllNestedPrefabs()
	{
		PrefabTag[] tags = _workingPrefabInst.GetComponentsInChildren<PrefabTag>(true);
		tags = tags.Distinct().ToArray();

		foreach (PrefabTag t in tags)
		{
			if (t.gameObject == _workingPrefabInst) // PrefabTag가 최상단에 있는 경우. 다른 Prefab이다
				continue;
			if (t.guid != _tagGuid)
				continue;
			_oldNestPrefabs.Add(t.gameObject);
			_replacedLogs.Add(t.gameObject.name);
		}
	}

	void _AddChildComponents(HashSet<int> compoSet, GameObject root)
	{
		Component[] children = root.GetComponentsInChildren<Component>(true);
		foreach (Component c in children)
		{
			compoSet.Add(c.GetInstanceID());
			//nestComponentMap.Add(c.GetInstanceID(), c);
			_nestedGameObjectMap[c.gameObject.GetInstanceID()] = c.gameObject;
		}
		Component[] self = root.GetComponents<Component>(); // 자기자신의 컴포너트도 추가
		foreach (Component c in self)
			compoSet.Add(c.GetInstanceID());
	}

	void _FindChildGameObjectsInOldNestedPrefabs()
	{
		foreach(GameObject nestRoot in _oldNestPrefabs)
		{
			_nestedGameObjectMap[nestRoot.GetInstanceID()] = nestRoot;
			Transform[] array = nestRoot.GetComponentsInChildren<Transform>(true);
			foreach(Transform t in array)
				_nestedGameObjectMap[t.gameObject.GetInstanceID()] = t.gameObject;
		}
	}

	bool _ReplaceAndCorrectFieldValues()
	{
		// oldPrefabGo(nested Prefab)을 대체하기 위한 Instance준비
		//
		for (int i = 0; i < _oldNestPrefabs.Count; i++)
		{
			GameObject clonePrefabGo = PrefabUtility.InstantiatePrefab(_srcNestedPrefabAsset) as GameObject;
			clonePrefabGo.name = _oldNestPrefabs[i].name;
			_newNestPrefabs.Add(clonePrefabGo);
		}

		bool modified = _CorrectFieldValuesWithWorkingComponents();

		for(int i=0; i<_oldNestPrefabs.Count; i++)
		{
			//
			// 원래의 nestedPrefab을 대체시킨다.
			//
			GameObject oldPrefabGo = _oldNestPrefabs[i];
			GameObject newPrefabGo = _newNestPrefabs[i];
			if (!oldPrefabGo.activeSelf)
				newPrefabGo.SetActive(false);

			newPrefabGo.transform.parent = oldPrefabGo.transform.parent;
			FrUtil.CopyTransform(newPrefabGo.transform, oldPrefabGo.transform);
			//FrDebug.Log("destroying oldGo:" + oldPrefabGo.name);

			// 특정 클래스들에 한해서 값을 유지해 준다.
			_DoPreserveComponentValues(oldPrefabGo, newPrefabGo);

			GameObject.DestroyImmediate(oldPrefabGo);
			//FrDebug.Log("oldGo destroyed.");
		}
		return modified;
	}

	bool _CorrectFieldValuesWithWorkingComponents()
	{
		//GameObject oldPrefabGo = _oldNestedPrefabs[nestedPrefabIdx];
		//GameObject clonePrefabGo = _newNestPrefabs[nestedPrefabIdx];

		bool modified = false;

		// clonePrefab의 내부 상대경로맵 구축 
		_BuildClonePrefabRelPathMap();
		
		// Nested Prefab을 사용하는 'Owner Prefab'이 field value로 NestedPrefab내부의 컴포넌트가 지정되어 있다면
		// Nested Prefab을 교체한 후엔 값이 제거되므로 (링크가 사라지므로), 새로 붙일 clonePrefabGo에서 같은 경로의 component을 찾아
		// 미리 연결해 준다.

		// ownerCompoMap중의 component를 value로 하는 field들을 찾아,
		// 그 value에 해당하는 component의 대체자를 cloneGo의 child에서 찾아 지정한다.
		//{{디버깅용
		//Dictionary<int, Component> tempCompoMap = new Dictionary<int, Component>();
		//Component[] compoes = _ownerPrefabGo.GetComponents<Component>();
		//foreach (Component c in compoes)
		//	tempCompoMap[c.GetInstanceID()] = c;
		//}}

		foreach (KeyValuePair<int, Component> entry in _workingComponents)
		//foreach (KeyValuePair<int, Component> entry in tempCompoMap)
		{
			Component compo = entry.Value;
			System.Type type = compo.GetType();
			System.Reflection.FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

			if (_CorrectFieldValuesForFields(compo, fields))
				modified = true;
		}

		return modified;
	}

	bool _CorrectFieldValuesForFields(object var, System.Reflection.FieldInfo[] fields)
	{
		bool modified = false;

		foreach (System.Reflection.FieldInfo field in fields)
		{
			// public여부에 상관없이 serialized 필드만 관찰한다.
			if (field.IsNotSerialized)
				continue;

			object fieldValue = field.GetValue(var);

			if (fieldValue == null)
				continue;

			if (field.Name == "_clickIndicator3")
			{
				FrDebug.Log("match!");
			}

			System.Type fieldType = fieldValue.GetType();

			// 알려진 커스텀 클래스들은 미리 걸러낸다.
			if (fieldType.Name.StartsWith("BetterList")
				|| fieldType.Name.StartsWith("AnchorPoint"))
				continue;
			//
			// field value type이 GameObject인 경우 
			//
			GameObject valueAsGameObject = fieldValue as GameObject;
			if (valueAsGameObject != null)
			{
				if (_TryReassignFieldValueForGameObjectType(var, field, valueAsGameObject))
					modified = true;
				continue;
			}
			//
			// field value type이 GameObject array인 경우 
			//
			GameObject[] valueAsGameObjectArry = fieldValue as GameObject[];
			if (valueAsGameObjectArry != null)
			{
				if (_TryReassignFieldValueForGameObjectArrayType(var, field, valueAsGameObjectArry))
					modified = true;
			}
			//
			// field value type이 GameObject list인 경우 
			//
			List<GameObject> valueAsGameObjectList = fieldValue as List<GameObject>;
			if (valueAsGameObjectList != null)
			{
				if (_TryReassignFieldValueForListType(var, field, valueAsGameObjectList, false))
					modified = true;
			}
			//
			// field value type이 component인 경우 
			//
			Component valueAsCompo = fieldValue as Component;
			if (valueAsCompo != null)
			{
				if (_TryReassignFieldValueForComponentType(var, field, valueAsCompo))
					modified = true;
				continue;
			}
			//
			// field value type이 component array인 경우 
			//
			Component[] valueAsCompoArray = fieldValue as Component[];
			if (valueAsCompoArray != null)
			{
				if (_TryReassignFieldValueForComponentArrayType(var, field, valueAsCompoArray))
					modified = true;
				continue;
			}

			// Dictionary타입은 당분간 패스한다.
			if (fieldValue.GetType().IsGenericType && fieldValue.GetType().GetGenericTypeDefinition() == typeof(Dictionary<,>))
				continue;

			//
			// field value type이 component list인 경우 
			//
			//{{ 아래처럼 하면 안됨. 'List<MyClass>'은 'List<BaseClass>'로 캐스팅되지 않는다.
			//List<Component> valueAsCompoList = fieldValue as List<Component>;
			//if (valueAsCompoList != null)
			//}}
			//
			// 대신 다음 방법을 사용한다. 
			// (핵심: Type.GetGenericArguments()은 Generic의 형식 매개변수를 리턴 - List는 한개, Dictionary는 두개 등등 - 한다)
			if (fieldValue.GetType().IsGenericType && fieldValue.GetType().GetGenericTypeDefinition() == typeof(List<>))
			{
				if (fieldValue.GetType().GetGenericArguments()[0].IsSubclassOf(typeof(Component)))
				{
					IList iList = fieldValue as IList;
					if (_TryReassignFieldValueForListType(var, field, iList, true))
						modified = true;
					continue;
				}
			}

			//object[] attribs = field.GetCustomAttributes(true);
			//if (System.Array.Exists(attribs, x => (x as DontReplaceAttribute != null)))
			//{
			//	field.SetValue(compo, newList);
			//}
			//커스텀 타입 배열 인경우
			object[] valueAsObjectArray = fieldValue as object[];
			if (valueAsObjectArray != null)
			{
				foreach (object o in valueAsObjectArray)
				{
					if (o == null)
						continue;
					System.Type type = o.GetType();
					if (type.Namespace != null && type.Namespace == "System" || type.Namespace == "UnityEngine")
						continue;
					if (type.BaseType != null && type.BaseType.Name == "Enum")
						continue;
					System.Reflection.FieldInfo[] fields2 = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

					if (_CorrectFieldValuesForFields(o, fields2))
						modified = true;
				}
				continue;
			}

			//커스텀 타입 List 인경우
			//
			//	List<object> valueAsObjectList = fieldValue as List<object>;
			//	if (valueAsObjectList != null)
			//	{
			//		foreach (object o in valueAsObjectList)
			//			..
			//	}
			// 위와 같이 캐스팅되진 않는다. 아래처럼 하자.
			//
			if (fieldValue.GetType().IsGenericType && fieldValue.GetType().GetGenericTypeDefinition() == typeof(List<>))
			{
				IList iList = fieldValue as IList;
				foreach(object o in iList)
				{
					if (o == null)
						continue;
					System.Type type = o.GetType();
					if (type.Namespace != null && type.Namespace == "System" || type.Namespace == "UnityEngine")
						continue;
					if (type.BaseType != null && type.BaseType.Name == "Enum")
						continue;
					System.Reflection.FieldInfo[] fields2 = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

					if (_CorrectFieldValuesForFields(o, fields2))
						modified = true;
				}
				continue;
			}

			//커스텀 타입인 경우
			{
				if (fieldType.Namespace != null && fieldType.Namespace == "System" || fieldType.Namespace == "UnityEngine")
					continue;
				if (fieldType.BaseType != null && fieldType.BaseType.Name == "Enum")
					continue;
				//FrDebug.Log(field.ToString() + " : " + fieldType.Name + " : " + (fieldType.Namespace == null ? "(null)" : fieldType.Namespace) + " : " + fieldType.BaseType.Name);
				System.Reflection.FieldInfo[] fields2 = fieldType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

				if (_CorrectFieldValuesForFields(fieldValue, fields2))
					modified = true;
			}
		}
		return modified;
	}
	
	// field value type이 GameObject인 경우
	bool _TryReassignFieldValueForGameObjectType(object var, System.Reflection.FieldInfo field, GameObject value)
	{
		// nestedPrefab내부로의 링크인가
		if (_nestedGameObjectMap.ContainsKey(value.GetInstanceID()))
		{
			// 기존PrefabGo안에서의 상대경로

			string relPath = _GetRelPathInOldNestedPrefab(value.gameObject);
			// 이 상대경로에 대응하는 gameObject가 clonePrefab내부에 있는가
			GameObject foundGo;
			if (relPath != null && _clonePrefabRelPathMap.TryGetValue(relPath, out foundGo))
			{
				field.SetValue(var, foundGo);
				return true;
			}
		}
		return false;
	}

	// field value type이 GameObject[]인 경우
	bool _TryReassignFieldValueForGameObjectArrayType(object var, System.Reflection.FieldInfo field, GameObject[] arrayValue)
	{
		System.Array newArray = null;
		for (int i = 0; i < arrayValue.Length; i++)
		{
			GameObject value = arrayValue[i];
			if (value == null)
				continue;
			// nestedPrefab내부로의 링크인가
			if (_nestedGameObjectMap.ContainsKey(value.GetInstanceID()))
			{
				// 기존PrefabGo안에서의 상대경로
				string relPath = _GetRelPathInOldNestedPrefab(value);
				// 이 상대경로에 대응하는 gameObject가 clonePrefab내부에 있는가
				GameObject foundGo;
				if (relPath != null && _clonePrefabRelPathMap.TryGetValue(relPath, out foundGo))
				{
					// generic array 생성
					if (newArray == null)
					{
						newArray = System.Array.CreateInstance(arrayValue.GetType().GetElementType(), arrayValue.Length);
						System.Array.Copy(arrayValue, newArray, arrayValue.Length);
					}
					newArray.SetValue(foundGo, i);
				}
			}
		}

		if (newArray != null)
		{
			field.SetValue(var, newArray);
			return true;
		}
		return false;
	}


	bool _TryReassignFieldValueForComponentArrayType(object var, System.Reflection.FieldInfo field, Component[] arrayValue)
	{
		System.Array newArray = null; 
		
		for (int i = 0; i < arrayValue.Length; i++)
		{
			Component value = arrayValue[i];
			if (value == null)
				continue;
			// 기존PrefabGo안에서의 상대경로
			string relPath = _GetRelPathInOldNestedPrefab(value.gameObject);
			// 이 상대경로에 대응하는 gameObject가 clonePrefab내부에 있는가
			GameObject foundGo;
			if (relPath != null && _clonePrefabRelPathMap.TryGetValue(relPath, out foundGo))
			{
				if (newArray == null)
				{
					newArray = System.Array.CreateInstance(arrayValue.GetType().GetElementType(), arrayValue.Length);
					System.Array.Copy(arrayValue, newArray, arrayValue.Length);
				}
				//  주의: 값타입이 Transform인 경우, GetComponent<Transform>으로 꺼내지지 않는다.
				//Component newValue = foundGo.GetComponent(value.GetType().ToString());
				Component newValue = (value.GetType() == typeof(Transform)) ? foundGo.transform : foundGo.GetComponent(value.GetType().ToString());
				
				newArray.SetValue(newValue, i);
			}
		}
		if (newArray != null)
		{
			field.SetValue(var, newArray);
			return true;
		}
		return false;
	}

	// field value type이 List<GameObject>인 경우
	bool _TryReassignFieldValueForListType(object var, System.Reflection.FieldInfo field, IList listValue, bool isComponentList)
	{
		// IList의 element type을 얻어내는 방법이다.
		System.Type elementType;
		try
		{
			elementType = listValue.GetType().GetGenericArguments().Single();
		}
		catch (System.Exception)
		{
			// 형식정보를 찾을 수 없는 경우
			return false;
		}

		IList newList = null;

		for(int i=0; i<listValue.Count; i++)
		{
			object oValue = listValue[i];
			
			if (oValue == null || oValue.Equals(null))
				continue;
			//FrDebug.Log("oValue = " + oValue.ToString());

			GameObject valueGo = null;
			Component valueCompo = null;
			if(isComponentList) {
				valueCompo = oValue as Component;
				if(valueCompo == null)
					continue;
				valueGo = valueCompo.gameObject;
			}
			else
				valueGo = oValue as GameObject;

			// nestedPrefab내부로의 링크인가
			if (!_nestedGameObjectMap.ContainsKey(valueGo.GetInstanceID()))
				continue;
			// 기존PrefabGo안에서의 상대경로
			string relPath = _GetRelPathInOldNestedPrefab(valueGo);
			// 이 상대경로에 대응하는 gameObject가 clonePrefab내부에 있는가
			GameObject foundGo;
			if (relPath != null && _clonePrefabRelPathMap.TryGetValue(relPath, out foundGo))
			{
				if (newList == null)
				{
					// 동적타입으로 generic list를 생성하는 방법이다.
					System.Type genericListType = typeof(List<>).MakeGenericType(elementType); 
					newList = (IList)System.Activator.CreateInstance(genericListType);
					// 원래의 값으로 일단 배열 초기화
					foreach (object oTemp in listValue)
					{
						if (isComponentList)
							newList.Add(oTemp as Component);
						else
							newList.Add(oTemp as GameObject);
					}
				}
				if (isComponentList)
				{
					newList[i] = foundGo.GetComponent(valueCompo.GetType().ToString());
				}
				else
					newList[i] = foundGo;
			}
		}

		if(newList != null) {
			field.SetValue(var, newList);
			return true;
		}
		return false;
	}

	bool _TryReassignFieldValueForComponentType(object var, System.Reflection.FieldInfo field, Component value)
	{
		// nestedPrefab내부로의 링크가 아니라면 skip.
		if (!_nestedGameObjectMap.ContainsKey(value.gameObject.GetInstanceID()))
			return false;
		
		// oldPrefabGo로부터의 상대경로
		string relPath = _GetRelPathInOldNestedPrefab(value.gameObject);
		// 이 상대경로에 대응하는 component가 clonePrefab내부에 있는가
		GameObject foundGo;
		if (relPath != null && _clonePrefabRelPathMap.TryGetValue(relPath, out foundGo))
		{
			//  주의: 값타입이 Transform인 경우, GetComponent<Transform>으로 꺼내지지 않는다.
			Component newValue = (value.GetType() == typeof(Transform)) ? foundGo.transform : foundGo.GetComponent(value.GetType().ToString());
			field.SetValue(var, newValue);
			return true;
		}
		return false;
	}


	/// <summary>
	/// NestedPrefab Clone들의 내부 GameObject들의 상대경로맵을 구성한다.
	/// </summary>
	void _BuildClonePrefabRelPathMap()
	{
		_clonePrefabRelPathMap = new Dictionary<string, GameObject>();
		
		for (int i = 0; i < _newNestPrefabs.Count; i++)
		{
			GameObject cloneGo = _newNestPrefabs[i];
			Transform[] transforms = cloneGo.GetComponentsInChildren<Transform>(true);

			string baseRelPath = FrUtil.GetRelPathInScene(_workingPrefabInst, _oldNestPrefabs[i], false);

			foreach (Transform t in transforms)
			{
				string relPath = FrUtil.GetRelPathInScene(cloneGo, t.gameObject, false);
				if (relPath != "")
					relPath = "/" + relPath;
				string fullRelPath = baseRelPath + relPath;

				if (!_hierarchyPathDuplicationFound && t==cloneGo.transform && _clonePrefabRelPathMap.ContainsKey(fullRelPath))
					FrEditorUtil.MsgBox(_workingPrefabInst.name + "\n\n오류 - 같은 Hierarchy경로를 갖는 NestedPrefab이 발견되었습니다. 이름을 다르게 바꿔주세요:\n\n" + fullRelPath);

				_clonePrefabRelPathMap[fullRelPath] = t.gameObject;
			}
		}
	}


	string _GetRelPathInOldNestedPrefab(GameObject child)
	{
		for (int i = 0; i < _oldNestPrefabs.Count; i++)
		{
			if (_oldNestPrefabs[i] != null
				&& _isParent(child, _oldNestPrefabs[i]))
			{
				//return RbUtil.GetRelPathInScene(_oldNestPrefabs[i], child, true);
				string relPath = FrUtil.GetRelPathInScene(_workingPrefabInst, child, false);
				return relPath;
			}
		}
		return null;
	}

	bool _isParent(GameObject child, GameObject parent)
	{
		Transform parentT = parent.transform;
		Transform t = child.transform;
		while (t != null)
		{
			if (t == parentT)
				return true;
			t = t.parent;
		}
		return false;
	}

	//bool IsChildrenOrSelf(GameObject goParent, GameObject go)
	//{
	//	Transform t = go.transform;
	//	while (t != null)
	//	{
	//		if (t.gameObject == goParent)
	//			return true;
	//		t = t.parent;
	//	}
	//	return false;
	//}

	System.Type[] compoTypesForPreservation = new System.Type[] { 
		//typeof(Locker),
		typeof(UILabel),
		//typeof(RewardEntryUiCtrl),
		typeof(UISmartButton),
		//typeof(TutorialButton),
		typeof(TweenAlphaProxy),
		typeof(TweenScaleProxy),
		typeof(TweenRotationProxy),
		//typeof(ChallangeMapButton),
	};

	// 특정 클래스들에 한해서 값을 유지해 준다(OnNestedPrefabPreserveValues() 메쏘드를 이용하여 기존 인스턴스에서 새 Prefab인스턴스로 원하는 프로퍼티를 복사한다)
	void _DoPreserveComponentValues(GameObject oldPrefabGo, GameObject newPrefabGo)
	{
		Component[] components = oldPrefabGo.GetComponentsInChildren<Component>(true);
		for (int i = 0; i < components.Length; i++)
		{
			Component compo = components[i];
			if(compoTypesForPreservation.IndexOf(compo.GetType()) != -1)
				_DoPreserveComponentValuesForType(compo.GetType(), compo, oldPrefabGo, newPrefabGo);
		}
		
	}

	void _DoPreserveComponentValuesForType(System.Type type, Component oldComponent, GameObject oldPrefabGo, GameObject newPrefabGo)
	{
		string relPath = FrUtil.GetRelPathInScene(oldPrefabGo, oldComponent.gameObject, false);
		Transform newTrans = newPrefabGo.transform.FindChild(relPath);
		if (newTrans == null)
			return;
		Component newCompo = newTrans.GetComponent(type);
		if (newCompo == null)
			return;
		MethodInfo m = newCompo.GetType().GetMethod("OnNestedPrefabPreserveValues");
		if (m == null)
			return;
		m.Invoke(newCompo, new object[] { oldComponent });

		// 활성화 상태 2종
		if (newCompo.gameObject.activeInHierarchy != oldComponent.gameObject.activeInHierarchy)
			newCompo.gameObject.SetActive(oldComponent.gameObject.activeInHierarchy);
		if (((Behaviour)newCompo).enabled != ((Behaviour)oldComponent).enabled)
			((Behaviour)newCompo).enabled = ((Behaviour)oldComponent).enabled;
	}

}
