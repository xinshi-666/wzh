Shader "Metro/Wayfinding"
{
    Properties { _MainTex("Font atlas",2D)="white"{} }
    SubShader {
        Tags {"Queue"="Transparent+1" "RenderType"="Transparent"}
        ZWrite Off
        ZTest LEqual
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f {float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR;};
            sampler2D _MainTex;
            v2f vert(appdata_full v){
                v2f o; o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;o.color=v.color;
                return o;
            }
            fixed4 frag(v2f i):SV_Target {
                fixed4 c=i.color;
                c.a*=tex2D(_MainTex,i.uv).a;
                return c;
            }
            ENDCG
        }
    }
}
