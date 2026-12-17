Shader "Slime Dodge/Start Ink"
{
    Properties
    {
        [PerRendererData] _MainTex ("Home painting", 2D) = "white" {}
        _Glow ("Warm ink", Color) = (1,0.96,0.67,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Glow;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half alpha : TEXCOORD1;
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.alpha = v.color.a;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                // Sample the PSD directly. Isolate cream brushwork between the metal bands.
                half3 paint = tex2D(_MainTex, i.uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                paint = LinearToGammaSpace(paint);
                #endif
                half ink = smoothstep(.48, .76, paint.g) * smoothstep(.65, .86, paint.r);
                float2 p = float2(i.uv.x, 1-i.uv.y);
                p.y += (p.x-.233)*.145;
                float2 edge = min(p-float2(.126,.298), float2(.336,.433)-p);
                ink *= smoothstep(0,.012,edge.x) * smoothstep(0,.016,edge.y);
                return half4(_Glow.rgb, i.alpha * ink);
            }
            ENDCG
        }
    }
}

