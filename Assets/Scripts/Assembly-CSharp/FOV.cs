using System;
using UnityEngine;

public class FOV : MonoBehaviour
{
	public float viewRadius;

	[Range(0f, 360f)]
	public float viewAngle;

	public LayerMask target;

	public Vector3 dirFromAngle(float degrees, bool angleGlobal)
	{
		if (!angleGlobal)
		{
			degrees += base.transform.eulerAngles.y;
		}
		return new Vector3(Mathf.Sin(degrees * ((float)Math.PI / 180f)), 0f, Mathf.Cos(degrees * ((float)Math.PI / 180f)));
	}

	private void findPlayer()
	{
		RaycastHit hitInfo;
		if (!Physics.SphereCast(base.transform.position, viewRadius, Vector3.zero, out hitInfo, viewRadius, 1 << (int)target))
		{
			return;
		}
		GameObject gameObject = hitInfo.transform.gameObject;
		Vector3 normalized = (gameObject.transform.position - base.transform.position).normalized;
		if (Vector3.Angle(base.transform.forward, normalized) < viewAngle / 2f)
		{
			float maxDistance = Vector3.Distance(base.transform.position, gameObject.transform.position);
			if (!Physics.Raycast(base.transform.position, normalized, maxDistance, 1 << (int)target))
			{
			}
		}
	}
}
