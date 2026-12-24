Shader "Metro/Commuter" {
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Interpolators {
                float4 pos:SV_POSITION;
                half3 tint:COLOR0;
                float3 normal:TEXCOORD0;
                float3 world:TEXCOORD1;
            };
            Interpolators vert(appdata_full v) {
                Interpolators o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.tint=v.color.rgb;
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                return o;
            }
            half4 frag(Interpolators i):SV_Target {
                float3 n=normalize(i.normal);
                float3 ray=_WorldSpaceCameraPos-i.world;
                float key=saturate(dot(n,float3(.41,.84,-.35)));
                float rim=pow(1-saturate(dot(normalize(ray),n)),3);
                half3 c=i.tint*(.72+.19*n.y+.24*key);
                c+=rim*half3(.075,.092,.102);
                return half4(lerp(c,half3(.64,.71,.76),saturate((length(ray)-9)*.0043)),1);
            }
            ENDCG
        }
    }
}
