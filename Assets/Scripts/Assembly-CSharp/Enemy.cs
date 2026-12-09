using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityStandardAssets.Characters.FirstPerson;

public class Enemy : MonoBehaviour
{
	public float runspeed = 3.5f;

	private NavMeshAgent enemy;

	public GameObject player;

	public bool canMove = true;

	public GameObject patrolPoints;

	public bool stunned;

	public bool patroling;

	public bool locked;

	public bool breaking;

	public bool cinematic;

	public GameObject doorToBreak;

	public GameObject[] doors;

	private Transform patrolPoint;

	[Header("Vision")]
	public float viewRadius;

	[Range(0f, 360f)]
	public float viewAngle;

	public LayerMask target;

	[Header("Audio")]
	public AudioClip[] presence;

	public AudioClip kill;

	public AudioClip attack;

	public AudioClip doorBreak;

	public AudioClip knock;

	public AudioClip down;

	public bool mad;

	private Animator controller;

	private void Start()
	{
		controller = base.gameObject.GetComponent<Animator>();
		if (player == null)
		{
		}
		enemy = base.gameObject.GetComponent<NavMeshAgent>();
		enemy.Warp(base.gameObject.transform.position);
		cinematic = true;
	}

	private void Update()
	{
		controller.SetFloat("Speed", enemy.velocity.magnitude);
		if (cinematic || stunned)
		{
			return;
		}
		if (findPlayer())
		{
			breaking = false;
			doorToBreak = null;
			patroling = false;
		}
		if (!breaking)
		{
			if (!locked)
			{
				findPlayer();
				if (!patroling && Vector3.Distance(base.gameObject.transform.position, enemy.destination) < 2f)
				{
					StartCoroutine(lostSequence());
				}
			}
			else
			{
				if (Vector3.Distance(base.gameObject.transform.position, enemy.destination) < 1.8f && Vector3.Distance(base.gameObject.transform.position, player.transform.position) < 1.8f && !stunned)
				{
					StartCoroutine(murder());
				}
				NavMeshHit hit;
				enemy.SamplePathPosition(-1, 0f, out hit);
				if (hit.mask == NavMesh.GetAreaFromName("Break"))
				{
					MonoBehaviour.print("Breaking door");
				}
				enemy.destination = player.transform.position;
				if (!mad && !findPlayer())
				{
					losePlayer();
					MonoBehaviour.print("Lost player, moving to last point");
					enemy.destination = player.transform.position;
					enemy.isStopped = false;
				}
			}
			if (patroling && Vector3.Distance(base.gameObject.transform.position, enemy.destination) < 2f)
			{
				patroling = false;
				scanForPlayer();
			}
		}
		else if (Vector3.Distance(base.gameObject.transform.position, enemy.destination) < 0.01f)
		{
			if (Vector3.Distance(base.gameObject.transform.position, doorToBreak.transform.position) < 1.5f)
			{
				StartCoroutine(doorBreakSequence(doorToBreak));
				return;
			}
			doorToBreak = null;
			breaking = false;
		}
	}

	public void stun()
	{
		StartCoroutine(stunSequence());
		base.gameObject.GetComponent<Animator>().SetBool("Stunned", true);
		base.gameObject.GetComponent<AudioSource>().clip = down;
		base.gameObject.GetComponent<AudioSource>().Play();
	}

	private void patrol()
	{
		NavMeshPath path = new NavMeshPath();
		List<Transform> list = new List<Transform>();
		for (int i = 0; i < patrolPoints.transform.childCount; i++)
		{
			if (enemy.CalculatePath(patrolPoints.transform.GetChild(i).position, path))
			{
				list.Add(patrolPoints.transform.GetChild(i));
			}
		}
		if (list.Count > 0)
		{
			patrolPoint = list[UnityEngine.Random.Range(0, list.Count)];
			enemy.destination = patrolPoint.position;
			patroling = true;
		}
	}

	private void scanForPlayer()
	{
		if (!findPlayer())
		{
			if (UnityEngine.Random.Range(0, 4) > 1)
			{
				StartCoroutine(rageSequence());
			}
			else
			{
				patrol();
			}
		}
	}

