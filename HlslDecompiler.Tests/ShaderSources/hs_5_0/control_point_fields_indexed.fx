cbuffer Params : register(b0)
{
	float factor;
};

struct HS_IN
{
	float3 position : POSITION;
	float3 texcoord : TEXCOORD;
	float3 tangent : TANGENT;
};

struct HS_OUT
{
	float3 position : POSITION;
};

struct HS_CONST
{
	float edges[4] : SV_TessFactor;
	float inside[2] : SV_InsideTessFactor;
	float3 cornertangent[2] : CORNERTANGENT;
	float3 corneruv[2] : CORNERUV;
};

HS_CONST constants(InputPatch<HS_IN, 4> patch)
{
	HS_CONST o;

	int t0 = 0 < 2 ? 1 : 0;
	int t1 = 1 < 2 ? 1 : 0;
	int t2 = 2 < 2 ? 1 : 0;
	int t3 = 3 < 2 ? 1 : 0;
	o.edges[0] = factor;
	o.edges[1] = factor;
	o.edges[2] = factor;
	o.edges[3] = factor;
	o.inside[0] = factor;
	o.inside[1] = factor;
	o.cornertangent[0] = (t0 == 0 ? patch[0].texcoord : patch[0].tangent);
	o.cornertangent[1] = (t1 == 0 ? patch[1].texcoord : patch[1].tangent);
	o.corneruv[0] = (t2 == 0 ? patch[0].texcoord : patch[0].tangent);
	o.corneruv[1] = (t3 == 0 ? patch[1].texcoord : patch[1].tangent);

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
