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
	float4 t0 = albedo.Gather(linearSampler, i.texcoord, int2(0, 1));
	uint t6;
	float4 t1 = albedo.Sample(linearSampler, i.texcoord, int2(1, -2), 0.5, t6);
	float t2 = CheckAccessFullyMapped(t6) ? 1.0 : 0.0;
	float4 t3 = albedo.SampleLevel(linearSampler, i.texcoord, 2, int2(0, 0));
	float4 t4 = sky.Sample(linearSampler, i.direction, 1.5);
	uint t7;
	float4 t5 = weights.Load(3, t7);
	return t1 * t2 + t3 + t4 + t0 + t5 + (float)t7;
}
