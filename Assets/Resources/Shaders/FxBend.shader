// Ảnh hiệu ứng vẽ tay có thể uốn cong + lượn sóng (PaintFx).
// _Bend: độ lệch ngang ở mép xa pivot nhất (đơn vị cục bộ của sprite: sprite cao 1 đơn vị) - cong theo bình phương khoảng cách tới pivot.
// _Wave: biên độ lượn sóng (cục bộ), _WaveFreq: số gợn theo chiều cao, _WaveSpeed: tốc độ, _Phase: lệch pha riêng từng hiệu ứng.
// _Pivot: toạ độ v (0..1) của pivot sprite - phần sát pivot đứng yên (chân hào quang bám chân nhân vật).
Shader "ShadowWarrior/FxBend"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Bend ("Bend", Float) = 0
        _Wave ("Wave", Float) = 0
        _WaveFreq ("Wave Freq", Float) = 6
        _WaveSpeed ("Wave Speed", Float) = 5
        _Phase ("Phase", Float) = 0
        _Pivot ("Pivot V", Float) = 0.5
        _Stretch ("Stretch", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            float _Bend, _Wave, _WaveFreq, _WaveSpeed, _Phase, _Pivot, _Stretch;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                float span = max(max(1.0 - _Pivot, _Pivot), 0.01);
                float d = clamp((v.uv.y - _Pivot) / span, -1.0, 1.0);        // -1..1, 0 tại pivot
                float ad = abs(d);
                float4 p = v.vertex;
                p.x += _Bend * d * d;                                           // cong kiểu ngọn lửa gặp gió
                p.x += _Wave * ad * sin(_Time.y * _WaveSpeed + v.uv.y * _WaveFreq + _Phase);
                p.y += _Stretch * d * ad;                                       // kéo giãn dọc khi bật nhảy / rơi
                o.pos = UnityObjectToClipPos(p);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv) * i.color * _Color;
            }
            ENDCG
        }
    }
}
