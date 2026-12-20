cbuffer cb : register(b0)
{
	float4x4 lightViewProj;
	float4 bias;
};

SamplerComparisonState shadowSamp;
SamplerState samp;
Texture2D shadowMap;
Texture2D albedo;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float4 texcoord : TEXCOORD;
	float2 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = 0;
	float4 t1 = mul(i.texcoord, lightViewProj);
	float3 t2 = t1.xyz / t1.w;
	float2 t3 = float2(0.5, -0.5) * t2.xy + 0.5;
	float t4 = t2.z - bias.x;
	for (int t5 = -1; t5 <= 1; t5 = t5 + 1) {
		float t6 = shadowMap.SampleCmpLevelZero(shadowSamp, float2((float)t5 * bias.z + t3.x, t3.y - bias.w), t4).x;
		t0 = t0 + t6;
	}
	for (int t7 = -1; t7 <= 1; t7 = t7 + 1) {
		float t8 = shadowMap.SampleCmpLevelZero(shadowSamp, float2((float)t7 * bias.z + t3.x, t3.y), t4).x;
		t0 = t0 + t8;
	}
	for (int t9 = -1; t9 <= 1; t9 = t9 + 1) {
		float t10 = shadowMap.SampleCmpLevelZero(shadowSamp, float2((float)t9 * bias.z + t3.x, t3.y + bias.w), t4).x;
		t0 = t0 + t10;
	}
	float4 t11 = albedo.Sample(samp, i.texcoord1);
	return 0.111111112 * t0 * t11;
}
