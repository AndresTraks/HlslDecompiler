cbuffer C : register(b0)
{
	float4x4 viewProj;
	float pixelsPerEdge;
	float maxFactor;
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
	float edges[3] : SV_TessFactor;
	float inside : SV_InsideTessFactor;
};

HS_CONST constants(InputPatch<HS_IN, 3> patch)
{
	HS_CONST o;

	[unroll]
	for (int i = 0; i < 3; i++) {
		float4 t0 = mul(float4(patch[(i + 1) % 3].position, 1), viewProj);
		float3 t1 = t0.xyz / t0.w;
		float4 t2 = mul(float4(patch[(i + 2) % 3].position, 1), viewProj);
		float3 t3 = t2.xyz / t2.w;
		o.edges[i] = clamp(distance(t1, t3) * pixelsPerEdge, 1, maxFactor);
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

	return o;
}
