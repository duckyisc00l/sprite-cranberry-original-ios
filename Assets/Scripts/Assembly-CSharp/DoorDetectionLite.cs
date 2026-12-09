using UnityEngine;

[HelpURL("https://alexdoorsystem.github.io/liteversion/")]
public class DoorDetectionLite : MonoBehaviour
{
	public GameObject TextPrefab;

	[HideInInspector]
	public GameObject TextPrefabInstance;

	[HideInInspector]
	public bool TextActive;

	public GameObject CrosshairPrefab;

	[HideInInspector]
	public GameObject CrosshairPrefabInstance;

	public float Reach = 4f;

	[HideInInspector]
	public bool InReach;

	public string Character = "e";

	public Color DebugRayColor;

	private void Start()
	{
		base.gameObject.name = "Player";
		base.gameObject.tag = "Player";
		if (CrosshairPrefab == null)
		{
			Debug.Log("<color=yellow><b>No CrosshairPrefab was found.</b></color>");
		}
		else
		{
			CrosshairPrefabInstance = Object.Instantiate(CrosshairPrefab);
			CrosshairPrefabInstance.transform.SetParent(base.transform, true);
		}
		if (TextPrefab == null)
		{
			Debug.Log("<color=yellow><b>No TextPrefab was found.</b></color>");
		}
	}

	private void Update()
	{
		Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
		RaycastHit hitInfo;
		if (Physics.Raycast(ray, out hitInfo, Reach))
		{
			if (hitInfo.collider.tag == "Door")
			{
				InReach = true;
				if (!TextActive && TextPrefab != null)
				{
					TextPrefabInstance = Object.Instantiate(TextPrefab);
					TextActive = true;
					TextPrefabInstance.transform.SetParent(base.transform, true);
				}
				GameObject gameObject = hitInfo.transform.gameObject;
				DoorRotationLite component = gameObject.GetComponent<DoorRotationLite>();
				if (TInput.GetKey(Character) && !hitInfo.collider.GetComponent<DoorRotationLite>().broken && !component.RotationPending)
				{
					StartCoroutine(hitInfo.collider.GetComponent<DoorRotationLite>().Move());
				}
			}
			else
			{
				InReach = false;
				if (TextActive)
				{
					Object.DestroyImmediate(TextPrefabInstance);
					TextActive = false;
				}
			}
		}
		else
		{
			InReach = false;
			if (TextActive)
			{
				Object.DestroyImmediate(TextPrefabInstance);
				TextActive = false;
			}
		}
		Debug.DrawRay(ray.origin, ray.direction * Reach, DebugRayColor);
	}
}
