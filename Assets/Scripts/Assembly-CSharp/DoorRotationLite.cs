using System;
using System.Collections;
using UnityEngine;

public class DoorRotationLite : MonoBehaviour
{
	public enum SideOfRotation
	{
		Left = 0,
		Right = 1
	}

	public enum PositionOfHinge
	{
		Left = 0,
		Right = 1
	}

	public enum ScaleOfDoor
	{
		Unity3DUnits = 0,
		Other = 1
	}

	public enum PositionOfPivot
	{
		Centered = 0,
		CorrectlyPositioned = 1
	}

	public float InitialAngle;

	public float RotationAngle = 90f;

	public SideOfRotation RotationSide;

	[StayPositive]
	public float Speed = 3f;

	public int TimesMoveable;

	private GameObject hinge;

	public PositionOfHinge HingePosition;

	public ScaleOfDoor DoorScale;

	public PositionOfPivot PivotPosition;

	private Quaternion FinalRot;

	private Quaternion InitialRot;

	private int State;

	private int TimesRotated;

	[HideInInspector]
	public bool RotationPending;

	public bool broken;

	public bool open;

	public bool VisualizeHinge;

	public Color HingeColor = Color.yellow;

	private Quaternion RotationOffset;

	private void Start()
	{
		base.gameObject.tag = "Door";
		RotationOffset = base.transform.rotation;
		if (DoorScale != ScaleOfDoor.Unity3DUnits || PivotPosition != PositionOfPivot.Centered)
		{
			return;
		}
		hinge = new GameObject("hinge");
		float num = Mathf.Cos(base.transform.eulerAngles.y * (float)Math.PI / 180f);
		float num2 = Mathf.Sin(base.transform.eulerAngles.y * (float)Math.PI / 180f);
		float x = base.transform.position.x;
		float y = base.transform.position.y;
		float z = base.transform.position.z;
		float x2 = base.transform.localEulerAngles.x;
		float z2 = base.transform.localEulerAngles.z;
		float x3 = base.transform.localScale.x;
		float z3 = base.transform.localScale.z;
		Vector3 position = hinge.transform.position;
		Vector3 localEulerAngles = hinge.transform.localEulerAngles;
		if (HingePosition == PositionOfHinge.Left)
		{
			if (base.transform.localScale.x > base.transform.localScale.z)
			{
				position.x = x - x3 / 2f * num;
				position.z = z + x3 / 2f * num2;
				position.y = y;
				localEulerAngles.x = x2;
				localEulerAngles.y = 0f - InitialAngle;
				localEulerAngles.z = z2;
			}
			else
			{
				position.x = x + z3 / 2f * num2;
				position.z = z + z3 / 2f * num;
				position.y = y;
				localEulerAngles.x = x2;
				localEulerAngles.y = 0f - InitialAngle;
				localEulerAngles.z = z2;
			}
		}
		if (HingePosition == PositionOfHinge.Right)
		{
			if (base.transform.localScale.x > base.transform.localScale.z)
			{
				position.x = x + x3 / 2f * num;
				position.z = z - x3 / 2f * num2;
				position.y = y;
				localEulerAngles.x = x2;
				localEulerAngles.y = 0f - InitialAngle;
				localEulerAngles.z = z2;
			}
			else
			{
				position.x = x - z3 / 2f * num2;
				position.z = z - z3 / 2f * num;
				position.y = y;
				localEulerAngles.x = x2;
				localEulerAngles.y = 0f - InitialAngle;
				localEulerAngles.z = z2;
			}
		}
		hinge.transform.position = position;
		base.transform.parent = hinge.transform;
		hinge.transform.localEulerAngles = localEulerAngles;
		if (VisualizeHinge)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
			gameObject.transform.position = position;
			gameObject.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
			gameObject.GetComponent<Renderer>().material.color = HingeColor;
		}
	}

	public IEnumerator Move()
	{
		open = !open;
		RotationPending = true;
		AnimationCurve rotationcurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
		float TimeProgression = 0f;
		Transform t = base.transform;
		if (RotationSide == SideOfRotation.Left)
		{
			InitialRot = Quaternion.Euler(0f, 0f - InitialAngle, 0f);
			FinalRot = Quaternion.Euler(0f, 0f - InitialAngle - RotationAngle, 0f);
		}
		if (RotationSide == SideOfRotation.Right)
		{
			InitialRot = Quaternion.Euler(0f, 0f - InitialAngle, 0f);
			FinalRot = Quaternion.Euler(0f, 0f - InitialAngle + RotationAngle, 0f);
		}
		if (DoorScale == ScaleOfDoor.Unity3DUnits && PivotPosition == PositionOfPivot.Centered)
		{
			t = hinge.transform;
			RotationOffset = Quaternion.identity;
		}
		if (TimesRotated < TimesMoveable || TimesMoveable == 0)
		{
			if (t.rotation == ((State != 0) ? (InitialRot * RotationOffset) : (FinalRot * RotationOffset)))
			{
				State ^= 1;
			}
			Quaternion FinalRotation = ((State != 0) ? (InitialRot * RotationOffset) : (FinalRot * RotationOffset));
			while (TimeProgression <= 1f / Speed)
			{
				TimeProgression += Time.deltaTime;
				float RotationProgression = Mathf.Clamp01(TimeProgression / (1f / Speed));
				t.rotation = Quaternion.Lerp(t: rotationcurve.Evaluate(RotationProgression), a: t.rotation, b: FinalRotation);
				yield return null;
			}
			if (TimesMoveable == 0)
			{
				TimesRotated = 0;
			}
			else
			{
				TimesRotated++;
			}
		}
		RotationPending = false;
	}
}
