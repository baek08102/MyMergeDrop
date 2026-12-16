// 가로등 12개(6쌍)의 빛을 거리와 방향에 따라 더한다. 값은 LampLight.cs가 매 프레임 넣는다.
#ifndef MERGE_DROP_LAMP_LIGHT_INCLUDED
#define MERGE_DROP_LAMP_LIGHT_INCLUDED

#define MAX_LAMPS 12

// 통에서 본 가로등의 자리(xyz, 월드 단위)와 지금 세기(w). z는 통에서 도로 안쪽으로 멀어진 거리다.
float4 _LampLights[MAX_LAMPS];
half4 _LampLightColor;

// x: 가로등 수(0이면 빛을 계산하지 않는다), y: 빛을 플레이어 쪽으로 당기는 거리, z: 최소 밝기
float4 _LampLightParams;

// 그림 좌표가 화면에서 어느 쪽으로 놓였는지로 표면 방향을 돌린다. 구르는 무구도 빛의 방향은 그대로다.
half3 LampNormalToWorld(half3 normalTS, float2 uv, float2 positionWS)
{
    float2 uvX = ddx(uv), uvY = ddy(uv);
    float2 posX = ddx(positionWS), posY = ddy(positionWS);
    float area = uvX.x * uvY.y - uvX.y * uvY.x;
    float2 right = (posX * uvY.y - posY * uvX.y) * sign(area);
    right /= max(length(right), 1e-6);
    float2 up = float2(-right.y, right.x);
    return half3(right * normalTS.x + up * normalTS.y, normalTS.z);
}

// normal의 z는 플레이어 쪽이 +다.
half3 LampLighting(float2 positionWS, half3 normal)
{
    if (_LampLightParams.x < 0.5)
        return 1;

    float light = 0;
    for (int i = 0; i < (int)_LampLightParams.x; i++)
    {
        float3 toLamp = float3(_LampLights[i].xy - positionWS, _LampLights[i].z);

        // 세기는 도로 위의 실제 거리로 정한다.
        float strength = _LampLights[i].w / dot(toLamp, toLamp);

        // 가로등은 통보다 뒤에 있어 그대로면 앞면이 까맣다. 방향만 플레이어 머리 위쪽으로 옮긴다.
        float3 direction = normalize(float3(toLamp.xy, _LampLightParams.y));
        light += strength * saturate(dot(normal, direction));
    }

    // 불이 모두 꺼져도 남는 빛. 위쪽이 조금 더 밝아 둥근 모양은 보인다.
    float ambient = _LampLightParams.z * (0.65 + 0.35 * dot(normal, half3(0, 0.6, 0.8)));
    return _LampLightColor.rgb * light + ambient;
}

#endif
