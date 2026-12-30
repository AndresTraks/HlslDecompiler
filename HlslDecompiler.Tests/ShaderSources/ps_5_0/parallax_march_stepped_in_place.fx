cbuffer cb : register(b0)
{
	float depthScale;
	int steps;
};

SamplerState samp;
Texture2D heightMap;
Texture2D albedo;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float2 t0 = i.texcoord1.xy / i.texcoord1.z * depthScale / (float)steps;
	float t1 = 1 / (float)steps;
	float t2 = heightMap.SampleLevel(samp, i.texcoord, 0).x;
	float t3 = 1 - t2;
	float t4 = 0;
	float2 t5 = i.texcoord;
	while (t4 < t3) {
		t5 -= t0;
		float t7 = heightMap.SampleLevel(samp, t5, 0).x;
		t3 = 1 - t7;
		t4 += t1;
		if (t4 >= 1) {
			break;
		}
	}
	return albedo.Sample(samp, t5);
}
