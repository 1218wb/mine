using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Text;

//[CustomEditor(typeof(ActorMover), true)]
//public class NavMeshMoveInspector : Editor {

//	ActorMover _target;

//	public override void OnInspectorGUI()
//	{
//		_target = target as ActorMover;

//		base.OnInspectorGUI();

//		StringBuilder sb = new StringBuilder();
//		sb.Append("actionState : " + _target._moveState.ToString() + "\n");
//		sb.Append("navMoveState : " + _target._navStartState.ToString() + "\n");

//		NavMeshAgent navAgent = _target.GetComponent<NavMeshAgent>();
//		sb.Append("navMesh.pathStatus : " + navAgent.pathStatus.ToString() + "\n");
//		sb.Append("navMesh.desiredVelocity : " + navAgent.desiredVelocity.ToString() + "\n");
//		sb.Append("navMesh.desiredSpeed : " + navAgent.desiredVelocity.magnitude.ToString() + "\n");
//		sb.Append("navMesh.speed : " + navAgent.velocity.magnitude.ToString() + "\n");

//		EditorGUILayout.HelpBox(sb.ToString(), MessageType.None);
//	}
//}
