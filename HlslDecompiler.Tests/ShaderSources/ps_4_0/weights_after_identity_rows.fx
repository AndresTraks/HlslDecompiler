cbuffer C : register(b0)
{
	float4 v;
};

static const float4 icb[6] =
{
	float4(1, 0, 0, 0),
	float4(0, 1, 0, 0),
	float4(0, 0, 1, 0),
	float4(0, 0, 0, 1),
	float4(0.5, 0.5, 0, 0),
	float4(0, 0, 0.5, 0.5),
};

float4 main(nointerpolation uint index : INDEX) : SV_Target
{
	return dot(v, icb[index % 6]);
}
