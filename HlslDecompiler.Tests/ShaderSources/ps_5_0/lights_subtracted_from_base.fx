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
	for (int i_ = 0; i_ < 4; i_++) {
		float t1 = saturate(dot(i.normal, lights[i_].xyz));
		t0 -= t1 * lights[i_].w;
	}
	return t0;
}
