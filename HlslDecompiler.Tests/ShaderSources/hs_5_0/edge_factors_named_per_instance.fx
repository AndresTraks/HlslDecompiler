cbuffer C : register(b0)
{
	float4x4 viewProj;
	float2 screen;
	float pixelsPerEdge;
	float maxFactor;
};

struct HS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

struct HS_OUT
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

struct HS_CONST
{
	float edges[4] : SV_TessFactor;
	float inside[2] : SV_InsideTessFactor;
};

HS_CONST constants(InputPatch<HS_IN, 4> patch)
{
	HS_CONST o;

	float t0 = mul(float4(patch[0].position, 1), viewProj).w;
	float t1 = mul(float4(patch[3].position, 1), viewProj).w;
	float t2 = mul(float4(patch[0].position, 1), viewProj).w;
	float t3 = mul(float4(patch[1].position, 1), viewProj).w;
	float t4 = mul(float4(patch[1].position, 1), viewProj).w;
	float t5 = mul(float4(patch[2].position, 1), viewProj).w;
	float t6 = mul(float4(patch[2].position, 1), viewProj).w;
	float t7 = mul(float4(patch[3].position, 1), viewProj).w;
	o.edges[0] = clamp(distance(mul(float4(patch[0].position, 1), (float4x2)viewProj) / t0 * screen, mul(float4(patch[3].position, 1), (float4x2)viewProj) / t1 * screen) / pixelsPerEdge, 1, maxFactor);
	o.edges[1] = clamp(distance(mul(float4(patch[0].position, 1), (float4x2)viewProj) / t2 * screen, mul(float4(patch[1].position, 1), (float4x2)viewProj) / t3 * screen) / pixelsPerEdge, 1, maxFactor);
	o.edges[2] = clamp(distance(mul(float4(patch[1].position, 1), (float4x2)viewProj) / t4 * screen, mul(float4(patch[2].position, 1), (float4x2)viewProj) / t5 * screen) / pixelsPerEdge, 1, maxFactor);
	o.edges[3] = clamp(distance(mul(float4(patch[2].position, 1), (float4x2)viewProj) / t6 * screen, mul(float4(patch[3].position, 1), (float4x2)viewProj) / t7 * screen) / pixelsPerEdge, 1, maxFactor);
	o.inside[0] = max(o.edges[1], o.edges[3]);
	o.inside[1] = max(o.edges[0], o.edges[2]);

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

	o.position = patch[sv_outputcontrolpointid].position;
	o.normal = normalize(patch[sv_outputcontrolpointid].normal);

	return o;
}
