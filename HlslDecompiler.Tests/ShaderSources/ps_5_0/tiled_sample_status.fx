float clampLod;
float lod;

SamplerState samp;
SamplerComparisonState compareSampler;
Texture2D tex;
TextureCube cube;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	uint t4;
	float4 t0 = cube.SampleLevel(samp, i.texcoord1, lod, t4);
	uint t5;
	float4 t1 = tex.Gather(samp, i.texcoord, int2(2, 0), t5);
	uint t6;
	float4 t2 = tex.Sample(samp, i.texcoord, int2(1, -1), clampLod, t6);
	uint t7;
	float t3 = tex.SampleCmpLevelZero(compareSampler, i.texcoord, 0.5, int2(0, 0), t7).x;
	return (t0 + (~t6 ? 0 : t2) + (float)t4 + t3) * (CheckAccessFullyMapped(t7) ? 2.0 : 1.0) + t1 + (float)t5;
}
