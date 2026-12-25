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

	float4 t0 = mul(float4(patch[3].position, 1), viewProj);
	float2 t1 = t0.xy / t0.w;
	float4 t2 = mul(float4(patch[2].position, 1), viewProj);
	float2 t3 = t2.xy / t2.w;
	float4 t4 = mul(float4(patch[2].position, 1), viewProj);
	float2 t5 = t4.xy / t4.w;
	float4 t6 = mul(float4(patch[1].position, 1), viewProj);
	float2 t7 = t6.xy / t6.w;
	float4 t8 = mul(float4(patch[1].position, 1), viewProj);
	float2 t9 = t8.xy / t8.w;
	float4 t10 = mul(float4(patch[0].position, 1), viewProj);
	float2 t11 = t10.xy / t10.w;
	float4 t12 = mul(float4(patch[3].position, 1), viewProj);
	float2 t13 = t12.xy / t12.w;
	float4 t14 = mul(float4(patch[0].position, 1), viewProj);
	float2 t15 = t14.xy / t14.w;
	o.edges[0] = clamp(distance(t15 * screen, t13 * screen) / pixelsPerEdge, 1, maxFactor);
	o.edges[1] = clamp(distance(t11 * screen, t9 * screen) / pixelsPerEdge, 1, maxFactor);
	o.edges[2] = clamp(distance(t7 * screen, t5 * screen) / pixelsPerEdge, 1, maxFactor);
	o.edges[3] = clamp(distance(t3 * screen, t1 * screen) / pixelsPerEdge, 1, maxFactor);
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
