using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
	public Transform LookTransform;

	public Vector3 Gravity = Vector3.down * 9.81f;

	public float RotationRate = 0.1f;

	public float Velocity = 8f;

	public float GroundControl = 1f;

	public float AirControl = 0.2f;

	public float JumpVelocity = 5f;

	public float GroundHeight = 1.1f;

	private bool jump;

	private void Start()
	{
		GetComponent<Rigidbody>().freezeRotation = true;
		GetComponent<Rigidbody>().useGravity = false;
	}

	private void Update()
	{
		jump = jump || TInput.GetButtonDown("Jump");
	}

	private void FixedUpdate()
	{
		bool flag = Physics.Raycast(base.transform.position, Gravity.normalized, GroundHeight);
		Vector3 forward = Vector3.Cross(Gravity, base.transform.right);
		Quaternion b = Quaternion.LookRotation(forward, -Gravity);
		GetComponent<Rigidbody>().rotation = Quaternion.Lerp(GetComponent<Rigidbody>().rotation, b, RotationRate);
		Vector3 normalized = Vector3.Cross(base.transform.up, -LookTransform.right).normalized;
		Vector3 normalized2 = Vector3.Cross(base.transform.up, LookTransform.forward).normalized;
		Vector3 direction = (normalized * TInput.GetAxis("Vertical") + normalized2 * TInput.GetAxis("Horizontal")) * Velocity;
		Vector3 vector = base.transform.InverseTransformDirection(GetComponent<Rigidbody>().velocity);
		Vector3 vector2 = base.transform.InverseTransformDirection(direction) - vector;
		vector2 = Vector3.ClampMagnitude(vector2, (!flag) ? AirControl : GroundControl);
		vector2.y = ((!jump || !flag) ? 0f : (0f - vector.y + JumpVelocity));
		vector2 = base.transform.TransformDirection(vector2);
		GetComponent<Rigidbody>().AddForce(vector2, ForceMode.VelocityChange);
		GetComponent<Rigidbody>().AddForce(Gravity * GetComponent<Rigidbody>().mass);
		jump = false;
	}
}
