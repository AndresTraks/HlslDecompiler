cbuffer Tess : register(b0)
{
	float3 cameraPos;
	float tessFactor;
};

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
};

HS_CONST constants(InputPatch<HS_IN, 3> patch)
{
	HS_CONST o;

	[unroll]
	for (int i = 0; i < 3; i++) {
		o.edges[i] = clamp(16 * tessFactor / distance(0.5 * (patch[(i + 1) % 3].position + patch[(i + 2) % 3].position), cameraPos), 1, 64);
	}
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
	o.texcoord = patch[sv_outputcontrolpointid].texcoord;

	return o;
}
