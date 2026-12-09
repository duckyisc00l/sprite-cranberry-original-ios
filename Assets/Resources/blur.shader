Shader "Hidden/Blur" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
	}
	CGINCLUDE
	#include "UnityCG.cginc"
	sampler2D _MainTex;
	float2 _BlurSize;
	struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
	v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
	fixed4 blur(float2 uv, float2 dir) {
		fixed4 c = tex2D(_MainTex, uv) * 0.227027;
		c += tex2D(_MainTex, uv + dir * 1.3846153) * 0.3162162;
		c += tex2D(_MainTex, uv - dir * 1.3846153) * 0.3162162;
		c += tex2D(_MainTex, uv + dir * 3.2307692) * 0.0702703;
		c += tex2D(_MainTex, uv - dir * 3.2307692) * 0.0702703;
		return c;
	}
	fixed4 fragH(v2f i) : SV_Target { return blur(i.uv, float2(_BlurSize.x, 0)); }
	fixed4 fragV(v2f i) : SV_Target { return blur(i.uv, float2(0, _BlurSize.y)); }
	ENDCG
	SubShader {
		Cull Off ZWrite Off ZTest Always
		Pass { CGPROGRAM
			#pragma vertex vert
			#pragma fragment fragH
			ENDCG }
		Pass { CGPROGRAM
			#pragma vertex vert
			#pragma fragment fragV
			ENDCG }
	}
}
