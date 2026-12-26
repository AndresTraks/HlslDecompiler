struct Light
{
	float3 position;
	float range;
	float3 color;
	float pad;
};

ConstantBuffer<Light> lights[4] : register(b0, space1);

struct PS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t0 = normalize(i.normal);
	float3 t1 = 0;
	[unroll]
	for (int i_ = 0; i_ < 4; i_++) {
		float3 t2 = lights[i_].position - i.position;
		float t3 = saturate(1 - length(t2) / lights[i_].range);
		float t4 = saturate(dot(t0, normalize(t2)));
		t1 += t3 * lights[i_].color * t4;
	}
	return float4(t1, 1);
}
