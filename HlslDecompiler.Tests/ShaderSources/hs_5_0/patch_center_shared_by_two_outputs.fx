cbuffer C : register(b0)
{
	float4 factors;
	float3 eye;
};

struct HS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

struct HS_OUT
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

struct HS_CONST
{
	float edges[4] : SV_TessFactor;
	float inside[2] : SV_InsideTessFactor;
	float3 center : CENTER;
};

HS_CONST constants(InputPatch<HS_IN, 4> patch, uint sv_primitiveid : SV_PrimitiveID)
{
	HS_CONST o;

	float3 t0 = 0.25 * (patch[0].position + patch[1].position + patch[2].position + patch[3].position);
	float t1 = factors.x / distance(t0, eye);
	float t2 = min(t1, 32);
	o.edges[0] = t2;
	o.center = t0 + (float)(sv_primitiveid & 1);
	o.edges[1] = min(2 * t1, 32);
	o.edges[2] = min(3 * t1, 32);
	o.edges[3] = min(4 * t1, 32);
	o.inside[0] = t2;
	o.inside[1] = t2;

	return o;
}

[domain("quad")]
[partitioning("fractional_odd")]
[outputtopology("triangle_cw")]
[outputcontrolpoints(4)]
[patchconstantfunc("constants")]
[maxtessfactor(32.0)]
HS_OUT main(InputPatch<HS_IN, 4> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID)
{
	HS_OUT o;

	o.position = patch[sv_outputcontrolpointid].position;
	o.normal = normalize(patch[sv_outputcontrolpointid].normal);

	return o;
}
