struct IcbRow
{
	float2 m0;
	float m1;
	float3 m2;
};

static const IcbRow icb[2] =
{
	{ float2(1, 2), 3, float3(4, 5, 6) },
	{ float2(7, 8), 9, float3(10, 11, 12) },
};

float4 main(nointerpolation uint idx : IDX) : SV_Target
{
	return float4(icb[idx].m0 + icb[idx].m1, icb[idx].m2.xy) + icb[idx].m2.z;
}
