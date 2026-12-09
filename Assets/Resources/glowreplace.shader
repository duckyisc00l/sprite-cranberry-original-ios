Shader "Hidden/GlowReplace" {
	Properties {
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Glowable"="True" }
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			fixed4 _GlowColor;
			float4 vert(float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(v); }
			fixed4 frag() : SV_Target { return _GlowColor; }
			ENDCG
		}
	}
}
