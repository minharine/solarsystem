// Planet surface lit by a sun at the world origin. Mesh radius must be 1.
Shader "SolarSystem/Planet"
{
    Properties
    {
        _MainTex ("Surface", 2D) = "white" {}
        _NightTex ("Night lights", 2D) = "black" {}
        _CloudTex ("Clouds", 2D) = "black" {}
        _RingTex ("Ring", 2D) = "black" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Rim ("Atmosphere", Color) = (0,0,0,0)
        _CloudShift ("Cloud shift", Float) = 0
        _RingRange ("Ring inner, outer (0 = none)", Vector) = (0,0,0,0)
        _Specular ("Ocean glint", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _NightTex, _CloudTex, _RingTex;
            fixed4 _Tint, _Rim;
            float _CloudShift, _Specular;
            float4 _RingRange;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 wp:TEXCOORD1; float3 n:TEXCOORD2; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 c = unity_ObjectToWorld._m03_m13_m23;
                float3 l = normalize(-c);
                float3 view = normalize(_WorldSpaceCameraPos - i.wp);
                float ndl = dot(n, l);
                float day = smoothstep(-0.08, 0.25, ndl) * (0.35 + 0.65 * saturate(ndl));

                if (_RingRange.y > 0)
                {
                    float3 ringN = normalize(unity_ObjectToWorld._m01_m11_m21);
                    float radius = length(unity_ObjectToWorld._m00_m10_m20);
                    float denom = dot(l, ringN);
                    float t = -dot(i.wp - c, ringN) / (abs(denom) < 1e-4 ? 1e-4 : denom);
                    float r = length(i.wp + l * t - c) / radius;
                    float u = (r - _RingRange.x) / (_RingRange.y - _RingRange.x);
                    if (t > 0 && u > 0 && u < 1)
                        day *= 1 - 0.75 * tex2Dlod(_RingTex, float4(u, 0.5, 0, 0)).a;
                }

                float3 surface = tex2D(_MainTex, i.uv).rgb * _Tint.rgb;
                float cloud = tex2D(_CloudTex, i.uv + float2(_CloudShift, 0)).r;
                float ocean = saturate((surface.b - surface.r) * 4) * (1 - cloud);
                surface = lerp(surface, 1, cloud * 0.85);

                float3 col = surface * (day * 1.15 + 0.012);
                col += tex2D(_NightTex, i.uv).rgb * smoothstep(0.08, -0.15, ndl) * (1 - cloud * 0.7) * 1.4;
                float3 h = normalize(l + view);
                col += _Specular * ocean * pow(saturate(dot(n, h)), 60) * saturate(ndl) * float3(1, 0.93, 0.8);

                float fres = pow(1 - saturate(dot(n, view)), 3);
                col += _Rim.rgb * _Rim.a * fres * smoothstep(-0.25, 0.4, ndl);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
