Shader "Loopbound/DepotSky"
{
    Properties {
        [PerRendererData] _MainTex("Machinery",2D)="white"{}
        _Dawn("Skyline",2D)="white"{}
        _Progress("Travel",Range(0,1))=0
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Dawn;
            float _Progress;
            struct Varyings {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            Varyings vert(appdata_base v){
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord;
                return o;
            }
            float hash(float2 p){
                float3 a=frac(p.xyx*float3(.1031,.1030,.0973));
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            float mist(float2 p){
                float2 cell=floor(p), t=frac(p);
                t=t*t*(3-2*t);
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),t.x),
                            lerp(hash(cell+float2(0,1)),hash(cell+1),t.x),t.y);
            }
            fixed4 frag(Varyings i):SV_Target{
                // Separate the two silhouettes with a band of steam. No double exposure.
                float2 uv=i.uv;
                float h=uv.y+1.79*_Progress-1.18;
                float2 p=float2(uv.x*9,h*14);
                float fog=.53*mist(p)+.29*mist(p*2.3)+.18*mist(p*5.2);
                h+=.13*(uv.x-.5)+.105*(fog-.5)+.024*sin(uv.x*19);
                half3 iron=tex2D(_MainTex,uv).rgb*half3(.74,.75,.77);
                half3 city=tex2D(_Dawn,float2(uv.x,.18+.81*uv.y)).rgb*half3(.69,.72,.76);
                half3 steam=lerp(half3(.03,.052,.072),half3(.15,.18,.22),fog);
                steam*=.33+.78*smoothstep(.19,.52,uv.x);
                half3 col=lerp(iron,steam,smoothstep(-.14,0,h));
                return half4(lerp(col,city,smoothstep(0,.13,h)),1);
            }
            ENDCG
        }
    }
}
