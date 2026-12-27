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
	float t3 = t2.z - bias.x;
	float2 t4 = float2(0.5, -0.5) * t2.xy + 0.5;
	float t5 = t4.y - bias.w;
	[loop]
	for (int t6 = -1; t6 <= 1; t6++) {
		float t7 = shadowMap.SampleCmpLevelZero(shadowSamp, float2((float)t6 * bias.z + t4.x, t5), t3);
		t0 += t7;
	}
	[loop]
	for (int t8 = -1; t8 <= 1; t8++) {
		float t9 = shadowMap.SampleCmpLevelZero(shadowSamp, float2((float)t8 * bias.z + t4.x, t4.y), t3);
		t0 += t9;
	}
	float t10 = t4.y + bias.w;
	[loop]
	for (int t11 = -1; t11 <= 1; t11++) {
		float t12 = shadowMap.SampleCmpLevelZero(shadowSamp, float2((float)t11 * bias.z + t4.x, t10), t3);
		t0 += t12;
	}
	float4 t13 = albedo.Sample(samp, i.texcoord1);
	return 0.111111112 * t0 * t13;
}
