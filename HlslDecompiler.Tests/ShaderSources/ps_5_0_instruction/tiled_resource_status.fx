SamplerState linearSampler;
Texture2D albedo;
TextureCube sky;
Buffer<float4> weights;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 direction : DIRECTION;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	int4 r1;
	int4 r2;
	{
		uint tiledStatus;
		r0 = albedo.Sample(linearSampler, i.texcoord.xy, int2(1, -2), 0.5, tiledStatus);
		r1.x = tiledStatus;
	}
	r1.x = CheckAccessFullyMapped((uint)r1.x) ? -1 : 0;
	r1.x = (r1.x != 0) ? 1065353216 : 0;
	r2 = asint(albedo.SampleLevel(linearSampler, i.texcoord.xy, 2, int2(0, 0)));
	r0 = r0 * asfloat(r1.x) + asfloat(r2);
	{
		r1 = asint(sky.Sample(linearSampler, i.direction.xyz, 1.5));
	}
	r0 = r0 + asfloat(r1);
	r1 = asint(albedo.Gather(linearSampler, i.texcoord.xy, int2(0, 1)));
	r0 = r0 + asfloat(r1);
	{
		uint tiledStatus;
		r1 = asint(weights.Load(3, tiledStatus));
		r2.x = tiledStatus;
	}
	r0 = r0 + asfloat(r1);
	r1.x = CheckAccessFullyMapped((uint)r2.x) ? -1 : 0;
	r1.x = asint((float)(uint)r1.x);
	o = r0 + asfloat(r1.x);

	return o;
}
