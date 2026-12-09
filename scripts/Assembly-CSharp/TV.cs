using UnityEngine;

public class TV : InteractableObject
{
	public GameObject player;

	public AudioSource sound;

	public GameObject screen;

	private bool on = true;

	private void Start()
	{
	}

	private void LateUpdate()
	{
		if (on)
		{
			float volume = sound.volume;
			RaycastHit hitInfo;
			Physics.Linecast(base.gameObject.transform.position, player.transform.position, out hitInfo);
			if (hitInfo.collider.gameObject.layer == LayerMask.NameToLayer("Player"))
			{
				float volume2 = sound.volume;
				sound.volume = Mathf.Lerp(sound.volume, 0.1f, Time.deltaTime * 2f);
			}
			else
			{
				sound.volume = Mathf.Lerp(sound.volume, 0.02f, Time.deltaTime * 2f);
			}
		}
	}

	public override void Interact()
	{
		MonoBehaviour.print("Turned off");
		base.Interact();
		on = !on;
		screen.SetActive(!screen.activeSelf);
		sound.gameObject.SetActive(!sound.gameObject.activeSelf);
	}
}
