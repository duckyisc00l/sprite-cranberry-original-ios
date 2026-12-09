using UnityEngine;
using UnityEngine.AI;

public class Angry : MonoBehaviour
{
	public Enemy lebron;

	public GameObject player;

	private bool shot;

	public AudioClip clu;

	private void Start()
	{
	}

	private void Update()
	{
		if (shot)
		{
			MonoBehaviour.print("IM SO MAD");
			lebron.gameObject.GetComponent<NavMeshAgent>().destination = player.transform.position;
			lebron.lockPlayer();
			lebron.runspeed = 8f;
			lebron.gameObject.GetComponent<NavMeshAgent>().speed = 8f;
			lebron.mad = true;
			lebron.cinematic = false;
			lebron.patroling = false;
			lebron.breaking = false;
			lebron.locked = true;
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other.GetComponent<FPSInteractions>() != null && !shot)
		{
			shot = true;
			AudioSource audioSource = lebron.gameObject.AddComponent<AudioSource>();
			audioSource.spatialBlend = 1f;
			audioSource.clip = clu;
			audioSource.loop = true;
			audioSource.Play();
		}
	}
}
