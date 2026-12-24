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
            // Longxiangqiao.Shell places the eleven luminaires on 2.17 m centres.
            float stripDistance(float x) {
                return abs(x-2.17*clamp(round(x/2.17),-5,5));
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
                float lamp=stripDistance(p.x);
                float ceilingMask=.94+.09*exp2(-2*lamp*lamp);
                float ambient=.78+.22*n.y+.082*n.x-.055*n.z;
                // The cutaway model lives outside the station shell.
                float falloff=1-.18*exp2(-4*abs(wall))-.29*exp2(-5*abs(p.y));
                float3 lightTint=lerp(float3(1.04,1.0,.94),float3(.94,1,1.05),.5+.48*cos(p.z*.25));
                c=albedo*lightTint*ambient*falloff*ceilingMask;
                if(_Kind<.5) {
                    // Painted or moulded surfaces.
                    c+=.11*pow(saturate(dot(normalize(float3(.2,.9,.2)),ref)),10);
                    c+=float3(.049,.073,.083)*pow(1-saturate(dot(eye,n)),4);
                }
                else if(_Kind<1.5) {
                    // Satin stainless steel, vertical grain and broad ceiling highlights.
                    float band=smoothstep(-.38,.35,ref.y);
                    float stripe=stripDistance(p.x+ref.x*max(0,3.9-p.y)/max(.16,ref.y));
                    float spec=exp2(-8*stripe*stripe)*smoothstep(.18,.65,ref.y);
                    c=c*(.75+.37*band)+float3(.18,.17,.15)*spec;
                    c+=.027*(hash(floor(float2((p.x+p.z)*8,p.y*330)))-.5)*saturate(4/d);
                }
                else if(_Kind<2.5) {
                    float2 p2=float2(abs(n.x)>.5?p.z:p.x,p.y);
                    c=albedo*lightTint*(.86+.13*sin(3.14*p.y/4))*(1-.27*groove(p2/float2(1.2,.75),.0026));
                    c*=(1-.34*exp2(-5*abs(p.y-.22)))*(1-.24*exp2(-4*abs(p.y-3.9)));
                    c*=.94+.075*exp2(-2*lamp*lamp);
                }
                else if(_Kind<3.5) {
                    c=tex2D(_MainTex,i.uv).rgb*albedo;
                }
                else if(_Kind<4.5) {
                    c=albedo;
                }
                else if(_Kind<5.5) {
                    float2 q=p.xz/float2(.15,3.8);
                    float gl=groove(q,.068);
                    float halo=exp2(-5*lamp);
                    c=albedo*(.73+.33*halo)*(1-.59*gl)+float3(.16,.14,.10)*halo;
                }
                else {
                    float2 tile=grid/float2(1,1);
                    float tone=hash(floor(tile));
                    float speckle=hash(floor(grid*188));
                    float grain=hash(floor(grid*48));
                    float2 uv=i.proj.xy/i.proj.w;
                    float3 reflection=tex2D(_StationMirror,uv).rgb;
                    float2 smear=float2(.0016,.005)*(.85+.42*tone);
                    reflection=reflection*.4+.15*(tex2D(_StationMirror,uv+smear).rgb+
                       tex2D(_StationMirror,uv-smear).rgb+tex2D(_StationMirror,uv+smear*2).rgb+
                       tex2D(_StationMirror,uv-smear*2).rgb);
                    float2 a=abs(p.xz);
                    float ao=edgeAO(a-float2(0,4.6),.56)+edgeAO(a,.56)+
                       edgeAO(a-float2(0,17.9),.56)+edgeAO(a-float2(0,25),.56)+
                       edgeAO(a-float2(0,31),.56)+edgeAO(a-float2(0,21),float2(1.45,1.4))+
                       edgeAO(a-float2(0,11.25),float2(2.85,4.3))+
                       edgeAO(p.xz-float2(4.2,0),float2(1.35,1.4))+
                       edgeAO(a-float2(0,21),float2(10,.77))*.55;
                    c=albedo*float3(.97,.995,1.02)*(.875+.075*tone+.047*exp2(-2*lamp*lamp));
                    c=lerp(c,reflection,(.095+.17*pow(1-saturate(eye.y),3))*_MirrorWeight);
                    c+=.054*(speckle-.5)*saturate(3/d)+.025*(grain-.5)*saturate(6/d);
                    c*=1-.31*exp2(-3*max(wall,0))-.4*saturate(ao);
                    c*=1-.42*groove(tile,.0022);
                }
                c=lerp(c,float3(.64,.71,.76),saturate((d-9)*.0043));
                return float4(c,1);
            }
            ENDCG
        }
    }
}
