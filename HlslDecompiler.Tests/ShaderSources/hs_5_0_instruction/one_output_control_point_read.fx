struct HS_IN
{
	float4 p : P;
};

struct HS_OUT
{
	float4 p : P;
};

struct HS_CONST
{
	float edges[3] : SV_TessFactor;
	float inside : SV_InsideTessFactor;
};

HS_CONST constants(InputPatch<HS_IN, 3> patch, OutputPatch<HS_OUT, 3> opatch)
{
	HS_CONST o;

	o.edges[0] = opatch[0].p.x;
	o.edges[1] = opatch[1].p.y;
	o.edges[2] = opatch[2].p.z;
	o.inside = patch[0].p.w;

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

	float r0;
	r0 = sv_outputcontrolpointid;
	o.p = patch[r0.x].p + patch[r0.x].p;

	return o;
}
