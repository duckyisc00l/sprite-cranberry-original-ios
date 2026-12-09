using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Cinematic : MonoBehaviour
{
	public Slider sound;

	public Slider sensa;

	public FPSInteractions player;

	public GameObject lights;

	public GameObject highlights;

	public GameObject fantas;

	public AudioClip creepy;

	private void Start()
	{
	}

	private void Update()
	{
	}

	public IEnumerator lightsDelay()
	{
		yield return new WaitForSeconds(5f);
		base.gameObject.GetComponent<AudioSource>().clip = creepy;
		base.gameObject.GetComponent<AudioSource>().volume = 0.3f;
		base.gameObject.GetComponent<AudioSource>().Play();
		for (int i = 0; i < lights.transform.childCount; i++)
		{
			lights.transform.GetChild(i).GetComponentInChildren<Light>().intensity = 0f;
		}
		for (int j = 0; j < fantas.transform.childCount; j++)
		{
			fantas.transform.GetChild(j).GetComponent<InteractableObject>().enabled = true;
			fantas.transform.GetChild(j).GetComponent<GlowObject>().enabled = true;
		}
		highlights.GetComponent<Light>().enabled = true;
	}

	public void reloadScene()
	{
		SceneManager.LoadScene("House");
	}

	public void exitScene()
	{
		SceneManager.LoadScene("MainMenu");
	}

	public void chage()
	{
		PlayerPrefs.SetFloat("Sound", sound.value);
		PlayerPrefs.SetFloat("Sens", sensa.value);
		player.updateAtata();
	}
}
