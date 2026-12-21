cbuffer C : register(b0)
{
	float Factor;
};

struct HS_IN
{
	float3 worldpos : WORLDPOS;
	float2 texcoord : TEXCOORD;
	float3 tangent : TANGENT;
};

struct HS_OUT
{
	float3 bezierpos : BEZIERPOS;
};

struct HS_CONST
{
	float edges[4] : SV_TessFactor;
	float inside[2] : SV_InsideTessFactor;
	float3 tangent[4] : TANGENT;
	float2 texcoord[4] : TEXCOORD;
};

HS_CONST constants(InputPatch<HS_IN, 16> patch)
{
	HS_CONST o;

	o.edges[0] = Factor;
	o.edges[1] = Factor;
	o.edges[2] = Factor;
	o.edges[3] = Factor;
	o.inside[0] = Factor;
	o.inside[1] = Factor;
	o.tangent[0] = patch[0].tangent;
	o.tangent[1] = patch[1].tangent;
	o.tangent[2] = patch[2].tangent;
	o.tangent[3] = patch[3].tangent;
	o.texcoord[0] = patch[0].texcoord;
	o.texcoord[1] = patch[1].texcoord;
	o.texcoord[2] = patch[2].texcoord;
	o.texcoord[3] = patch[3].texcoord;

	return o;
}

[domain("quad")]
[partitioning("integer")]
[outputtopology("triangle_cw")]
[outputcontrolpoints(16)]
[patchconstantfunc("constants")]
float3 main(InputPatch<HS_IN, 16> patch, uint sv_outputcontrolpointid : SV_OutputControlPointID) : BEZIERPOS
{
	return patch[sv_outputcontrolpointid].worldpos;
}
