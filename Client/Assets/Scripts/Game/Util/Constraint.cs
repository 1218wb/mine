using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 모든 컨텐츠 제약 조건은 이 클래스를 상속
public abstract class Constraint
{
	public abstract bool IsAccess();
}