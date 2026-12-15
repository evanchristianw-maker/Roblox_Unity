// =====================================================================================
//  BallSphere.shader  -  SHADER BOLA (membuat gambar datar terlihat seperti bola 3D yang berputar)
// -------------------------------------------------------------------------------------
//  Cara kerja (di fungsi frag, per piksel):
//    1. Piksel di dalam lingkaran dihitung sebagai titik di permukaan bola (normal n).
//    2. n diputar memakai tiga sumbu orientasi bola (_AxX, _AxY, _AxZ) yang dikirim PoolGame2D
//       tiap frame -> inilah yang membuat angka/strip ikut berputar saat bola menggelinding.
//    3. Dari arah itu dihitung koordinat (u,v) pada tekstur ball_XX.png (peta bola "equirectangular").
//    4. Warna tekstur diberi cahaya sederhana: terang-gelap, kilap (highlight), tepi lebih gelap.
//  Tepi lingkaran dibuat halus (anti-alias) dan tekstur memakai level mipmap yang dihitung
//  sendiri agar tidak berkedip saat bola bergerak.
//  Properti: _MainTex = tekstur bola, _TexSize = lebar tekstur (1024).
// =====================================================================================
Shader "Billiard2D/BallSphere"
{
    Properties
    {
        _MainTex ("Ball Texture (equirect)", 2D) = "white" {}
        _TexSize ("Texture Width", Float) = 768
        _AxX ("Axis X", Vector) = (0,0,1,0)
        _AxY ("Axis Y", Vector) = (0,1,0,0)
        _AxZ ("Axis Z", Vector) = (-1,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _TexSize;
            float4 _AxX;
            float4 _AxY;
            float4 _AxZ;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = (i.uv * 2.0 - 1.0) * 1.06;
                float r2 = dot(p, p);
                float r = sqrt(r2);
                float aa = max(fwidth(r), 0.0001);
                float alpha = saturate((1.0 - r) / aa);
                if (alpha <= 0.0) discard;

                float z = sqrt(max(0.0, 1.0 - r2));
                float3 n = float3(p.x, p.y, z);
                float3 q = float3(dot(_AxX.xyz, n), dot(_AxY.xyz, n), dot(_AxZ.xyz, n));

                float u = atan2(q.x, q.z) * 0.15915494 + 0.5;
                float v = asin(clamp(q.y, -1.0, 1.0)) * 0.31830989 + 0.5;

                float fw = max(fwidth(p.x), fwidth(p.y));
                float lod = log2(max(1.0, _TexSize * 0.15915494 * fw / max(z, 0.2)));
                fixed4 tex = tex2Dlod(_MainTex, float4(u, v, 0.0, lod));

                float3 L = normalize(float3(-0.45, 0.55, 0.7));
                float diff = saturate(dot(n, L));
                float3 H = normalize(L + float3(0.0, 0.0, 1.0));
                float nh = saturate(dot(n, H));
                float spec = pow(nh, 90.0);
                float spec2 = pow(nh, 14.0);

                float3 col = tex.rgb * (0.40 + 0.74 * diff) + spec * 0.95 + spec2 * 0.10;
                col *= lerp(1.0, 0.6, pow(r, 5.0));
                return fixed4(col, alpha);
            }
            ENDCG
        }
    }
    FallBack "Sprites/Default"
}
