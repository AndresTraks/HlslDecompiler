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
	float2 t0 = float2(0, height.SampleLevel(s, i.texcoord, 0).x);
	float2 t1 = i.texcoord;
	float3 t2 = normalize(i.view);
	float2 t3 = t2.xy / t2.z * scale;
	float t4 = 1 / trunc(lerp((float)maxSteps, (float)minSteps, abs(t2.z)));
	float2 t5 = t3 * t4;
	while (t0.x < 1 && t0.x < t0.y) {
		t1 = t1 - t5;
		t0 = float2(t0.x + t4, height.SampleLevel(s, t1, 0).x);
	}
	float t6 = height.SampleLevel(s, t1 + t5, 0).x;
	float t7 = (t0.y - t0.x) / (t0.y - t0.x - (t6 - t0.x + t4));
	return albedo.Sample(s, t5 * t7 + t1);
}
