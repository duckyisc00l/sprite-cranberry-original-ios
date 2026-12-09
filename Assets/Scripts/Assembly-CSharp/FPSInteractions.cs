using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityStandardAssets.Characters.FirstPerson;

public class FPSInteractions : MonoBehaviour
{
	public bool dead;

	private Coroutine currentnarration;

	private Coroutine narrationFade;

	private Coroutine questFade;

	private Coroutine ImSorry;

	public bool menuop;

	private bool canOPenMenu = true;

	public CanvasGroup narrator;

	public CanvasGroup fantaCounter;

	public CanvasGroup menu;

	public CanvasGroup dieMenu;

	public CanvasGroup quests;

	public CanvasGroup questText;

	public Text questLine;

	public GameObject bulletPrefab;

	public Transform bulletSpawn;

	public Text fantaNumber;

	public Text narratorText;

	public int fantas;

	public AudioClip throwww;

	public AudioListener sound;

	private void Start()
	{
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
		updateAtata();
		Time.timeScale = 1f;
		NarrationLine[] lines = new NarrationLine[2]
		{
			new NarrationLine("Being alone on the Christmas night isn't that bad when you think about it. Giving that you have the whole house in your possesion...", 10f),
			new NarrationLine("Oh, you probably should check the door. Don't rush opening though. We don't know who's on the other side, right?", 0f)
		};
		StartNarrationSequence(lines);
		ImSorry = StartCoroutine(horribleQuestStarterImSorry());
	}

	private void Fire()
	{
		GameObject gameObject = Object.Instantiate(bulletPrefab, bulletSpawn.position, bulletSpawn.rotation);
		gameObject.GetComponent<Rigidbody>().velocity = gameObject.transform.forward * 12f;
		Object.Destroy(gameObject, 2f);
	}

	private void Update()
	{
		if (TInput.GetMouseButtonDown(0) && fantas > 0)
		{
			Fire();
			fantas--;
			AudioSource audioSource = base.gameObject.AddComponent<AudioSource>();
			audioSource.clip = throwww;
			audioSource.Play();
			countFanta();
		}
		if (TInput.GetKeyDown(KeyCode.E))
		{
			Interact();
		}
		if (TInput.GetKeyDown(KeyCode.Space))
		{
		}
		if (TInput.GetKeyDown(KeyCode.Escape) && canOPenMenu)
		{
			if (!menuop)
			{
				base.gameObject.GetComponent<FirstPersonController>().enabled = false;
				Cursor.lockState = CursorLockMode.None;
				Cursor.visible = true;
				menu.alpha = 1f;
				menu.interactable = true;
				menu.blocksRaycasts = true;
				menuop = true;
			}
			else
			{
				base.gameObject.GetComponent<FirstPersonController>().enabled = true;
				Cursor.lockState = CursorLockMode.Locked;
				Cursor.visible = false;
				menu.alpha = 0f;
				menu.interactable = false;
				menu.blocksRaycasts = false;
				menuop = false;
			}
		}
	}

	private void shoot()
	{
		int layerMask = 1 << LayerMask.NameToLayer("Lebron");
		RaycastHit hitInfo;
		if (Physics.Raycast(Camera.main.transform.position, Camera.main.transform.TransformDirection(Vector3.forward), out hitInfo, 100f, layerMask))
		{
			Debug.DrawRay(base.transform.position, base.transform.TransformDirection(Vector3.forward) * hitInfo.distance, Color.yellow);
			Debug.Log("Did Hit");
			hitInfo.transform.gameObject.GetComponent<Enemy>().stun();
		}
		Debug.DrawRay(base.transform.position, base.transform.TransformDirection(Vector3.forward) * 1000f, Color.white);
		Debug.Log("Did not Hit");
	}

	private void Interact()
	{
		int layerMask = ~(1 << LayerMask.NameToLayer("Player"));
		RaycastHit hitInfo;
		if (Physics.Raycast(Camera.main.transform.position, Camera.main.transform.TransformDirection(Vector3.forward), out hitInfo, 1f, layerMask))
		{
			MonoBehaviour.print("Interacted with " + hitInfo.collider.gameObject.name);
			Debug.DrawRay(base.transform.position, base.transform.TransformDirection(Vector3.forward) * 1f, Color.white);
			if (hitInfo.collider.gameObject.GetComponent<InteractableObject>() != null && hitInfo.collider.gameObject.GetComponent<InteractableObject>().enabled)
			{
				hitInfo.collider.gameObject.GetComponent<InteractableObject>().Interact();
			}
		}
	}

