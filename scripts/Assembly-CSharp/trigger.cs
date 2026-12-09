using System.Collections;
using UnityEngine;

public class trigger : MonoBehaviour
{
	private bool shot;

	public Cinematic cin;

	public Enemy lebron;

	private Coroutine knock;

	private void Start()
	{
		lebron.gameObject.GetComponent<AudioSource>().volume = 0.12f;
		StartCoroutine(knockSequence());
	}

	private void Update()
	{
	}

	private void OnTriggerEnter(Collider other)
	{
		if (!shot)
		{
			base.gameObject.GetComponent<BoxCollider>().enabled = false;
			StartCoroutine(narrator(other));
			shot = true;
			lebron.playSound(lebron.attack);
			lebron.StartCoroutine(lebron.cinematicWait());
			cin.StartCoroutine(cin.lightsDelay());
		}
	}

	private IEnumerator knockSequence()
	{
		if (!shot)
		{
			lebron.playSound(lebron.knock);
			yield return new WaitForSeconds(3f);
			StartCoroutine(knockSequence());
		}
	}

	private IEnumerator narrator(Collider _other)
	{
		FPSInteractions component;
		FPSInteractions inter = (component = _other.gameObject.GetComponent<FPSInteractions>());
		if ((bool)component)
		{
			NarrationLine[] lines = new NarrationLine[3]
			{
				new NarrationLine("Oh no. It's Lakh'broan Jah'mes, the cranberry ghost. You should hide and find a way to deal with him.", 12f),
				new NarrationLine("Weird rumor, I know. But I heard he fears FANTA. We aren't losing anything trying this are we? I remember we still got some in the kitchen.", 15f),
				new NarrationLine("Just in case you were questioning voices inside your head - I am your kind Christmas spirit, you're welcome.", 0f)
			};
			inter.StartNarrationSequence(lines);
			inter.newQuest("Find something to fight the ghost");
			yield return new WaitForSeconds(10f);
		}
	}
}
