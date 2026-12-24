Shader "Metro/ScanOverlay" {
    SubShader {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
        Pass {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct V { float4 vertex:POSITION; fixed4 color:COLOR; };
            struct F { float4 pos:SV_POSITION; fixed4 color:COLOR; };
            F vert(V v){ F o; o.pos=UnityObjectToClipPos(v.vertex); o.color=v.color; return o; }
            fixed4 frag(F i):SV_Target {return i.color;}
            ENDCG
        }
    }
}
