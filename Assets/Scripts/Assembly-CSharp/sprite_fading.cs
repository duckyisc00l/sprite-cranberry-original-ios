using UnityEngine;

public class sprite_fading : MonoBehaviour
{
	private SpriteRenderer spriteRenderer;

	public float lifeSpan = 30f;

	public float alpha = 1f;

	public float life;

	private void Start()
	{
		spriteRenderer = GetComponent<SpriteRenderer>();
		life = lifeSpan;
	}

	private void Update()
	{
		life -= Time.deltaTime;
		if (life <= 0f)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		alpha = life / lifeSpan;
		spriteRenderer.color = new Color(spriteRenderer.color.r, spriteRenderer.color.g, spriteRenderer.color.b, alpha);
	}
}
