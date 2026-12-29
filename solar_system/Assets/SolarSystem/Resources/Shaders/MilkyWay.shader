Shader "SolarSystem/MilkyWay"
{
    Properties { _MainTex ("Panorama", 2D) = "black" {} _Exposure ("Exposure", Float) = 0.7 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Exposure;
            struct v2f { float4 pos:SV_POSITION; float3 d:TEXCOORD0; };
            v2f vert (float4 vertex:POSITION) { v2f o; o.pos = UnityObjectToClipPos(vertex); o.d = vertex.xyz; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.d);
                d.yz = float2(d.y * 0.5 - d.z * 0.866, d.y * 0.866 + d.z * 0.5); // galactic plane is ~60 deg off the ecliptic
                float2 uv = float2(atan2(d.z, d.x) / 6.2831853 + 0.5, asin(clamp(d.y, -1, 1)) / 3.14159265 + 0.5);
                return fixed4(tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb * _Exposure, 1);
            }
            ENDCG
        }
    }
}
