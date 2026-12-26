Shader "Tofu/Toon"
{
    Properties
    {
        _BaseColor("Base", Color) = (1,1,1,1)
        _ShadeColor("Shade", Color) = (.8,.8,.85,1)
        _BandColor("Band", Color) = (1,1,1,1)
        _Band("Band amount", Float) = 0
        _LineColor("Outline", Color) = (.25,.15,.1,1)
        _Line("Outline width", Float) = .05
        _Face("Face", 2D) = "black" {}
        _FaceOn("Face on", Float) = 0
        _Size("Size", Vector) = (1,1,1,0)
        _Shear("Shear", Float) = 0
        _ShearZ("Shear Z", Float) = 0
        _Squash("Squash", Float) = 0
        _Glow("Glow", Color) = (1,1,1,0)
        _Speck("Speck", Float) = 0
        _Soft("Soft tofu shading", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor, _ShadeColor, _BandColor, _LineColor, _Size, _Glow, _Face_ST;
        float _Band, _Line, _FaceOn, _Shear, _Squash, _Speck, _Soft, _ShearZ;
        CBUFFER_END
        float4 _SceneTint; // 時間帯の色（全体で共通）
        TEXTURE2D(_Face); SAMPLER(sampler_Face);
        struct A { float4 p : POSITION; float3 n : NORMAL; };
        // 底を固定したまま、つぶれ・横ゆれで変形する（当たり判定は変えない）
        float3 Deform(float3 p)
        {
            float k = saturate(p.y / _Size.y + .5);
            p.y = (p.y + _Size.y * .5) * (1 - _Squash) - _Size.y * .5;
            p.xz *= 1 + _Squash * .55 * sin(k * 3.14159);
            p.x += _Shear * k * k; p.z += _ShearZ * k * k;
            return p;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            struct O { float4 c : SV_POSITION; float3 o : TEXCOORD0; float3 n : TEXCOORD1; float3 no : TEXCOORD2; float3 w : TEXCOORD3; };
            O V(A i)
            {
                O o; float3 p = Deform(i.p.xyz);
                o.w = TransformObjectToWorld(p); o.c = TransformWorldToHClip(o.w);
                o.o = i.p.xyz; o.no = i.n; o.n = TransformObjectToWorldNormal(i.n);
                return o;
            }
            float H(float2 p) { return frac(sin(dot(p, float2(41.3, 289.1))) * 43758.5); }
            half4 F(O i) : SV_Target
            {
                float3 n = normalize(i.n);
                float k = i.o.y / _Size.y + .5;
                float3 b = lerp(_BaseColor.rgb, _BandColor.rgb, _Band * step(.17, abs(k - .5)) );
                if (_Speck > 0)
                {
                    float2 g = (abs(i.no.z) > .5 ? i.o.xy : i.o.xz) * 9;
                    float2 c = floor(g); float2 f = frac(g) - .5;
                    f -= (float2(H(c), H(c + 7)) - .5) * .5;
                    b = lerp(b, _BandColor.rgb, _Speck * step(length(f), .16) * step(.45, H(c + 3)));
                }
                float l = dot(n, normalize(float3(-.45, .75, -.55)));
                float3 s = _ShadeColor.rgb * b;
                float3 col = lerp(s, b, smoothstep(.02, .10, l));
                float3 v = normalize(_WorldSpaceCameraPos - i.w);
                float3 h = normalize(v + normalize(float3(-.45, .75, -.55)));
                col += smoothstep(.965, .985, dot(n, h)) * .22;
                if (_Soft > 0)
                {
                    // 豆腐：上は白、手前は生成り、下と右へ向かってほんのり暗く
                    float up = smoothstep(.15, .85, n.y);
                    float side = saturate(n.x * .8 + .1) + saturate(-n.y);
                    float3 front = lerp(_ShadeColor.rgb, _BaseColor.rgb, .30 + .45 * k);
                    col = lerp(front, _BaseColor.rgb, up);
                    col = lerp(col, _ShadeColor.rgb * .93, saturate(side) * .8);
                }
                if (_FaceOn > 0 && i.no.z < -.6)
                {
                    float2 uv = i.o.xy / (min(_Size.x, _Size.y * 1.15) * .95) + .5;
                    if (all(uv > 0) && all(uv < 1))
                    {
                        half4 f = SAMPLE_TEXTURE2D_LOD(_Face, sampler_Face, uv, 0);
                        col = lerp(col, f.rgb, f.a);
                    }
                }
                col = lerp(col, _Glow.rgb, _Glow.a);
                col *= lerp(_SceneTint.rgb, float3(1,1,1), _Soft * .8); // 豆腐はいつも白く見せる
                return half4(col, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            float4 V(A i) : SV_POSITION { return TransformObjectToHClip(Deform(i.p.xyz + i.n * _Line)); }
            half4 F() : SV_Target { return half4(_LineColor.rgb * _SceneTint.rgb, 1); }
            ENDHLSL
        }
    }
}
