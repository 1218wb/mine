using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using Basis.CDB;

namespace Game.Entity
{
	/// <summary>
	/// 연습모드 시작
	/// </summary>
	public class NetBeginPractice : NetMessage<Protocol.Actions.BeginPractice>
	{
		public NetBeginPractice()
		{
		}

		/// <summary>
		/// Send에 대한 콜백호출 직전 처리해야 할 일들. 
		/// 만약 특정 에러에 대한 처리를 이곳에서 한 경우, 추가 처리가 없도록 false를 리턴해야 한다.
		/// </summary>
		protected override bool OnResp()
		{
			// 에러는 PuchaseManager에서 처리.

			return true;
		}
	}
}