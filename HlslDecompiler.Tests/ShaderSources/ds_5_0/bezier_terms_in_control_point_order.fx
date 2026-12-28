cbuffer C : register(b0)
{
	float4x4 viewProj;
};

struct DS_IN
{
	float3 position : POSITION;
};

struct DS_CONST
{
	float edges[2] : SV_TessFactor;
};

[domain("isoline")]
float4 main(DS_CONST constants, float2 sv_domainlocation : SV_DomainLocation, const OutputPatch<DS_IN, 4> patch) : SV_Position
{
	float t0 = 1 - sv_domainlocation.x;
	float t1 = sv_domainlocation.x * sv_domainlocation.x;
	float3 t2 = t0 * t0 * t0 * patch[0].position + 3 * t0 * t0 * sv_domainlocation.x * patch[1].position + 3 * t0 * t1 * patch[2].position + t1 * sv_domainlocation.x * patch[3].position;
	float t3 = 0.100000001 * sv_domainlocation.y + t2.y;
	return mul(float4(t2.x, t3, t2.z, 1), viewProj);
}
