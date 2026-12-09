using System;
using UnityEngine;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field, Inherited = true)]
public class ConditionalHideAttribute : PropertyAttribute
{
	public string ConditionalSourceField = string.Empty;

	public string ConditionalSourceField2 = string.Empty;

	public bool HideInInspector;

	public bool Inverse;

	public ConditionalHideAttribute(string conditionalSourceField)
	{
		ConditionalSourceField = conditionalSourceField;
		HideInInspector = false;
		Inverse = false;
	}

	public ConditionalHideAttribute(string conditionalSourceField, bool hideInInspector)
	{
		ConditionalSourceField = conditionalSourceField;
		HideInInspector = hideInInspector;
		Inverse = false;
	}

	public ConditionalHideAttribute(string conditionalSourceField, bool hideInInspector, bool inverse)
	{
		ConditionalSourceField = conditionalSourceField;
		HideInInspector = hideInInspector;
		Inverse = inverse;
	}

	public ConditionalHideAttribute(bool hideInInspector = false)
	{
		ConditionalSourceField = string.Empty;
		HideInInspector = hideInInspector;
		Inverse = false;
	}

	public ConditionalHideAttribute(string conditionalSourceField, string conditionalSourceField2, bool hideInInspector, bool inverse)
	{
		ConditionalSourceField = conditionalSourceField;
		ConditionalSourceField2 = conditionalSourceField2;
		HideInInspector = hideInInspector;
		Inverse = inverse;
	}

	public ConditionalHideAttribute(string conditionalSourceField, string conditionalSourceField2)
	{
		ConditionalSourceField = conditionalSourceField;
		ConditionalSourceField2 = conditionalSourceField2;
		HideInInspector = false;
		Inverse = false;
	}

	public ConditionalHideAttribute(string conditionalSourceField, string conditionalSourceField2, bool hideInInspector)
	{
		ConditionalSourceField = conditionalSourceField;
		ConditionalSourceField2 = conditionalSourceField2;
		HideInInspector = hideInInspector;
		Inverse = false;
	}
}
