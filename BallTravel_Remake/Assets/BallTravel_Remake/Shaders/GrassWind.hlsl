#ifndef BALLTRAVEL_GRASS_WIND_INCLUDED
#define BALLTRAVEL_GRASS_WIND_INCLUDED

// 草を風でなびかせる頂点処理。URP Litの各パスの頂点関数の前に、頂点の位置だけずらす
// 根元(メッシュのy=0)は動かさず、_GrassHeightに近いほど大きく揺らす
// 時間はシェーダーの_Timeを使うので、ポーズ中も揺れ続ける

// 風の値はUnityPerMaterialの外に置いている(URPのLitInput.hlslに足せないため)。そのためSRP Batcherは使えないが、
// GrasslandPatchはGPU Instancingで描くので速さは変わらない
float _WindStrength;
float _WindSpeed;
float _WindScale;
float4 _WindDirection;
float _GustStrength;
float _GrassHeight;

float3 ApplyGrassWind(float3 positionOS)
{
    // 草の根元のワールド座標(揺れるタイミングを場所ごとにずらすのに使う)
    float3 rootWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
    float3 positionWS = TransformObjectToWorld(positionOS);

    // 上にいくほど大きく揺らす(2乗で根元付近はほとんど動かない)
    float heightRate = saturate(positionOS.y / max(_GrassHeight, 0.001));
    float weight = heightRate * heightRate;

    float2 direction = _WindDirection.xz;
    direction = dot(direction, direction) > 0.0001 ? normalize(direction) : float2(1.0, 0.0);
    float time = _Time.y * _WindSpeed;
    float phase = dot(rootWS.xz, direction) * _WindScale;

    // 風下へ倒れる大きな波(風が草原を渡っていく)+ 株ごとの細かい揺れ
    float wave = sin(phase - time) * 0.5 + 0.5;
    float flutter = sin(time * 2.3 + rootWS.x * 1.7 + rootWS.z * 1.3) * 0.25;
    // ゆっくり動く大きな波で、たまに強い風が吹く
    float gust = saturate(sin(phase * 0.2 - time * 0.3));
    gust *= gust;

    float sway = (wave + flutter) * _WindStrength + gust * _GustStrength;
    positionWS.xz += direction * sway * weight;
    // 倒れた分だけ少し低くして、草が伸びて見えないようにする
    positionWS.y -= abs(sway) * weight * 0.3;

    return TransformWorldToObject(positionWS);
}

// 各パスの頂点関数を包む。インクルードされているパスの分だけ作られる
#if defined(UNIVERSAL_FORWARD_LIT_PASS_INCLUDED)
Varyings GrassLitPassVertex(Attributes input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    input.positionOS.xyz = ApplyGrassWind(input.positionOS.xyz);
    return LitPassVertex(input);
}
#endif

#if defined(UNIVERSAL_SHADOW_CASTER_PASS_INCLUDED)
Varyings GrassShadowPassVertex(Attributes input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    input.positionOS.xyz = ApplyGrassWind(input.positionOS.xyz);
    return ShadowPassVertex(input);
}
#endif

#if defined(UNIVERSAL_LIT_GBUFFER_PASS_INCLUDED)
Varyings GrassLitGBufferPassVertex(Attributes input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    input.positionOS.xyz = ApplyGrassWind(input.positionOS.xyz);
    return LitGBufferPassVertex(input);
}
#endif

#if defined(UNIVERSAL_DEPTH_ONLY_PASS_INCLUDED)
Varyings GrassDepthOnlyVertex(Attributes input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    input.position.xyz = ApplyGrassWind(input.position.xyz);
    return DepthOnlyVertex(input);
}
#endif

#if defined(UNIVERSAL_FORWARD_LIT_DEPTH_NORMALS_PASS_INCLUDED)
Varyings GrassDepthNormalsVertex(Attributes input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    input.positionOS.xyz = ApplyGrassWind(input.positionOS.xyz);
    return DepthNormalsVertex(input);
}
#endif

#endif