	public void updateAtata()
	{
		MonoBehaviour.print("UPDATE DOC");
		AudioListener.volume = PlayerPrefs.GetFloat("Sound");
		base.gameObject.GetComponent<FirstPersonController>().m_MouseLook.XSensitivity = 2f * PlayerPrefs.GetFloat("Sens");
		base.gameObject.GetComponent<FirstPersonController>().m_MouseLook.YSensitivity = 2f * PlayerPrefs.GetFloat("Sens");
	}

	public void newNarration(string phrase)
	{
		narratorText.text = phrase;
		narrationFade = StartCoroutine(openNarrator());
	}

	public void newQuest(string line)
	{
		if (ImSorry != null)
		{
			StopCoroutine(ImSorry);
		}
		if (questFade != null)
		{
			StopCoroutine(questFade);
		}
		questFade = StartCoroutine(changeQuest(line));
	}

	public void countFanta()
	{
		fantaCounter.alpha = 1f;
		fantaNumber.text = "x" + fantas;
	}

	public void die()
	{
		StartCoroutine(dieSequence());
	}

	private IEnumerator changeQuest(string _line)
	{
		float elapsedTime = 0f;
		while (elapsedTime < 1f)
		{
			questText.alpha = Mathf.Lerp(1f, 0f, elapsedTime);
			elapsedTime += Time.deltaTime;
			yield return null;
		}
		questText.alpha = 0f;
		elapsedTime = 0f;
		questLine.text = _line;
		while (elapsedTime < 1f)
		{
			questText.alpha = Mathf.Lerp(0f, 1f, elapsedTime);
			elapsedTime += Time.deltaTime;
			yield return null;
		}
		questText.alpha = 1f;
	}

	private IEnumerator openNarrator()
	{
		float elapsedTime = 0f;
		while (elapsedTime < 1f)
		{
			narrator.alpha = Mathf.Lerp(0f, 1f, elapsedTime);
			elapsedTime += Time.deltaTime;
			yield return null;
		}
		MonoBehaviour.print("Ended open");
		narrator.alpha = 1f;
		yield return new WaitForSeconds(8f);
		StartCoroutine(closeNarrator());
		yield return null;
	}

	private IEnumerator closeNarrator()
	{
		MonoBehaviour.print("Fading");
		float elapsedTime = 0f;
		while (elapsedTime < 1f)
		{
			narrator.alpha = Mathf.Lerp(1f, 0f, elapsedTime);
			elapsedTime += Time.deltaTime;
			yield return null;
		}
		narrator.alpha = 0f;
		yield return null;
	}

	public void StartNarrationSequence(NarrationLine[] lines)
	{
		if (currentnarration != null)
		{
			StopCoroutine(currentnarration);
		}
		if (narrationFade != null)
		{
			StopCoroutine(narrationFade);
		}
		StopCoroutine("openNarrator");
		StopCoroutine("closeNarrator");
		narrator.alpha = 0f;
		currentnarration = StartCoroutine(narrationSequence(lines));
	}

	private IEnumerator dieSequence()
	{
		menu.alpha = 0f;
		menu.interactable = false;
		menu.blocksRaycasts = false;
		menuop = false;
		canOPenMenu = false;
		yield return new WaitForSeconds(0.2f);
		base.gameObject.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
		base.gameObject.GetComponent<Animator>().SetTrigger("Die");
		base.gameObject.GetComponent<CharacterController>().enabled = false;
		base.gameObject.GetComponent<FirstPersonController>().enabled = false;
		yield return new WaitForSeconds(1f);
		float elapsedTime = 0f;
		while (elapsedTime < 1f)
		{
			dieMenu.alpha = Mathf.Lerp(0f, 1f, elapsedTime);
			elapsedTime += Time.deltaTime;
			yield return null;
		}
		dieMenu.alpha = 1f;
		dieMenu.interactable = true;
		dieMenu.blocksRaycasts = true;
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
	}

	private IEnumerator narrationSequence(NarrationLine[] sequence = null)
	{
		for (int i = 0; i < sequence.Length; i++)
		{
			newNarration(sequence[i].mainText);
			yield return new WaitForSeconds(sequence[i].delay);
		}
	}

	private IEnumerator horribleQuestStarterImSorry()
	{
		yield return new WaitForSeconds(20f);
		newQuest("Check the door");
	}
}
