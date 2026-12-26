Shader "Tofu/Sky"
{
    Properties { _Top("Top", Color) = (.2,.5,1,1) _Bottom("Bottom", Color) = (1,.8,.5,1) _Star("Star", Float) = 0 _Scroll("Scroll", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Top, _Bottom; float _Star, _Scroll;
            CBUFFER_END
            struct O { float4 c : SV_POSITION; float4 s : TEXCOORD0; };
            O V(float4 p : POSITION) { O o; o.c = TransformObjectToHClip(p.xyz); o.s = ComputeScreenPos(o.c); return o; }
            float H(float2 p) { return frac(sin(dot(p, float2(12.9, 78.2))) * 43758.5); }
            half4 F(O i) : SV_Target
            {
                float2 u = i.s.xy / i.s.w;
                float a = _ScreenParams.x / _ScreenParams.y;
                float3 c = lerp(_Bottom.rgb, _Top.rgb, smoothstep(0, 1, u.y));
                // 水玉もよう（ポップな背景）
                float2 q = float2(u.x * a, u.y + _Scroll * .02) * 9;
                q.x += .5 * fmod(floor(q.y), 2);
                float d = length(frac(q) - .5);
                c += (1 - _Star) * .045 * smoothstep(.26, .24, d);
                float2 g = float2(u.x * a, u.y + _Scroll * .02) * 22; float2 id = floor(g);
                float2 f = frac(g) - .5 - (float2(H(id), H(id + 9)) - .5) * .7;
                float tw = .6 + .4 * sin(_Time.y * (1 + 3 * H(id + 4)) + 6 * H(id));
                c += _Star * tw * step(.72, H(id + 2)) * smoothstep(.10, .03, length(f)) ;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
