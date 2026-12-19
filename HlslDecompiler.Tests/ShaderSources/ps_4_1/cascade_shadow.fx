float4x4 cascadeTransform[4];
float4 cascadeSplit;
float4 shadowParameters;

SamplerComparisonState shadowSampler;
Texture2DArray cascades;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	int t0 = 0;
	for (int t1 = 0; t1 < 4; t1 = t1 + 1) {
		t0 = cascadeSplit[t1] < i.texcoord1 ? t1 + 1 : t0;
	}
	int t2 = min(t0, 3);
	float4 t3 = mul(float4(i.texcoord, 1), cascadeTransform[t2]);
	float2 t4 = t3.xy / t3.w;
	float2 t5 = float2(0.5, -0.5) * t4 + 0.5;
	float t6 = t3.z / t3.w - ((1 - saturate(i.normal.y)) * shadowParameters.x + shadowParameters.y);
	float t7 = cascades.SampleCmpLevelZero(shadowSampler, float3(0.5 * t4.x + 0.5 + shadowParameters.z, -0.5 * t4.y + 0.5, (float)t2), t6).x;
	float t8 = cascades.SampleCmpLevelZero(shadowSampler, float3(t5, (float)t2), t6).x;
	float t9 = cascades.SampleCmpLevelZero(shadowSampler, float3(t5.x - shadowParameters.z, t5.y, (float)t2), t6).x;
	float t10 = saturate(i.normal.y) * (t7 + t8 + t9);
	return 0.333333343 * t10;
}
