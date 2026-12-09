using UnityEngine;

public class MouseLook : MonoBehaviour
{
	private Vector2 _mouseAbsolute;

	private Vector2 _smoothMouse;

	public Vector2 sensitivity = new Vector2(2f, 2f);

	public Vector2 Smoothing = new Vector2(2f, 2f);

	public Vector2 clampInDegrees = new Vector2(360f, 180f);

	public Vector2 targetDirection;

	public Vector2 targetCharacterDirection;

	public GameObject characterBody;

	private void Start()
	{
		targetDirection = base.transform.localRotation.eulerAngles;
		if ((bool)characterBody)
		{
			targetCharacterDirection = characterBody.transform.localRotation.eulerAngles;
		}
	}

	private void Update()
	{
		Quaternion quaternion = Quaternion.Euler(targetDirection);
		Quaternion quaternion2 = Quaternion.Euler(targetCharacterDirection);
		Vector2 a = new Vector2(TInput.GetAxisRaw("Mouse X"), TInput.GetAxisRaw("Mouse Y"));
		a = Vector2.Scale(a, new Vector2(sensitivity.x * Smoothing.x, sensitivity.y * Smoothing.y));
		_smoothMouse.x = Mathf.Lerp(_smoothMouse.x, a.x, 1f / Smoothing.x);
		_smoothMouse.y = Mathf.Lerp(_smoothMouse.y, a.y, 1f / Smoothing.y);
		_mouseAbsolute += _smoothMouse;
		if (clampInDegrees.x < 360f)
		{
			_mouseAbsolute.x = Mathf.Clamp(_mouseAbsolute.x, (0f - clampInDegrees.x) * 0.5f, clampInDegrees.x * 0.5f);
		}
		Quaternion localRotation = Quaternion.AngleAxis(0f - _mouseAbsolute.y, quaternion * Vector3.right);
		base.transform.localRotation = localRotation;
		if (clampInDegrees.y < 360f)
		{
			_mouseAbsolute.y = Mathf.Clamp(_mouseAbsolute.y, (0f - clampInDegrees.y) * 0.5f, clampInDegrees.y * 0.5f);
		}
		base.transform.localRotation *= quaternion;
		if ((bool)characterBody)
		{
			Quaternion localRotation2 = Quaternion.AngleAxis(_mouseAbsolute.x, characterBody.transform.up);
			characterBody.transform.localRotation = localRotation2;
			characterBody.transform.localRotation *= quaternion2;
		}
		else
		{
			Quaternion quaternion3 = Quaternion.AngleAxis(_mouseAbsolute.x, base.transform.InverseTransformDirection(Vector3.up));
			base.transform.localRotation *= quaternion3;
		}
	}
}
