Shader "Hidden/GlowCmdShader" {
	Properties {
	}
	SubShader {
		Tags { "RenderType"="Opaque" }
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
