cbuffer C : register(b0)
{
	float4x4 cas[4];
	float4 splitFar;
	float bias;
	float normalOffset;
	float blendBand;
	float2 poisson[4];
	float texel;
};

SamplerComparisonState cmp;
Texture2DArray<float> sm;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 wpos : WPOS;
	float viewz : VIEWZ;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t0 = i.normal * normalOffset + i.wpos;
	int t1 = i.viewz < splitFar.x ? 0 : i.viewz < splitFar.y ? 1 : i.viewz < splitFar.z ? 2 : 3;
	float3 t2 = mul(float4(t0, 1), (float4x3)cas[t1]);
	float t3 = (float)t1;
	float t4 = t2.z - bias;
	float t5 = (splitFar[t1] - i.viewz) / blendBand;
	float t6 = 0;
	[unroll]
	for (int i_ = 0; i_ < 4; i_++) {
		t6 += sm.SampleCmpLevelZero(cmp, float3(poisson[i_] * texel + t2.xy, t3), t4).x;
	}
	float t7 = 0.25 * t6;
	if (t1 < 3 && t5 < 1) {
		float3 t8 = mul(float4(t0, 1), (float4x3)cas[t1 + 1]);
		float t9 = (float)(t1 + 1);
		float t10 = t8.z - bias;
		float t11 = 0;
		[unroll]
		for (int j = 0; j < 4; j++) {
			t11 += sm.SampleCmpLevelZero(cmp, float3(poisson[j] * texel + t8.xy, t9), t10).x;
		}
		t7 = lerp(0.25 * t11, 0.25 * t6, t5);
	}
	return float4(t7, t7, t7, 1);
}