	public void lockPlayer()
	{
		if (!locked)
		{
			patroling = false;
			locked = true;
			enemy.isStopped = true;
			enemy.destination = player.transform.position;
			enemy.isStopped = false;
			base.gameObject.GetComponent<Animator>().SetBool("locked", true);
			enemy.speed = runspeed;
			base.gameObject.GetComponent<AudioSource>().clip = attack;
			base.gameObject.GetComponent<AudioSource>().Play();
		}
	}

	private void losePlayer()
	{
		locked = false;
		enemy.isStopped = true;
		base.gameObject.GetComponent<Animator>().SetBool("locked", false);
		enemy.speed = 1.4f;
	}

	public Vector3 dirFromAngle(float degrees, bool angleGlobal)
	{
		if (!angleGlobal)
		{
			degrees += base.transform.eulerAngles.y;
		}
		return new Vector3(Mathf.Sin(degrees * ((float)Math.PI / 180f)), 0f, Mathf.Cos(degrees * ((float)Math.PI / 180f)));
	}

	private bool findPlayer()
	{
		if (Vector3.Distance(base.gameObject.transform.position, player.transform.position) < 4f)
		{
			NavMeshPath path = new NavMeshPath();
			if (enemy.CalculatePath(player.transform.position, path))
			{
				lockPlayer();
				return true;
			}
		}
		int layerMask = 1 << LayerMask.NameToLayer("Player");
		Collider[] array = Physics.OverlapSphere(base.gameObject.transform.position, viewRadius, layerMask);
		if (array.Length > 0)
		{
			GameObject gameObject = array[0].gameObject;
			GameObject gameObject2 = gameObject.transform.gameObject;
			Vector3 position = gameObject2.transform.position;
			position.y += 0.8f;
			Vector3 normalized = (position - base.transform.position).normalized;
			if (Vector3.Angle(base.transform.forward, normalized) < viewAngle / 2f)
			{
				float maxDistance = Vector3.Distance(base.transform.position, gameObject2.transform.position);
				int layerMask2 = ~((1 << LayerMask.NameToLayer("Lebron")) & (1 << LayerMask.NameToLayer("Window")));
				RaycastHit hitInfo;
				if (Physics.Raycast(base.transform.position, normalized, out hitInfo, maxDistance, layerMask2) && hitInfo.collider.gameObject.layer == LayerMask.NameToLayer("Player"))
				{
					NavMeshPath path2 = new NavMeshPath();
					if (enemy.CalculatePath(gameObject.transform.position, path2))
					{
						lockPlayer();
						return true;
					}
					StartCoroutine(rageSequence());
				}
			}
		}
		return false;
	}

	private void smashDoor(GameObject door)
	{
		MonoBehaviour.print("Smashing door");
		playSound(doorBreak);
		door.gameObject.GetComponent<DoorRotationLite>().Move();
		breaking = false;
	}

	private IEnumerator murder()
	{
		player.GetComponent<FirstPersonController>().enabled = false;
		enemy.isStopped = true;
		if (!player.GetComponent<FPSInteractions>().dead)
		{
			playSound(kill);
			Quaternion rotation = Quaternion.LookRotation(player.transform.position - base.transform.position, Vector3.up);
			rotation.z = base.gameObject.transform.rotation.z;
			rotation.x = base.gameObject.transform.rotation.x;
			base.gameObject.transform.rotation = rotation;
			player.GetComponent<FPSInteractions>().dead = true;
			controller.SetTrigger("Door");
			Transform lookDir = base.gameObject.transform;
			lookDir.position += new Vector3(0f, 1f, 0f);
			player.transform.LookAt(lookDir, Vector3.up);
			yield return new WaitForSeconds(1f);
			player.GetComponent<FPSInteractions>().die();
		}
	}

