SamplerState nearest;
SamplerComparisonState compare;
Texture2D shadow;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float t0 = shadow.Gather(nearest, texcoord, int2(-9, -8)).w;
	float t1 = shadow.Gather(nearest, texcoord, int2(-9, -8)).x;
	float t2 = shadow.Gather(nearest, texcoord, int2(-9, -8)).y;
	float t3 = shadow.Gather(nearest, texcoord, int2(-9, -8)).z;
	float4 t4 = shadow.Gather(nearest, texcoord, int2(9, 8));
	float4 t5 = shadow.GatherCmp(compare, texcoord, 0.5, int2(0, 10));
	return t4 + float4(t1, t2, t3, t0) + t5;
}
