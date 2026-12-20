Shader "Loopbound/SoftBeam"
{
    Properties {
        [PerRendererData] _MainTex("Emitter pair", 2D)="white"{}
        [HideInInspector] _Color("Tint",Color)=(1,1,1,1)
        [HideInInspector] _RendererColor("Renderer color",Color)=(1,1,1,1)
        [HideInInspector] _Flip("Flip",Vector)=(1,1,1,1)
        _Phase("Safe / Warning / Active",Float)=1
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment Beam
            #include "UnitySprites.cginc"
            float4 _MainTex_TexelSize;
            float _Phase;

            half4 Beam(v2f i):SV_Target
            {
                // The standalone 96px sprites have matching end caps but different spans.
                float2 uv=i.texcoord;
                float x=abs(uv.x-.5)*96;
                float height=_MainTex_TexelSize.w;
                float end=min(uv.y,1-uv.y)*height;
                half4 metal=tex2D(_MainTex,uv);
                // Keep the original casing and remove the baked translucent spill.
                metal.a*=1-smoothstep(39.1,40.5,end);
                bool danger=_Phase>2.5;
                bool warning=_Phase>1.5 && !danger;
                half3 tint=danger?half3(1,.045,.018):warning?half3(1,.49,.045):half3(.03,.82,.69);
                float lens=saturate((metal.g-metal.r)*6)*smoothstep(18,23,end);
                metal.rgb=lerp(metal.rgb,tint*(.12+.88*smoothstep(24,27,end)*(1-smoothstep(33,36,end))),lens);
                half3 rgb=metal.rgb*metal.a;
                float alpha=metal.a;
                float edge=1-smoothstep(30,47,x);
                float port=end-31;
                float source=exp2(-x*x/310-port*port/136)*smoothstep(4,19,end);
                float light=source*(danger?.43:warning?.25:.14);
                float power=warning?i.color.a:1;
                if(danger || warning){
                    float dy=0;
                    if(warning){
                        // Rounded dashes with a separate, softer falloff in the gaps.
                        float pitch=(height-80)/max(1,round((height-80)/30));
                        dy=max(0,abs(frac((end-40)/pitch)-.5)*pitch-6);
                    }
                    float d2=x*x+dy*dy;
                    float fade=smoothstep(31,41,end);
                    float core=(1-smoothstep(1.35,3.35,sqrt(d2)))*fade;
                    half3 hot=danger?half3(1,.68,.51):half3(1,.80,.27);
                    rgb=lerp(rgb,hot,core);
                    alpha=lerp(alpha,1,core);
                    light+=fade*(danger?(.64*exp2(-d2/49)+.155*exp2(-d2/295)):
                        (.36*exp2(-d2/39)+.068*exp2(-d2/155)));
                }
                return half4((rgb+tint*light*edge)*power,alpha*power);
            }
            ENDCG
        }
    }
}
