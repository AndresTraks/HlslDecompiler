SamplerState pointSampler;
SamplerComparisonState compareSampler;
Texture2D<float> shadowMap;

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	nointerpolation int2 offset : OFFSET;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = shadowMap.Gather(pointSampler, i.texcoord.xy, i.offset);
	float4 t1 = shadowMap.GatherCmp(compareSampler, i.texcoord.xy, i.texcoord.z, i.offset * 2);
	return t0 * t1;
}
