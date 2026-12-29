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
	[loop]
	for (int j = -1; j <= 1; j++) {
		float t6 = shadowMap.SampleCmpLevelZero(shadowSamp, float2((float)j * bias.z + t3.x, t3.y - bias.w), t4);
		t0 += t6;
	}
	[loop]
	for (int k = -1; k <= 1; k++) {
		float t8 = shadowMap.SampleCmpLevelZero(shadowSamp, float2((float)k * bias.z + t3.x, t3.y), t4);
		t0 += t8;
	}
	[loop]
	for (int n = -1; n <= 1; n++) {
		float t10 = shadowMap.SampleCmpLevelZero(shadowSamp, float2((float)n * bias.z + t3.x, t3.y + bias.w), t4);
		t0 += t10;
	}
	float4 t11 = albedo.Sample(samp, i.texcoord1);
	return 0.111111112 * t0 * t11;
}
