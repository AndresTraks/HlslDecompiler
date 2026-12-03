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
	float4 o;

	float4 r0;
	int4 r1;
	int4 r2;
	int r3;
	{
		uint tiledStatus;
		r0 = tex.Sample(samp, i.texcoord.xy, int2(1, -1), clampLod, tiledStatus);
		r1.x = tiledStatus;
	}
	r1.x = CheckAccessFullyMapped((uint)r1.x) ? -1 : 0;
	r1.x = ~r1.x;
	r0 = (r1.x != 0) ? float4(0, 0, 0, 0) : r0;
	{
		uint tiledStatus;
		r1 = asint(cube.SampleLevel(samp, i.texcoord1.xyz, lod, tiledStatus));
		r2.x = tiledStatus;
	}
	r0 = r0 + asfloat(r1);
	r1.x = CheckAccessFullyMapped((uint)r2.x) ? -1 : 0;
	r1.x = asint((float)(uint)r1.x);
	r0 = r0 + asfloat(r1.x);
	{
		uint tiledStatus;
		r1.x = asint(tex.SampleCmpLevelZero(compareSampler, i.texcoord.xy, 0.5, int2(0, 0), tiledStatus));
		r2.x = tiledStatus;
	}
	r0 = r0 + asfloat(r1.x);
	r1.x = CheckAccessFullyMapped((uint)r2.x) ? -1 : 0;
	r1.x = (r1.x != 0) ? 1073741824 : 1065353216;
	{
		uint tiledStatus;
		r2 = asint(tex.Gather(samp, i.texcoord.xy, int2(2, 0), tiledStatus));
		r3 = tiledStatus;
	}
	r0 = r0 * asfloat(r1.x) + asfloat(r2);
	r1.x = CheckAccessFullyMapped((uint)r3.x) ? -1 : 0;
	r1.x = asint((float)(uint)r1.x);
	o = r0 + asfloat(r1.x);

	return o;
}
