Shader "Hidden/EverVaca/RotateFlip"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Angle;    // clockwise rotation, in radians
            float _FlipV;    // 1 = flip the source upside down
            float _Mirror;   // 1 = mirror left-right

            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 p = i.uv;
                if (_Mirror > 0.5) p.x = 1.0 - p.x;

                // Find which source pixel lands here: rotate around the centre.
                p -= 0.5;
                float c = cos(_Angle);
                float s = sin(_Angle);
                float2 q = float2(p.x * c - p.y * s, p.x * s + p.y * c);
                q += 0.5;

                if (_FlipV > 0.5) q.y = 1.0 - q.y;
                return tex2D(_MainTex, q);
            }
            ENDCG
        }
    }
}