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

	o.edges[0] = patch[icb[4].z].position.x * weights[icb[0].w] + factor + patch[icb[3].y].position.y * weights[icb[3].x + 4] + patch[3].position.z * weights[icb[0].w + 2] + patch[icb[0].y].position.x + patch[0 < 1 ? 1 : 0].position.y * weights[icb[0].z + 5] + patch[1 + (0 < 1 ? 1 : 0)].position.z * weights[icb[0].x + 2];
	o.edges[1] = patch[icb[5].z].position.x * weights[icb[1].w] + factor + patch[icb[4].y].position.y * weights[icb[4].x + 4] + patch[2].position.z * weights[icb[1].w + 2] + patch[icb[1].y].position.x + patch[1 < 1 ? 1 : 1].position.y * weights[icb[1].z + 5] + patch[1 + (1 < 1 ? 1 : 1)].position.z * weights[icb[1].x + 2];
	o.edges[2] = patch[icb[6].z].position.x * weights[icb[2].w] + factor + patch[icb[5].y].position.y * weights[icb[5].x + 4] + patch[1].position.z * weights[icb[2].w + 2] + patch[icb[2].y].position.x + patch[2 < 1 ? 1 : 2].position.y * weights[icb[2].z + 5] + patch[1 + (2 < 1 ? 1 : 2)].position.z * weights[icb[2].x + 2];
	o.edges[3] = patch[icb[7].z].position.x * weights[icb[3].w] + factor + patch[icb[6].y].position.y * weights[icb[6].x + 4] + patch[0].position.z * weights[icb[3].w + 2] + patch[icb[3].y].position.x + patch[3 < 1 ? 1 : 0].position.y * weights[icb[3].z + 5] + patch[1 + (3 < 1 ? 1 : 0)].position.z * weights[icb[3].x + 2];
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
	return patch[sv_outputcontrolpointid].position + patch[sv_outputcontrolpointid].position;
}
