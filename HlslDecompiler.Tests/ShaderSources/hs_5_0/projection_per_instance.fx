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

	float4 t0 = mul(float4(patch[1].position, 1), viewProj);
	float3 t1 = t0.xyz / t0.w;
	float4 t2 = mul(float4(patch[0].position, 1), viewProj);
	float3 t3 = t2.xyz / t2.w;
	float t4 = clamp(distance(t3, t1) * pixelsPerEdge, 1, maxFactor);
	float4 t5 = mul(float4(patch[0].position, 1), viewProj);
	float3 t6 = t5.xyz / t5.w;
	float4 t7 = mul(float4(patch[2].position, 1), viewProj);
	float3 t8 = t7.xyz / t7.w;
	float t9 = clamp(distance(t8, t6) * pixelsPerEdge, 1, maxFactor);
	float4 t10 = mul(float4(patch[2].position, 1), viewProj);
	float3 t11 = t10.xyz / t10.w;
	float4 t12 = mul(float4(patch[1].position, 1), viewProj);
	float3 t13 = t12.xyz / t12.w;
	float t14 = clamp(distance(t13, t11) * pixelsPerEdge, 1, maxFactor);
	o.edges[0] = t14;
	o.edges[1] = t9;
	o.edges[2] = t4;
	o.inside = 0.333333343 * (t9 + t14 + t4);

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
