cbuffer C : register(b0)
{
	float4x4 viewProj;
	float2 screenSize;
	float pixelsPerEdge;
	float maxFactor;
};

struct PS_IN
{
	float3 a : A;
	float3 b : B;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = mul(float4(i.b, 1), viewProj);
	float2 t1 = t0.xy / t0.w;
	float4 t2 = mul(float4(i.a, 1), viewProj);
	float2 t3 = t2.xy / t2.w;
	float t4 = distance(0.5 * t3 * screenSize, 0.5 * t1 * screenSize) / pixelsPerEdge;
	return clamp(t4, 1, maxFactor);
}
