Shader "Metro/Concourse"
{
    Properties {
        _Color("Albedo",Color)=(1,1,1,1)
        _Kind("Surface",Float)=0
        _MainTex("Albedo map",2D)="white"{}
    }
    SubShader {
        Tags {"RenderType"="Opaque"}
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 vertex:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float2 uv:TEXCOORD2; float4 proj:TEXCOORD3; };
            sampler2D _MainTex, _StationMirror;
            float4 _Color;
            float _Kind, _MirrorWeight;
            v2f vert(appdata_base v) {
                v2f o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.uv=v.texcoord.xy; o.proj=ComputeScreenPos(o.vertex);
                return o;
            }
            float hash(float2 x) {
                float3 h = frac(float3(x.xyx)*float3(.1031,.1030,.0973));
                h+=dot(h,h.yzx+33.33);
                return frac((h.x+h.y)*h.z);
            }
            float groove(float2 p,float size) {
                float2 a=abs(frac(p+.5)-.5);
                float2 fw=max(fwidth(p),.00005);
                float2 ink=saturate((size-a)/fw+.5)*saturate(2*size/fw);
                return max(ink.x,ink.y);
            }
            float edgeAO(float2 p,float2 halfSize) {
                float2 v=max(abs(p)-halfSize,0);
                return exp2(-5*length(v));
            }
            float4 frag(v2f i):SV_Target {
                float3 p=i.world, n=normalize(i.normal);
                float3 eye=normalize(_WorldSpaceCameraPos-p);
                float3 albedo=_Color.rgb;
                float3 ref=reflect(-eye,n);
                float d=distance(_WorldSpaceCameraPos,p);
                float3 c;
                float2 grid=float2(p.x+12,p.z+38);
                float wall=min(11.95-abs(p.x),37.95-abs(p.z));
                float ceilingMask=.94+.04*cos(p.x*1.57)+.02*cos(p.z*1.8);
                float ambient=.81+.18*n.y+.045*n.x-.035*n.z;
                float falloff=1-.22*exp2(-4*max(0,wall))-.22*exp2(-5*abs(p.y));
                float3 lightTint=lerp(float3(1.04,1.0,.94),float3(.94,1,1.05),.5+.48*cos(p.z*.25));
                c=albedo*lightTint*ambient*falloff*ceilingMask;
                if(_Kind<.5) {
                    // Painted or moulded surfaces.
                    c+=.09*pow(saturate(dot(normalize(float3(.2,.9,.2)),ref)),8);
                }
                else if(_Kind<1.5) {
                    // Satin stainless steel, vertical grain and broad ceiling highlights.
                    float band=.50+.30*sin(p.y*5+ref.y*3)+.12*cos(p.y*11+ref.y*7);
                    c=c*(.80+.48*band)+.12*pow(saturate(ref.y),3);
                    c+=.016*(hash(floor(p.xy*420+p.zy*140))-.5);
                }
                else if(_Kind<2.5) {
                    float2 p2=float2(abs(n.x)>.5?p.z:p.x,p.y);
                    c=albedo*lightTint*(.86+.13*sin(3.14*p.y/4))*(1-.27*groove(p2/float2(1.2,.75),.0026));
                    c*=1-.32*exp2(-6*abs(p.y));
                }
                else if(_Kind<3.5) {
                    c=tex2D(_MainTex,i.uv).rgb*albedo;
                }
                else if(_Kind<4.5) {
                    c=albedo;
                }
                else if(_Kind<5.5) {
                    float2 q=p.xz/float2(.15,3.8);
                    float gl=groove(q,float2(.075,.075).x);
                    c=albedo*(.82+.15*cos(p.x*1.57))*(1-.58*gl);
                }
                else {
                    float2 tile=grid/float2(1,1);
                    float tone=hash(floor(tile));
                    float speckle=hash(floor(grid*255));
                    float2 uv=i.proj.xy/i.proj.w;
                    float3 reflection=tex2D(_StationMirror,uv).rgb;
                    float2 smear=float2(.001,.004);
                    reflection=reflection*.4+.15*(tex2D(_StationMirror,uv+smear).rgb+
                       tex2D(_StationMirror,uv-smear).rgb+tex2D(_StationMirror,uv+smear*2).rgb+
                       tex2D(_StationMirror,uv-smear*2).rgb);
                    float z=abs(p.z);
                    float2 a=abs(p.xz);
                    float ao=edgeAO(a-float2(0,4.6),.56)+edgeAO(a,.56)+
                       edgeAO(a-float2(0,17.9),.56)+edgeAO(a-float2(0,25),.56)+
                       edgeAO(a-float2(0,31),.56)+edgeAO(a-float2(0,21),float2(1.45,1.4))+
                       edgeAO(a-float2(0,11.25),float2(2.85,4.3))+
                       edgeAO(p.xz-float2(4.2,0),float2(1.35,1.4))+
                       edgeAO(a-float2(0,21),float2(10,.77))*.55;
                    c=albedo*(.96+.045*tone+.019*cos(p.x*1.57)+.018*cos(p.z*1.5));
                    c*=1-.25*exp2(-3*max(wall,0))-.29*saturate(ao);
                    c=lerp(c,reflection,(.13+.22*pow(1-saturate(eye.y),3))*_MirrorWeight);
                    c+=.038*(speckle-.5)*saturate(7/d);
                    c*=1-.34*groove(tile,.0022);
                }
                c=lerp(c,float3(.64,.71,.76),saturate((d-9)*.0043));
                return float4(c,1);
            }
            ENDCG
        }
    }
}
