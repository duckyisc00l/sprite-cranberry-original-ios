Shader "Hidden/GlowComposite" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
	}
	SubShader {
		Cull Off ZWrite Off ZTest Always
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _MainTex;
			float4 _MainTex_TexelSize;
			sampler2D _GlowPrePassTex;
			sampler2D _GlowBlurredTex;
			float _Intensity;
			struct v2f { float4 pos : SV_POSITION; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; };
			v2f vert(appdata_img v) {
				v2f o; o.pos = UnityObjectToClipPos(v.vertex);
				o.uv0 = v.texcoord; o.uv1 = v.texcoord;
				#if UNITY_UV_STARTS_AT_TOP
				if (_MainTex_TexelSize.y < 0) o.uv1.y = 1 - o.uv1.y;
				#endif
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				fixed4 col = tex2D(_MainTex, i.uv0);
				fixed4 glow = max(0, tex2D(_GlowBlurredTex, i.uv1) - tex2D(_GlowPrePassTex, i.uv1));
				return col + glow * _Intensity;
			}
			ENDCG
		}
	}
}
