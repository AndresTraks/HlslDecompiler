float4 blendControl;
sampler2D baseMap;
sampler2D detailMap;
sampler2D blendMap;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = tex2D(baseMap, texcoord);
	float t1 = tex2D(blendMap, texcoord).x;
	float3 t2 = tex2D(detailMap, texcoord * blendControl.x).xyz;
	return float4(blendControl.y - t1 >= 0 ? t0.xyz : lerp(t0.xyz, 2 * t0.xyz * t2, t1), t0.w);
}
