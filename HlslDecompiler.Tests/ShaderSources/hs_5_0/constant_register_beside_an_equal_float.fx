cbuffer C : register(b0)
{
	float Factor;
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
	float3 position3 : POSITION3;
	float3 position4 : POSITION4;
	float3 position5 : POSITION5;
	float3 position6 : POSITION6;
	float3 position7 : POSITION7;
	float3 position8 : POSITION8;
	float3 normal3 : NORMAL3;
	float3 normal4 : NORMAL4;
	float3 normal5 : NORMAL5;
};

HS_CONST constants(InputPatch<HS_IN, 3> patch)
{
	HS_CONST o;

	float t0 = dot(patch[1].position - patch[0].position, patch[0].normal);
	float t1 = dot(patch[0].position - patch[1].position, patch[1].normal);
	float t2 = dot(patch[2].position - patch[1].position, patch[1].normal);
	float t3 = dot(patch[1].position - patch[2].position, patch[2].normal);
	float t4 = dot(patch[0].position - patch[2].position, patch[2].normal);
	float t5 = dot(patch[2].position - patch[0].position, patch[0].normal);
	float3 t6 = patch[1].position - patch[0].position;
	float3 t7 = patch[2].position - patch[1].position;
	float3 t8 = patch[0].position - patch[2].position;
	float3 t9 = patch[1].normal + patch[0].normal;
	float t10 = 2 * dot(t6, t9) / dot(t6, t6);
	float3 t11 = patch[2].normal + patch[1].normal;
	float t12 = 2 * dot(t7, t11) / dot(t7, t7);
	float3 t13 = patch[0].normal + patch[2].normal;
	float t14 = 2 * dot(t8, t13) / dot(t8, t8);
	o.edges[0] = Factor;
	o.edges[1] = Factor;
	o.edges[2] = Factor;
	o.inside = Factor;
	o.position3 = 0.333333343 * (2 * patch[0].position + patch[1].position - t0 * patch[0].normal);
	o.position4 = 0.333333343 * (2 * patch[1].position + patch[0].position - t1 * patch[1].normal);
	o.position5 = 0.333333343 * (2 * patch[1].position + patch[2].position - t2 * patch[1].normal);
	o.position6 = 0.333333343 * (2 * patch[2].position + patch[1].position - t3 * patch[2].normal);
	o.position7 = 0.333333343 * (2 * patch[2].position + patch[0].position - t4 * patch[2].normal);
	o.position8 = 0.333333343 * (2 * patch[0].position + patch[2].position - t5 * patch[0].normal);
	o.normal3 = normalize(t9 - t6 * t10);
	o.normal4 = normalize(t11 - t7 * t12);
	o.normal5 = normalize(t13 - t8 * t14);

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

	o.position = patch[sv_outputcontrolpointid].position;
	o.normal = patch[sv_outputcontrolpointid].normal;

	return o;
}
