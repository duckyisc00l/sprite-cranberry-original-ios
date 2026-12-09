using System.Collections;
using UnityEngine;

public class WinTrigger : MonoBehaviour
{
	private bool shot;

	public Enemy lebron;

	public Cinematic cin;

	private void OnTriggerEnter(Collider other)
	{
		if (!shot)
		{
			lebron.gameObject.SetActive(false);
			StartCoroutine(narrator(other));
			shot = true;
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
				new NarrationLine("Well, guess you saved huh", 10f),
				new NarrationLine("And even though Christmas is ruined for you, at least you're alive, right?", 10f),
				new NarrationLine("Either way thank you for playing this exuce of a game for the 'Screm Jam' of 2018!", 0f)
			};
			inter.StartNarrationSequence(lines);
			inter.newQuest(string.Empty);
			yield return new WaitForSeconds(25f);
			cin.exitScene();
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
			yield return null;
		}
	}
}
