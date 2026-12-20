cbuffer Params : register(b0)
{
	float4x4 viewProjection;
	float3 cameraPos;
	float maxDistance;
	float thickness;
	int stepCount;
};

SamplerState linearSampler;
Texture2D sceneColour;
Texture2D<float> depthBuffer;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t0 = normalize(i.texcoord1 - cameraPos);
	float3 t1 = reflect(t0, normalize(i.normal));
	float t2 = (float)stepCount;
	float4 t3 = 0;
	for (int t4 = 1; stepCount >= t4; t4 = t4 + 1) {
		float3 t5 = t1 * ((float)t4 * maxDistance / t2) + i.texcoord1;
		float t6 = dot(float4(t5, 1), transpose(viewProjection)[3]);
		float2 t7 = float2(0.5, -0.5) * (mul(float4(t5, 1), (float4x2)viewProjection) / t6) + 0.5;
		if (any(t7 < 0) || any(t7 > 1)) {
			break;
		}
		float t8 = dot(float4(t5, 1), transpose(viewProjection)[2]) / t6;
		float t9 = depthBuffer.SampleLevel(linearSampler, t7, 0).x;
		if (t8 - t9 < thickness && t9 < t8) {
			t3 = float4(sceneColour.SampleLevel(linearSampler, t7, 0).xyz, 1);
			break;
		}
		t3 = 0;
	}
	return float4(t3.xyz * t3.w, t3.w);
}
