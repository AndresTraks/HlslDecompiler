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

	float t0 = clamp(k / distance(0.5 * (patch[0].wpos + patch[1].wpos), eye), 1, 16);
	float t1 = clamp(k / distance(0.5 * (patch[1].wpos + patch[2].wpos), eye), 1, 16);
	float t2 = clamp(k / distance(0.5 * (patch[2].wpos + patch[3].wpos), eye), 1, 16);
	float t3 = clamp(k / distance(0.5 * (patch[3].wpos + patch[0].wpos), eye), 1, 16);
	o.edges[0] = t0;
	o.lod = 0.25 * (t0 + t1 + t2 + t3);
	o.edges[1] = t1;
	o.edges[2] = t2;
	o.edges[3] = t3;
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
