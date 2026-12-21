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
	uint t0;
	float4 t1 = cube.SampleLevel(samp, i.texcoord1, lod, t0);
	uint t2;
	float4 t3 = tex.Gather(samp, i.texcoord, int2(2, 0), t2);
	uint t4;
	float4 t5 = tex.Sample(samp, i.texcoord, int2(1, -1), clampLod, t4);
	uint t6;
	float t7 = tex.SampleCmpLevelZero(compareSampler, i.texcoord, 0.5, int2(0, 0), t6).x;
	return (t1 + (~t4 ? 0 : t5) + (float)t0 + t7) * (CheckAccessFullyMapped(t6) ? 2.0 : 1.0) + t3 + (float)t2;
}
