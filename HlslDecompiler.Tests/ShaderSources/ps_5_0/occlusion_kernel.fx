cbuffer Params : register(b0)
{
	float4x4 projection;
	float2 inverseSize;
	float radius;
	float bias;
	uint sampleCount;
};

static const float4 icb0[4] =
{
	float4(1, 0, 0, 0),
	float4(0, 1, 0, 0),
	float4(-1, 0, 0, 0),
	float4(0, -1, 0, 0),
};

static const float4 icb1[8] =
{
	float4(0.5, 0.5, 0.5, 0),
	float4(-0.5, 0.5, 0.5, 0),
	float4(0.5, -0.5, 0.5, 0),
	float4(-0.5, -0.5, 0.5, 0),
	float4(0.7, 0, 0.3, 0),
	float4(-0.7, 0, 0.3, 0),
	float4(0, 0.7, 0.3, 0),
	float4(0, -0.7, 0.3, 0),
};

SamplerState pointSampler;
Texture2D<float> depthMap;
Texture2D normalMap;

struct PS_IN
{
	noperspective float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = depthMap.SampleLevel(pointSampler, i.texcoord, 0).x;
	float3 t1 = normalMap.SampleLevel(pointSampler, i.texcoord, 0).xyz;
	float3 t2 = 2 * t1 - 1;
	uint t3 = (uint)i.sv_position.x & 3;
	float t4 = 0;
	for (uint t5 = 0; t5 < sampleCount; t5++) {
		float t6 = depthMap.SampleLevel(pointSampler, float2(icb0[t3].x * icb1[t5 & 7].x - icb0[t3].y * icb1[t5 & 7].y, dot(icb1[t5 & 7].yx, icb0[t3].xy)) * radius * inverseSize + i.texcoord, 0).x;
		float t7 = t0 - t6;
		t4 += bias < t7 && t7 < radius ? saturate(dot(t2, icb1[t5 & 7].xyz)) : 0;
	}
	return 1 - t4 / (float)sampleCount;
}
