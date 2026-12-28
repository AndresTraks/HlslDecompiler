cbuffer C : register(b0)
{
	float4 lights[4];
	float4 base;
};

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = base;
	[unroll]
	for (int j = 0; j < 4; j++) {
		float t1 = saturate(dot(i.normal, lights[j].xyz));
		t0 -= t1 * lights[j].w;
	}
	return t0;
}
