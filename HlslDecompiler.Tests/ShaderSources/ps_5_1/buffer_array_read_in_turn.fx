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
	for (int j = 0; j < 4; j++) {
		float3 t2 = lights[j].position - i.position;
		float t3 = saturate(1 - length(t2) / lights[j].range);
		float t4 = saturate(dot(t0, normalize(t2)));
		t1 += t3 * lights[j].color * t4;
	}
	return float4(t1, 1);
}
