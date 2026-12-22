cbuffer C : register(b0)
{
	float4x4 proj;
	float stepSize;
	uint maxSteps;
};

SamplerState s;
Texture2D depthTex;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 position : POSITION;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t0 = i.position;
	for (uint t1 = 0; t1 < maxSteps; t1++) {
		t0 += i.normal * stepSize;
		float t2 = mul(float4(t0, 1), proj).w;
		float2 t3 = mul(float4(t0, 1), (float4x2)proj) / t2;
		float t4 = depthTex.SampleLevel(s, t3, 0).x;
		if (t4 < mul(float4(t0, 1), proj).z / t2) return float4(t3, 0, 1);
	}
	return 0;
}
