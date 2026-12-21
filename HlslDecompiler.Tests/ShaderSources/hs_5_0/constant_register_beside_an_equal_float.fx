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

	float t0 = dot(patch[0].position - patch[1].position, patch[1].normal);
	float t1 = dot(patch[2].position - patch[1].position, patch[1].normal);
	float t2 = dot(patch[1].position - patch[2].position, patch[2].normal);
	float t3 = dot(patch[0].position - patch[2].position, patch[2].normal);
	float t4 = dot(patch[2].position - patch[0].position, patch[0].normal);
	float3 t5 = patch[2].position - patch[1].position;
	float3 t6 = patch[0].position - patch[2].position;
	float3 t7 = patch[1].normal + patch[0].normal;
	float3 t8 = patch[2].normal + patch[1].normal;
	float t9 = 2 * dot(t5, t8) / dot(t5, t5);
	float3 t10 = patch[0].normal + patch[2].normal;
	float t11 = 2 * dot(t6, t10) / dot(t6, t6);
	float3 t12 = patch[1].position - patch[0].position;
	float t13 = dot(t12, patch[0].normal);
	float t14 = 2 * dot(t12, t7) / dot(t12, t12);
	o.edges[0] = Factor;
	o.position3 = 0.333333343 * (2 * patch[0].position + patch[1].position - t13 * patch[0].normal);
	o.edges[1] = Factor;
	o.position4 = 0.333333343 * (2 * patch[1].position + patch[0].position - t0 * patch[1].normal);
	o.edges[2] = Factor;
	o.position5 = 0.333333343 * (2 * patch[1].position + patch[2].position - t1 * patch[1].normal);
	o.inside = Factor;
	o.position6 = 0.333333343 * (2 * patch[2].position + patch[1].position - t2 * patch[2].normal);
	o.position7 = 0.333333343 * (2 * patch[2].position + patch[0].position - t3 * patch[2].normal);
	o.position8 = 0.333333343 * (2 * patch[0].position + patch[2].position - t4 * patch[0].normal);
	o.normal3 = normalize(t12 * -t14 + t7);
	o.normal4 = normalize(t5 * -t9 + t8);
	o.normal5 = normalize(t6 * -t11 + t10);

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
