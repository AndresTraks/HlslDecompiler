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

	float t0 = dot(patch[0 < 1 ? 0 : 2].position - patch[2].position, patch[2].normal);
	float t1 = dot(patch[1 < 1 ? 0 : 2].position - patch[0].position, patch[0].normal);
	float3 t2 = patch[1].position - patch[0].position;
	float3 t3 = patch[2].position - patch[1].position;
	float3 t4 = patch[0].position - patch[2].position;
	int t5 = 0 < 2 ? 0 : -1;
	float t6 = dot(patch[0 < 2 ? 1 : 4].position - patch[t5].position, patch[t5].normal);
	int t7 = 1 < 2 ? 1 : 0;
	float t8 = dot(patch[1 < 2 ? 0 : 3].position - patch[t7].position, patch[t7].normal);
	int t9 = 2 < 2 ? 2 : 1;
	float t10 = dot(patch[2 < 2 ? -1 : 2].position - patch[t9].position, patch[t9].normal);
	int t11 = 3 < 2 ? 3 : 2;
	float t12 = dot(patch[3 < 2 ? -2 : 1].position - patch[t11].position, patch[t11].normal);
	float3 t13 = patch[0].normal + patch[1].normal;
	float t14 = 2 * dot(t2, t13) / dot(t2, t2);
	float3 t15 = patch[1].normal + patch[2].normal;
	float t16 = 2 * dot(t3, t15) / dot(t3, t3);
	float3 t17 = patch[2].normal + patch[0].normal;
	float t18 = 2 * dot(t4, t17) / dot(t4, t4);
	int2 t19 = int2(-1, 2);
	o.edges[0] = Factor;
	o.position3 = 0.333333343 * (2 * patch[t5].position + patch[0 < 2 ? 1 : 4].position - t6 * patch[t5].normal);
	o.edges[1] = Factor;
	o.position4 = 0.333333343 * (2 * patch[t7].position + patch[1 < 2 ? 0 : 3].position - t8 * patch[t7].normal);
	o.edges[2] = Factor;
	o.position5 = 0.333333343 * (2 * patch[t9].position + patch[2 < 2 ? -1 : 2].position - t10 * patch[t9].normal);
	o.inside = Factor;
	o.position6 = 0.333333343 * (2 * patch[t11].position + patch[3 < 2 ? -2 : 1].position - t12 * patch[t11].normal);
	o.position7 = 0.333333343 * (2 * patch[2].position + patch[0 < 1 ? 0 : 2].position - t0 * patch[2].normal);
	o.position8 = 0.333333343 * (2 * patch[0].position + patch[1 < 1 ? 0 : 2].position - t1 * patch[0].normal);
	o.normal3 = normalize(-t14 * t2 + t13);
	o.normal4 = normalize(-t16 * t3 + t15);
	o.normal5 = normalize(-t18 * t4 + t17);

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
