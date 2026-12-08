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
	float4 o;

	int4 r0;
	float4 r1;
	r0.xy = i.offset.xy << int2(1, 1);
	r0 = asint(shadowMap.GatherCmp(compareSampler, i.texcoord.xy, i.texcoord.z, r0.xy));
	r1 = shadowMap.Gather(pointSampler, i.texcoord.xy, i.offset.xy);
	o = asfloat(r0) * r1;

	return o;
}
