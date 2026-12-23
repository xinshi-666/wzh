Shader "Metro/Footprint"
{
    Properties { _Color("Color",Color)=(0.03,0.05,0.07,0.45) }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            float4 _Color;
            v2f vert(appdata_base v) {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex);o.uv=2*v.texcoord.xy-1;return o;
            }
            float4 frag(v2f i):SV_Target {
                float w=saturate(1-dot(i.uv,i.uv));
                return float4(_Color.rgb,_Color.a*w*w);
            }
            ENDCG
        }
    }
}
