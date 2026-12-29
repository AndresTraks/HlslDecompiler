float scale;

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
	float3 b210 : B210;
	float3 b120 : B120;
};

HS_CONST constants(InputPatch<HS_IN, 3> patch)
{
	HS_CONST o;

	[unroll]
	for (int i = 0; i < 3; i++) {
		o.edges[i] = distance(patch[(i + 1) % 3].position, patch[(i + 2) % 3].position) * scale;
	}
	o.b210 = 0.333333343 * (2 * patch[0].position + patch[1].position);
	o.b120 = 0.333333343 * (2 * patch[1].position + patch[0].position);
	o.inside = 0.333333343 * (o.edges[0] + o.edges[1] + o.edges[2]);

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
	o.texcoord = 2 * patch[sv_outputcontrolpointid].texcoord;

	return o;
}
