using System.Collections.Generic;
using UnityEngine;

public class GlowObject : MonoBehaviour
{
	public Color GlowColor;

	public float LerpFactor = 10f;

	public bool On;

	private bool lerping = true;

	private List<Material> _materials = new List<Material>();

	private Color _currentColor;

	private Color _targetColor;

	public Renderer[] Renderers { get; private set; }

	public Color CurrentColor
	{
		get
		{
			return _currentColor;
		}
	}

	private void Start()
	{
		Renderers = GetComponentsInChildren<Renderer>();
		Renderer[] renderers = Renderers;
		foreach (Renderer renderer in renderers)
		{
			_materials.AddRange(renderer.materials);
		}
	}

	public void enableGlow()
	{
		if (!On)
		{
			_targetColor = GlowColor;
			lerping = true;
			On = true;
		}
	}

	public void disableGlow()
	{
		_targetColor = Color.black;
		lerping = true;
		On = false;
	}

	private void Update()
	{
		if (Vector3.Distance(base.gameObject.transform.position, Camera.main.transform.position) < 1.5f)
		{
			enableGlow();
		}
		else
		{
			disableGlow();
		}
		if (lerping)
		{
			_currentColor = Color.Lerp(_currentColor, _targetColor, Time.deltaTime * LerpFactor);
			for (int i = 0; i < _materials.Count; i++)
			{
				_materials[i].SetColor("_GlowColor", _currentColor);
			}
			if (_currentColor.Equals(_targetColor))
			{
				lerping = false;
			}
		}
	}
}
