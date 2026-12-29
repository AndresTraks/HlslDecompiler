cbuffer Params : register(b0)
{
	float factor;
	float weights[16];
};

static const int4 icb[8] =
{
	int4(6, 0, 2, 9),
	int4(0, 3, 5, 0),
	int4(9, 3, 0, 6),
	int4(3, 1, 3, 3),
	int4(6, 3, 2, 0),
	int4(0, 0, 0, 0),
	int4(9, 2, 3, 0),
	int4(0, 0, 1, 0),
};

struct HS_IN
{
	float3 position : POSITION;
};

struct HS_OUT
{
	float3 position : POSITION;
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
		o.edges[i] = patch[icb[i + 4].z].position.x * weights[icb[i].w] + factor + patch[icb[i + 3].y].position.y * weights[icb[i + 3].x + 4] + patch[3 - i].position.z * weights[icb[i].w + 2] + patch[icb[i].y].position.x + patch[i < 1 ? 1 : i % 3].position.y * weights[icb[i].z + 5] + patch[1 + (i < 1 ? 1 : i % 3)].position.z * weights[icb[i].x + 2];
	}
	o.inside[0] = factor;
	o.inside[1] = factor;

	return o;
}

[domain("quad")]
[partitioning("integer")]
[outputtopology("triangle_cw")]
[outputcontrolpoints(4)]
[patchconstantfunc("constants")]
float3 main(InputPatch<HS_IN, 4> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID) : POSITION
{
	return 2 * patch[sv_outputcontrolpointid].position;
}
