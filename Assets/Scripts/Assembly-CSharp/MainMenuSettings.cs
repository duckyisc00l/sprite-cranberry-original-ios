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
		// iOS ignores Application.Quit, so the port closes the app itself (iPhone port)
#if UNITY_IOS && !UNITY_EDITOR
		PlayerPrefs.Save();
		ThirstiestExitApp();
#endif
		Application.Quit();
	}

#if UNITY_IOS && !UNITY_EDITOR
	[System.Runtime.InteropServices.DllImport("__Internal")]
	private static extern void ThirstiestExitApp();
#endif
}
