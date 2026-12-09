using System.Collections;
using UnityEngine;

namespace AlexDoorSystem
{
	public class RotationTools : MonoBehaviour
	{
		public static IEnumerator Rotate(GameObject door, float StartAngle, float EndAngle, float Speed, bool UnityConvention, float Offset, bool ShortestWay)
		{
			Quaternion RotationOffset = Quaternion.Euler(0f, Offset, 0f);
			AnimationCurve curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
			float TimeProgression = 0f;
			Quaternion StartRotation;
			Quaternion EndRotation;
			if (UnityConvention)
			{
				StartRotation = Quaternion.Euler(0f, StartAngle, 0f);
				EndRotation = Quaternion.Euler(0f, EndAngle, 0f);
			}
			else
			{
				StartRotation = Quaternion.Euler(0f, 0f - StartAngle, 0f);
				EndRotation = Quaternion.Euler(0f, 0f - EndAngle, 0f);
			}
			while (TimeProgression <= 1f / Speed)
			{
				TimeProgression += Time.deltaTime;
				float RotationProgression = Mathf.Clamp01(TimeProgression / (1f / Speed));
				float RotationCurveValue = curve.Evaluate(RotationProgression);
				door.transform.rotation = Lerp(StartRotation * RotationOffset, EndRotation * RotationOffset, RotationCurveValue, ShortestWay);
				yield return null;
			}
		}

		public static Quaternion Lerp(Quaternion p, Quaternion q, float t, bool shortWay)
		{
			if (shortWay)
			{
				float num = Quaternion.Dot(p, q);
				if (num < 0f)
				{
					return Lerp(ScalarMultiply(p, -1f), q, t, true);
				}
			}
			Quaternion identity = Quaternion.identity;
			identity.x = p.x * (1f - t) + q.x * t;
			identity.y = p.y * (1f - t) + q.y * t;
			identity.z = p.z * (1f - t) + q.z * t;
			identity.w = p.w * (1f - t) + q.w * t;
			return identity;
		}

		public static Quaternion Slerp(Quaternion p, Quaternion q, float t, bool shortWay)
		{
			float num = Quaternion.Dot(p, q);
			if (shortWay && num < 0f)
			{
				return Slerp(ScalarMultiply(p, -1f), q, t, true);
			}
			float num2 = Mathf.Acos(num);
			Quaternion p2 = ScalarMultiply(p, Mathf.Sin((1f - t) * num2));
			Quaternion q2 = ScalarMultiply(q, Mathf.Sin(t * num2));
			float scalar = 1f / Mathf.Sin(num2);
			return ScalarMultiply(Add(p2, q2), scalar);
		}

		public static Quaternion ScalarMultiply(Quaternion input, float scalar)
		{
			return new Quaternion(input.x * scalar, input.y * scalar, input.z * scalar, input.w * scalar);
		}

		public static Quaternion Add(Quaternion p, Quaternion q)
		{
			return new Quaternion(p.x + q.x, p.y + q.y, p.z + q.z, p.w + q.w);
		}
	}
}
