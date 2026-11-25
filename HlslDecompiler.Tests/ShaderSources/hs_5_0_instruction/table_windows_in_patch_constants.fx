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

	int4 r0;
	float2 r1;
	r0.x = -0;
	r0.y = asint(0);
	r0.z = icb[r0.y + 4].z;
	r0.w = icb[r0.y].w;
	r0.z = asint(patch[r0.z].position.x * weights[r0.w].x + factor);
	r1 = (float2)icb[r0.y + 3].xy;
	r0.z = asint(patch[r1.y].position.y * weights[r1.x + 4].x + asfloat(r0.z));
	r0.x = asint(patch[r0.x + 3].position.z * weights[r0.w + 2].x + asfloat(r0.z));
	r0.z = icb[r0.y].y;
	r0.x = asint(asfloat(r0.x) + patch[r0.z].position.x);
	r0.z = (uint)0 % 3;
	r0.w = ((uint)0 < 1) ? -1 : 0;
	r0.z = (r0.w != 0) ? 1 : r0.z;
	r0.w = icb[r0.y].z;
	r0.x = asint(patch[r0.z].position.y * weights[r0.w + 5].x + asfloat(r0.x));
	r0.w = icb[r0.y].x;
	r0.x = asint(patch[r0.z + 1].position.z * weights[r0.w + 2].x + asfloat(r0.x));
	o.edges[0] = asfloat(r0.x);
	r0.x = -1;
	r0.y = asint(1);
	r0.z = icb[r0.y + 4].z;
	r0.w = icb[r0.y].w;
	r0.z = asint(patch[r0.z].position.x * weights[r0.w].x + factor);
	r1 = (float2)icb[r0.y + 3].xy;
	r0.z = asint(patch[r1.y].position.y * weights[r1.x + 4].x + asfloat(r0.z));
	r0.x = asint(patch[r0.x + 3].position.z * weights[r0.w + 2].x + asfloat(r0.z));
	r0.z = icb[r0.y].y;
	r0.x = asint(asfloat(r0.x) + patch[r0.z].position.x);
	r0.z = (uint)1 % 3;
	r0.w = ((uint)1 < 1) ? -1 : 0;
	r0.z = (r0.w != 0) ? 1 : r0.z;
	r0.w = icb[r0.y].z;
	r0.x = asint(patch[r0.z].position.y * weights[r0.w + 5].x + asfloat(r0.x));
	r0.w = icb[r0.y].x;
	r0.x = asint(patch[r0.z + 1].position.z * weights[r0.w + 2].x + asfloat(r0.x));
	o.edges[1] = asfloat(r0.x);
	r0.x = -2;
	r0.y = asint(2);
	r0.z = icb[r0.y + 4].z;
	r0.w = icb[r0.y].w;
	r0.z = asint(patch[r0.z].position.x * weights[r0.w].x + factor);
	r1 = (float2)icb[r0.y + 3].xy;
	r0.z = asint(patch[r1.y].position.y * weights[r1.x + 4].x + asfloat(r0.z));
	r0.x = asint(patch[r0.x + 3].position.z * weights[r0.w + 2].x + asfloat(r0.z));
	r0.z = icb[r0.y].y;
	r0.x = asint(asfloat(r0.x) + patch[r0.z].position.x);
	r0.z = (uint)2 % 3;
	r0.w = ((uint)2 < 1) ? -1 : 0;
	r0.z = (r0.w != 0) ? 1 : r0.z;
	r0.w = icb[r0.y].z;
	r0.x = asint(patch[r0.z].position.y * weights[r0.w + 5].x + asfloat(r0.x));
	r0.w = icb[r0.y].x;
	r0.x = asint(patch[r0.z + 1].position.z * weights[r0.w + 2].x + asfloat(r0.x));
	o.edges[2] = asfloat(r0.x);
	r0.x = -3;
	r0.y = asint(3);
	r0.z = icb[r0.y + 4].z;
	r0.w = icb[r0.y].w;
	r0.z = asint(patch[r0.z].position.x * weights[r0.w].x + factor);
	r1 = (float2)icb[r0.y + 3].xy;
	r0.z = asint(patch[r1.y].position.y * weights[r1.x + 4].x + asfloat(r0.z));
	r0.x = asint(patch[r0.x + 3].position.z * weights[r0.w + 2].x + asfloat(r0.z));
	r0.z = icb[r0.y].y;
	r0.x = asint(asfloat(r0.x) + patch[r0.z].position.x);
	r0.z = (uint)3 % 3;
	r0.w = ((uint)3 < 1) ? -1 : 0;
	r0.z = (r0.w != 0) ? 1 : r0.z;
	r0.w = icb[r0.y].z;
	r0.x = asint(patch[r0.z].position.y * weights[r0.w + 5].x + asfloat(r0.x));
	r0.w = icb[r0.y].x;
	r0.x = asint(patch[r0.z + 1].position.z * weights[r0.w + 2].x + asfloat(r0.x));
	o.edges[3] = asfloat(r0.x);
	r0.x = asint(0);
	o.inside[0] = factor;
	r0.x = asint(1);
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
	float3 o;

	float r0;
	r0 = sv_outputcontrolpointid;
	o = patch[r0.x].position.xyz + patch[r0.x].position.xyz;

	return o;
}
