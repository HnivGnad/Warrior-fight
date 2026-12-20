Shader "Warrior/Village Ground"
{
    Properties
    {
        [PerRendererData] _MainTex ("Tile", 2D) = "white" {}
        _Shadow ("Foundation shadow", Color) = (0.105,0.13,0.17,1)
        _Stone ("Foundation stone", Color) = (0.38,0.35,0.30,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Shadow, _Stone;

            struct Vertex
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                float2 world : TEXCOORD1;
            };

            Varyings vert(Vertex v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            // A stable seed per stone. All edges are snapped to the character pixel grid.
            float variation(float2 cell)
            {
                float3 p = frac(cell.xyx * float3(.1031,.1030,.0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                fixed4 tile = tex2D(_MainTex, i.uv);
                // Only the worn paving lip contains the warm sandstone highlights.
                // Keep a trace of the old texture as grain on larger foundation blocks.
                #ifdef UNITY_COLORSPACE_GAMMA
                    half detail = smoothstep(0.03, 0.32, tile.r);
                    half lip = smoothstep(0.31, 0.47, tile.r);
                #else
                    half detail = smoothstep(0.0023, 0.0835, tile.r);
                    half lip = smoothstep(0.078, 0.1878, tile.r);
                #endif
                float2 px = floor(i.world * float2(16,-16));
                // Two courses per world unit. Vary the joints, not the tile boundaries.
                float row = floor((px.y - 3) / 8);
                float y = px.y - row * 8 - 3;
                float shift = floor(variation(float2(row,5)) * 6);
                float x = px.x + 20 * frac(row * .5) + shift;
                float pair = floor(x / 40);
                x -= pair * 40;
                float joint = 14 + floor(variation(float2(pair,row)) * 13);
                float second = step(joint,x);
                float width = lerp(joint,40-joint,second);
                x -= second * joint;
                float seed = variation(float2(pair*2+second,row+31));
                float corner = min(x, width-1-x) + min(y, 7-y);
                half value = .20 + seed * .21 + detail * .12;
                if (y == 6 || x == width-2) value *= .55;
                if (y == 1 || x == 1) value += .12;
                if (y == 1 && x < 4 + seed * 10) value += .14;
                if (corner <= 2) value *= .55;
                if (x == 0 || y == 0 || corner < 1) value = .02;
                // Thin worn facets and occasional hairline cracks.
                float cut = floor(3 + seed * (width-6));
                float chip = abs(x-cut);
                if (seed > .47 && chip + y < 3) value *= .38;
                if (seed > .47 && chip + y == 3 && y > 0) value += .09;
                if (seed > .8 && y > 1 && y < 6)
                {
                    float crack = x - cut + floor(y*.65);
                    if (crack == 0) value *= .48;
                    if (crack == 1) value += .08;
                }
                half depth = saturate((i.world.y + 8) * .25);
                half3 stone = lerp(_Shadow.rgb, _Stone.rgb, value * (.57 + .43 * depth));
                // Cool shadows, warm bevels and a little olive weathering in the joints.
                if (seed < .19 && y < 3 && x > 1 && x < 5 + seed * 42 - y * 2)
                    stone *= half3(.94, 1.22, .79);
                return fixed4(lerp(stone, tile.rgb, lip), tile.a) * i.color;
            }
            ENDCG
        }
    }
}
