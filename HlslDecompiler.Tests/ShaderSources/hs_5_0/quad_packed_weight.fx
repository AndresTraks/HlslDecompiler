cbuffer C : register(b0)
{
	float detail;
};

struct HS_IN
{
	float3 position : POSITION;
	float weight : WEIGHT;
};

struct HS_OUT
{
	float3 position : POSITION;
	float weight : WEIGHT;
};

struct HS_CONST
{
	float edges[4] : SV_TessFactor;
	float inside[2] : SV_InsideTessFactor;
};

HS_CONST constants(InputPatch<HS_IN, 4> patch)
{
	HS_CONST o;

	[unroll]
	for (int i = 0; i < 4; i++) {
		o.edges[i] = max(patch[i].weight, patch[(i + 1) & 3].weight) * detail;
	}
	o.inside[0] = 0.5 * (o.edges[0] + o.edges[2]);
	o.inside[1] = 0.5 * (o.edges[1] + o.edges[3]);

	return o;
}

[domain("quad")]
[partitioning("integer")]
[outputtopology("triangle_cw")]
[outputcontrolpoints(4)]
[patchconstantfunc("constants")]
HS_OUT main(InputPatch<HS_IN, 4> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID)
{
	HS_OUT o;

	o.position = 2 * patch[sv_outputcontrolpointid].position;
	o.weight = patch[sv_outputcontrolpointid].weight;

	return o;
}
