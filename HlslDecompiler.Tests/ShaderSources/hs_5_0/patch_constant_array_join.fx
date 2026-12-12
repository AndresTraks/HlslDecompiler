cbuffer C : register(b0)
{
	float3 eye;
	float k;
};

struct HS_IN
{
	float3 wpos : WPOS;
};

struct HS_OUT
{
	float3 wpos : WPOS;
};

struct HS_CONST
{
	float edges[4] : SV_TessFactor;
	float inside[2] : SV_InsideTessFactor;
	float lod : LOD;
	float3 corner[4] : CORNER;
};

HS_CONST constants(InputPatch<HS_IN, 4> patch)
{
	HS_CONST o;

	float t0 = k / distance(0.5 * (patch[1].wpos + patch[0].wpos), eye);
	float t1 = k / distance(0.5 * (patch[2].wpos + patch[1].wpos), eye);
	float t2 = k / distance(0.5 * (patch[3].wpos + patch[2].wpos), eye);
	float t3 = k / distance(0.5 * (patch[0].wpos + patch[3].wpos), eye);
	float t4 = clamp(t0, 1, 16);
	float t5 = clamp(t1, 1, 16);
	float t6 = clamp(t2, 1, 16);
	float t7 = clamp(t3, 1, 16);
	o.edges[0] = t4;
	o.lod = 0.25 * (t4 + t5 + t6 + t7);
	o.edges[1] = t5;
	o.edges[2] = t6;
	o.edges[3] = t7;
	o.corner[0] = patch[0].wpos - eye;
	o.corner[1] = patch[1].wpos - eye;
	o.corner[2] = patch[2].wpos - eye;
	o.corner[3] = patch[3].wpos - eye;
	o.inside[0] = 0.5 * (o.edges[1] + o.edges[3]);
	o.inside[1] = 0.5 * (o.edges[0] + o.edges[2]);

	return o;
}

[domain("quad")]
[partitioning("fractional_even")]
[outputtopology("triangle_ccw")]
[outputcontrolpoints(4)]
[patchconstantfunc("constants")]
HS_OUT main(InputPatch<HS_IN, 4> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID)
{
	HS_OUT o;

	o.wpos = patch[sv_outputcontrolpointid].wpos;

	return o;
}
