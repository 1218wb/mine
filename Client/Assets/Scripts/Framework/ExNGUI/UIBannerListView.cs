using System.Collections;
using System.Collections.Generic;
using UnityEngine;


/// <summary>
/// 배너 스와이프를 위해 UIScrollView를 상속받은 클래스
/// 1. 스프링 기능이 제거 되었다.
/// 2. 한 번의 드레깅에 하나의 Item 단위만 넘어간다.
/// </summary>
[ExecuteInEditMode]
[RequireComponent(typeof(UIPanel))]
[AddComponentMenu("NGUI/Interaction/BannerListView")]


public class UIBannerListView : UIScrollView 
{
	public override bool RestrictWithinBounds(bool instant) 
	{
		bool horizontal = true;
		bool vertical = true;

		if (mPanel == null) 
			return false;

		Bounds b = bounds;
		Vector3 constraint = mPanel.CalculateConstrainOffset(b.min, b.max);

		if (!horizontal) 
			constraint.x = 0f;
		if (!vertical) 
			constraint.y = 0f;

		if (constraint.sqrMagnitude > 0.1f)
		{
			// Jump back into place
			MoveRelative(constraint);
			// Clear the momentum in the constrained direction
			if (Mathf.Abs(constraint.x) > 0.01f) mMomentum.x = 0;
			if (Mathf.Abs(constraint.y) > 0.01f) mMomentum.y = 0;
			if (Mathf.Abs(constraint.z) > 0.01f) mMomentum.z = 0;
			mScroll = 0f;

			return true;
		}
		return false;
	}

	protected override void LateUpdate ()
	{
		if (!Application.isPlaying) 
			return;

		float delta = RealTime.deltaTime;

		// Fade the scroll bars if needed
		if (showScrollBars != ShowCondition.Always && (verticalScrollBar || horizontalScrollBar))
		{
			bool vertical = false;
			bool horizontal = false;

			if (showScrollBars != ShowCondition.WhenDragging || mDragID != -10 || mMomentum.magnitude > 0.01f)
			{
				vertical = shouldMoveVertically;
				horizontal = shouldMoveHorizontally;
			}

			if (verticalScrollBar)
			{
				float alpha = verticalScrollBar.alpha;
				alpha += vertical ? delta * 6f : -delta * 3f;
				alpha = Mathf.Clamp01(alpha);
				if (verticalScrollBar.alpha != alpha) verticalScrollBar.alpha = alpha;
			}

			if (horizontalScrollBar)
			{
				float alpha = horizontalScrollBar.alpha;
				alpha += horizontal ? delta * 6f : -delta * 3f;
				alpha = Mathf.Clamp01(alpha);
				if (horizontalScrollBar.alpha != alpha) horizontalScrollBar.alpha = alpha;
			}
		}

		if (!mShouldMove) 
			return;

		// Apply momentum
		if (!mPressed)
		{
			if (mMomentum.magnitude > 0.0001f || Mathf.Abs(mScroll) > 0.0001f)
			{
				if (movement == Movement.Horizontal)
					mMomentum -= mTrans.TransformDirection(new Vector3(mScroll * 0.05f, 0f, 0f));
				else if (movement == Movement.Vertical)
					mMomentum -= mTrans.TransformDirection(new Vector3(0f, mScroll * 0.05f, 0f));
				else if (movement == Movement.Unrestricted)
					mMomentum -= mTrans.TransformDirection(new Vector3(mScroll * 0.05f, mScroll * 0.05f, 0f));
				else
					mMomentum -= mTrans.TransformDirection(new Vector3(mScroll * customMovement.x * 0.05f, mScroll * customMovement.y * 0.05f, 0f));
				mScroll = NGUIMath.SpringLerp(mScroll, 0f, 20f, delta);

				// Move the scroll view
				Vector3 offset = NGUIMath.SpringDampen(ref mMomentum, dampenStrength, delta);
				MoveAbsolute(offset);

				// Restrict the contents to be within the scroll view's bounds
				if (restrictWithinPanel && mPanel.clipping != UIDrawCall.Clipping.None)
				{
					if (NGUITools.GetActive(centerOnChild))
					{
						if (centerOnChild.nextPageThreshold != 0f)
						{
							mMomentum = Vector3.zero;
							mScroll = 0f;
						}
						else
						{
							centerOnChild.Recenter();
						}
					}
					else
					{
						RestrictWithinBounds(false, canMoveHorizontally, canMoveVertically);
					}
				}

				if (onMomentumMove != null)
					onMomentumMove();
			}
			else
			{
				mScroll = 0f;
				mMomentum = Vector3.zero;

				// 스프링 기능을 막기 위해 주석
				//SpringPanel sp = GetComponent<SpringPanel>();
				//if (sp != null && sp.enabled) 
				//	return;

				mShouldMove = false;
				if (onStoppedMoving != null)
					onStoppedMoving();
			}
		}
		else
		{
			mScroll = 0f;
			// 스프링 기능을 막기 위해 주석
			//NGUIMath.SpringDampen(ref mMomentum, 9f, delta);
		}
	}
}
