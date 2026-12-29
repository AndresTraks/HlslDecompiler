cbuffer Params : register(b0)
{
	uint count;
	float scale;
};

static const float4 icb0[3] =
{
	float4(1, 0, 0, 0),
	float4(0, 1, 0, 0),
	float4(0, 0, 1, 0),
};

static const float4 icb1[3] =
{
	float4(0.25, 0.5, 0.25, 0),
	float4(0.5, 0.25, 0.25, 0),
	float4(0.25, 0.25, 0.5, 0),
};

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float3 t0 = 0;
	for (uint i = 0; i < count; i++) {
		t0 += icb0[i].xyz * scale + icb1[i].xyz;
	}
	return float4(t0 * texcoord.x, 0);
}
