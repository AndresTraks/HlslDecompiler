cbuffer cb : register(b0)
{
	float4x4 world;
	float tessScale;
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
};

HS_CONST constants(InputPatch<HS_IN, 3> patch)
{
	HS_CONST o;

	o.edges[0] = tessScale;
	o.edges[1] = tessScale;
	o.edges[2] = tessScale;
	o.inside = tessScale;

	return o;
}

[domain("tri")]
[partitioning("integer")]
[outputtopology("triangle_cw")]
[outputcontrolpoints(3)]
[patchconstantfunc("constants")]
HS_OUT main(InputPatch<HS_IN, 3> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID)
{
	HS_OUT o;

	o.position = mul(float4(patch[sv_outputcontrolpointid].position, 1), (float4x3)world);
	o.normal = normalize(lerp(patch[sv_outputcontrolpointid].normal, 0.333333343 * (patch[0].normal + patch[1].normal + patch[2].normal), 0.25));

	return o;
}
