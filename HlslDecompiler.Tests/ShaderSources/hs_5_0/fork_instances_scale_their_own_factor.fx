cbuffer Tess : register(b0)
{
	float3 cameraPos;
	float tessFactor;
};

struct HS_IN
{
	float3 position : POSITION;
	float2 texcoord : TEXCOORD;
};

struct HS_OUT
{
	float3 position : POSITION;
	float2 texcoord : TEXCOORD;
};

struct HS_CONST
{
	float edges[3] : SV_TessFactor;
	float inside : SV_InsideTessFactor;
};

HS_CONST constants(InputPatch<HS_IN, 3> patch)
{
	HS_CONST o;

	float t0 = 16 * tessFactor / distance(0.5 * (patch[2].position + patch[1].position), cameraPos);
	float t1 = 16 * tessFactor / distance(0.5 * (patch[0].position + patch[2].position), cameraPos);
	float t2 = 16 * tessFactor / distance(0.5 * (patch[1].position + patch[0].position), cameraPos);
	float t3 = clamp(t0, 1, 64);
	float t4 = clamp(t1, 1, 64);
	float t5 = clamp(t2, 1, 64);
	o.edges[0] = t3;
	o.edges[1] = t4;
	o.edges[2] = t5;
	o.inside = 0.333333343 * (t3 + t4 + t5);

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
	o.texcoord = patch[sv_outputcontrolpointid].texcoord;

	return o;
}
