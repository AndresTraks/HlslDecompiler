cbuffer Params : register(b0)
{
	float3 eye;
	float detail;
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
	float edges[3] : SV_TessFactor;
	float inside : SV_InsideTessFactor;
	float3 centre : CENTRE;
	float radius : RADIUS;
};

HS_CONST constants(InputPatch<HS_IN, 3> patch)
{
	HS_CONST o;

	float3 t0 = patch[0].position + patch[1].position + patch[2].position;
	float3 t1 = 0.333333343 * t0;
	float t2 = max(distance(t1, eye), 1);
	float t3 = distance(t1, patch[0].position);
	float t4 = t3 * detail;
	float t5 = t4 / t2;
	o.edges[0] = t5;
	o.centre = t1;
	o.edges[1] = t5;
	o.radius = t3;
	o.edges[2] = t5;
	o.inside = 0.5 * t5;

	return o;
}

[domain("tri")]
[partitioning("fractional_odd")]
[outputtopology("triangle_cw")]
[outputcontrolpoints(3)]
[patchconstantfunc("constants")]
HS_OUT main(InputPatch<HS_IN, 3> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID)
{
	HS_OUT o;

	float3 t0 = normalize(eye - patch[sv_outputcontrolpointid].position);
	float t1 = dot(t0, patch[sv_outputcontrolpointid].normal);
	o.position = 0.100000001 * (t1 * patch[sv_outputcontrolpointid].normal) + patch[sv_outputcontrolpointid].position;
	o.normal = normalize(0.25 * t0 + patch[sv_outputcontrolpointid].normal);

	return o;
}
