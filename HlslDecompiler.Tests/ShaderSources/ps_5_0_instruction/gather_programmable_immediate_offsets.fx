SamplerState nearest;
SamplerComparisonState compare;
Texture2D shadow;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	r0 = shadow.Gather(nearest, texcoord.xy, int2(9, 8));
	r1 = shadow.Gather(nearest, texcoord.xy, int2(-9, -8));
	r0 = r0 + r1;
	r1 = shadow.GatherCmp(compare, texcoord.xy, 0.5, int2(0, 10));
	o = r0 + r1;

	return o;
}
