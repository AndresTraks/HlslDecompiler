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

	[unroll]
	for (int i = 0; i < 4; i++) {
		float4 t0 = mul(float4(patch[i < 1 ? 0 : i - 1].position, 1), viewProj);
		float2 t1 = t0.xy / t0.w;
		uint t2 = (i + 2) % 3 + 1;
		float4 t3 = mul(float4(patch[t2].position, 1), viewProj);
		float2 t4 = t3.xy / t3.w;
		o.edges[i] = clamp(distance(t1 * screen, t4 * screen) / pixelsPerEdge, 1, maxFactor);
	}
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
