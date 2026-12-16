// 가로등 12개(6쌍)의 빛을 거리와 방향에 따라 더한다. 값은 LampLight.cs가 매 프레임 넣는다.
#ifndef MERGE_DROP_LAMP_LIGHT_INCLUDED
#define MERGE_DROP_LAMP_LIGHT_INCLUDED

#define MAX_LAMPS 12

// 통에서 본 가로등의 자리(xyz, 월드 단위)와 지금 세기(w). z는 통에서 도로 안쪽으로 멀어진 거리다.
float4 _LampLights[MAX_LAMPS];
half4 _LampLightColor;

// x: 가로등 수(0이면 빛을 계산하지 않는다), y: 빛을 플레이어 쪽으로 당기는 거리, z: 최소 밝기, w: 명암(1이면 빛을 받는 각도 그대로)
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

// 가장 밝게 받는 면이 정면을 향한 면보다 밝아지는 한도(배). 크게 하면 밝은 곳이 튄다.
#define MAX_LAMP_GAIN 1.9

// 뒤로 1 멀어질 때마다 빛이 뒤쪽으로 돌아가는 정도. 먼 가로등은 윤곽만 비춘다.
#define BEHIND_TURN 0.3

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

        // 가로등은 통보다 뒤에 있어 그대로면 앞면이 까맣다. 가까운 가로등은 플레이어 머리 위쪽으로 옮기고,
        // 먼 가로등은 뒤쪽에 남겨 앞뒤 위치가 명암으로 드러나게 한다.
        float pull = _LampLightParams.y;
        float3 direction = normalize(float3(toLamp.xy, pull - toLamp.z * BEHIND_TURN));
        float facing = saturate(dot(normal, direction));

        // 정면을 향한 면이 받는 빛을 기준으로, 더 받는 면은 훨씬 밝게, 덜 받는 면은 훨씬 어둡게 벌린다.
        float front = pull / length(float3(toLamp.xy, pull));
        float gain = pow(max(facing / front, 1e-4), _LampLightParams.w);
        light += strength * front * gain * MAX_LAMP_GAIN / (gain + MAX_LAMP_GAIN - 1);
    }

    // 불이 모두 꺼져도 남는 빛. 위쪽이 조금 더 밝아 둥근 모양은 보인다.
    float ambient = _LampLightParams.z * (0.65 + 0.35 * dot(normal, half3(0, 0.6, 0.8)));
    return _LampLightColor.rgb * light + ambient;
}

#endif
