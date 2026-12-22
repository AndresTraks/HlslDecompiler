cbuffer C : register(b0)
{
	float scale;
	int minSteps;
	int maxSteps;
};

SamplerState s;
Texture2D albedo;
Texture2D<float> height;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float3 view : VIEW;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = height.SampleLevel(s, i.texcoord, 0).x;
	float t1 = 0;
	float2 t2 = i.texcoord;
	float3 t3 = normalize(i.view);
	float2 t4 = t3.xy / t3.z * scale;
	float t5 = 1 / trunc(lerp((float)maxSteps, (float)minSteps, abs(t3.z)));
	float2 t6 = t4 * t5;
	while (t1 < 1 && t1 < t0) {
		t2 -= t6;
		t1 += t5;
		t0 = height.SampleLevel(s, t2, 0).x;
	}
	float t7 = height.SampleLevel(s, t2 + t6, 0).x;
	float t8 = (t0 - t1) / (t0 - t1 - (t7 - t1 + t5));
	return albedo.Sample(s, t6 * t8 + t2);
}
