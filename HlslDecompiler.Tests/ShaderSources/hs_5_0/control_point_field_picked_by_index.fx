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
	o.tangent[0] = float3(((0 < 4 ? 1 : 0) == 0 ? patch[0].texcoord.x : patch[0].tangent.x), ((0 < 4 ? 1 : 0) == 0 ? patch[0].texcoord.y : patch[0].tangent.y), patch[0].tangent.z);
	o.tangent[1] = float3(((1 < 4 ? 1 : 0) == 0 ? patch[1].texcoord.x : patch[1].tangent.x), ((1 < 4 ? 1 : 0) == 0 ? patch[1].texcoord.y : patch[1].tangent.y), patch[1].tangent.z);
	o.tangent[2] = float3(((2 < 4 ? 1 : 0) == 0 ? patch[2].texcoord.x : patch[2].tangent.x), ((2 < 4 ? 1 : 0) == 0 ? patch[2].texcoord.y : patch[2].tangent.y), patch[2].tangent.z);
	o.tangent[3] = float3(((3 < 4 ? 1 : 0) == 0 ? patch[3].texcoord.x : patch[3].tangent.x), ((3 < 4 ? 1 : 0) == 0 ? patch[3].texcoord.y : patch[3].tangent.y), patch[3].tangent.z);
	o.texcoord[0] = float2(((4 < 4 ? 1 : 0) == 0 ? patch[0].texcoord.x : patch[0].tangent.x), ((4 < 4 ? 1 : 0) == 0 ? patch[0].texcoord.y : patch[0].tangent.y));
	o.texcoord[1] = float2(((5 < 4 ? 1 : 0) == 0 ? patch[1].texcoord.x : patch[1].tangent.x), ((5 < 4 ? 1 : 0) == 0 ? patch[1].texcoord.y : patch[1].tangent.y));
	o.texcoord[2] = float2(((6 < 4 ? 1 : 0) == 0 ? patch[2].texcoord.x : patch[2].tangent.x), ((6 < 4 ? 1 : 0) == 0 ? patch[2].texcoord.y : patch[2].tangent.y));
	o.texcoord[3] = float2(((7 < 4 ? 1 : 0) == 0 ? patch[3].texcoord.x : patch[3].tangent.x), ((7 < 4 ? 1 : 0) == 0 ? patch[3].texcoord.y : patch[3].tangent.y));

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
