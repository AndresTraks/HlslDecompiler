cbuffer Scene : register(b0)
{
	float4x4 viewProj;
};

static const float4 icb[4] =
{
	float4(1, 0, 0, 0),
	float4(0, 1, 0, 0),
	float4(0, 0, 1, 0),
	float4(0, 0, 0, 1),
};

struct DS_IN
{
	float3 position : POSITION;
};

struct DS_CONST
{
	float edges[4] : SV_TessFactor;
	float inside[2] : SV_InsideTessFactor;
};

[domain("quad")]
float4 main(DS_CONST constants, float2 sv_domainlocation : SV_DomainLocation, const OutputPatch<DS_IN, 16> patch) : SV_Position
{
	float2 t0 = 1 - sv_domainlocation;
	float2 t1 = t0 * t0;
	float2 t2 = sv_domainlocation * sv_domainlocation;
	float2 t3 = 3 * sv_domainlocation;
	float2 t4 = t3 * sv_domainlocation;
	float t5 = t0.x * t4.x;
	float t6 = t1.x * t3.x;
	float t7 = t2.x * sv_domainlocation.x;
	float4 t8 = float4(t0.y * t1.y, t1.y * t3.y, t0.y * t4.y, t2.y * sv_domainlocation.y);
	float3 t9 = 0;
	float t10 = t0.x * t1.x;
	[loop]
	for (int t11 = 0; t11 < 4; t11++) {
		float t12 = t8[t11];
		t9 = t10 * patch[t11 * 4].position * t12 + t9 + t6 * patch[4 * t11 + 1].position * t12 + t5 * patch[4 * t11 + 2].position * t12 + t7 * patch[4 * t11 + 3].position * t12;
	}
	return mul(float4(t9, 1), viewProj);
}
