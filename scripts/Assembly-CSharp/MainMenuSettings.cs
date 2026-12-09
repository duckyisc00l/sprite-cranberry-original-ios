using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuSettings : MonoBehaviour
{
	public Slider sound;

	public Slider sensa;

	private void Start()
	{
		PlayerPrefs.SetFloat("Sound", 1f);
		PlayerPrefs.SetFloat("Sens", 1f);
	}

	private void Update()
	{
	}

	public void chage()
	{
		PlayerPrefs.SetFloat("Sound", sound.value);
		PlayerPrefs.SetFloat("Sens", sensa.value);
		AudioListener.volume = sound.value;
	}

	public void play()
	{
		SceneManager.LoadScene("House");
	}

	public void exitgame()
	{
		Application.Quit();
	}
}
