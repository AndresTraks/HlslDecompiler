cbuffer C : register(b0)
{
	float4x4 cascade[4];
	float4 splits;
};

SamplerComparisonState cs;
Texture2DArray shadow;

struct PS_IN
{
	float3 position : POSITION;
	float texcoord : TEXCOORD;
};

float main(PS_IN i) : SV_Target
{
	int t0 = min((int)dot(splits < i.texcoord ? 1.0 : 0, (float4)1), 3);
	float3 t1 = mul(float4(i.position, 1), (float4x3)cascade[t0]);
	return shadow.SampleCmpLevelZero(cs, float3(float2(0.5, -0.5) * t1.xy + 0.5, (float)t0), t1.z).x;
}
