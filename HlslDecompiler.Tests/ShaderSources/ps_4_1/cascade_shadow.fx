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
	float4 t2 = mul(float4(i.texcoord, 1), cascadeTransform[min(t0, 3)]);
	float2 t3 = t2.xy / t2.w;
	float2 t4 = float2(0.5, -0.5) * t3 + 0.5;
	float t5 = t2.z / t2.w - ((1 - saturate(i.normal.y)) * shadowParameters.x + shadowParameters.y);
	float t6 = (float)min(t0, 3);
	float t7 = cascades.SampleCmpLevelZero(shadowSampler, float3(0.5 * t3.x + 0.5 + shadowParameters.z, -0.5 * t3.y + 0.5, t6), t5).x;
	float t8 = cascades.SampleCmpLevelZero(shadowSampler, float3(t4, t6), t5).x;
	float t9 = cascades.SampleCmpLevelZero(shadowSampler, float3(t4.x - shadowParameters.z, t4.y, t6), t5).x;
	float t10 = saturate(i.normal.y) * (t7 + t8 + t9);
	return 0.333333343 * t10;
}