	private IEnumerator doorBreakSequence(GameObject door)
	{
		base.gameObject.transform.rotation = Quaternion.LookRotation(Vector3.Normalize(door.transform.position - base.gameObject.transform.position), Vector3.up);
		enemy.isStopped = true;
		breaking = false;
		base.gameObject.GetComponent<Animator>().SetTrigger("Door");
		yield return new WaitForSeconds(1f);
		MonoBehaviour.print("Smashing door");
		playSound(doorBreak);
		door.gameObject.GetComponent<DoorRotationLite>().StartCoroutine(door.gameObject.GetComponent<DoorRotationLite>().Move());
		door.gameObject.GetComponent<DoorRotationLite>().broken = true;
		door.tag = "BrokenDoor";
		yield return new WaitForSeconds(2f);
		enemy.isStopped = false;
		doorToBreak = null;
		breaking = false;
	}

	private IEnumerator idleBehaviorUpdate()
	{
		yield return null;
	}

	private IEnumerator rageSequence()
	{
		if (!breaking)
		{
			for (int i = 0; i < doors.Length; i++)
			{
				doorToBreak = doors[i];
				Transform transform = doors[i].transform.Find("Knock1").transform;
				Transform transform2 = doors[i].transform.Find("Knock1 (1)").transform;
				Vector3 vector = doors[i].transform.root.TransformDirection(transform.transform.position);
				Vector3 vector2 = doors[i].transform.root.TransformDirection(transform2.transform.position);
				enemy.destination = doors[i].transform.root.TransformDirection(transform.transform.position);
				enemy.isStopped = false;
				NavMeshPath path = new NavMeshPath();
				if (!doorToBreak.GetComponent<DoorRotationLite>().broken && !doorToBreak.GetComponent<DoorRotationLite>().open)
				{
					if (enemy.CalculatePath(vector, path))
					{
						doorToBreak = doors[i];
						MonoBehaviour.print("breaking door " + doors[i]);
						enemy.destination = vector;
						enemy.isStopped = false;
						breaking = true;
						break;
					}
					if (enemy.CalculatePath(vector2, path))
					{
						doorToBreak = doors[i];
						MonoBehaviour.print("breaking door " + doors[i]);
						enemy.destination = vector2;
						enemy.isStopped = false;
						breaking = true;
						break;
					}
				}
			}
		}
		yield return new WaitForSeconds(10f);
		StartCoroutine(rageSequence());
	}

	private IEnumerator stunSequence()
	{
		base.gameObject.GetComponent<CapsuleCollider>().enabled = false;
		stunned = true;
		enemy.isStopped = true;
		canMove = false;
		yield return new WaitForSeconds(5f);
		canMove = true;
		enemy.isStopped = false;
		base.gameObject.GetComponent<Animator>().SetBool("Stunned", false);
		stunned = false;
		base.gameObject.GetComponent<CapsuleCollider>().enabled = true;
	}

	private IEnumerator lostSequence()
	{
		MonoBehaviour.print("Starting lost sequence");
		yield return new WaitForSeconds(3f);
		if (UnityEngine.Random.Range(0, 4) > 3)
		{
			StartCoroutine(rageSequence());
		}
		else
		{
			patroling = true;
		}
	}

	private IEnumerator presenceCooldown()
	{
		if (!locked && UnityEngine.Random.Range(0, 4) > 1)
		{
			playSound(presence[UnityEngine.Random.Range(0, presence.Length)]);
			yield return new WaitForSeconds(10f);
			StartCoroutine(presenceCooldown());
		}
		yield return new WaitForSeconds(10f);
		StartCoroutine(presenceCooldown());
	}

	public IEnumerator cinematicWait()
	{
		yield return new WaitForSeconds(2f);
		base.gameObject.GetComponent<AudioSource>().volume = 1f;
		cinematic = false;
		rageSequence();
	}

	public void playSound(AudioClip clip)
	{
		base.gameObject.GetComponent<AudioSource>().clip = clip;
		base.gameObject.GetComponent<AudioSource>().Play();
	}

	private void OnCollisionEnter(Collision col)
	{
		if (col.gameObject.layer == LayerMask.NameToLayer("FANTA"))
		{
			stun();
			UnityEngine.Object.Destroy(col.gameObject);
		}
	}
}
