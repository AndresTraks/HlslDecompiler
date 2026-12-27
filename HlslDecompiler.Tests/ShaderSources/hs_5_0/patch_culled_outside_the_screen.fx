cbuffer Tess : register(b0)
{
	float4x4 viewProj;
	float factor;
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
};

HS_CONST constants(InputPatch<HS_IN, 3> patch)
{
	HS_CONST o;

	float4 t0 = mul(float4(patch[2].position, 1), viewProj);
	float4 t1 = mul(float4(patch[1].position, 1), viewProj);
	float4 t2 = mul(float4(patch[0].position, 1), viewProj);
	float t3 = (t1.x < -t1.w || t1.w < t1.x || t1.y < -t1.w || t1.w < t1.y) && (t2.x < -t2.w || t2.w < t2.x || t2.y < -t2.w || t2.w < t2.y) && (t0.x < -t0.w || t0.w < t0.x || t0.y < -t0.w || t0.w < t0.y) ? 0 : factor;
	o.position3 = 0.333333343 * (0.100000001 * patch[2].normal + patch[2].position + (0.100000001 * patch[1].normal + patch[1].position + (0.100000001 * patch[0].normal + patch[0].position)));
	o.edges[0] = t3;
	o.edges[1] = t3;
	o.edges[2] = t3;
	o.inside = t3;

	return o;
}

[domain("tri")]
[partitioning("integer")]
[outputtopology("triangle_ccw")]
[outputcontrolpoints(3)]
[patchconstantfunc("constants")]
HS_OUT main(InputPatch<HS_IN, 3> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID)
{
	HS_OUT o;

	o.position = patch[sv_outputcontrolpointid].position;
	o.normal = normalize(patch[sv_outputcontrolpointid].normal);

	return o;
}
