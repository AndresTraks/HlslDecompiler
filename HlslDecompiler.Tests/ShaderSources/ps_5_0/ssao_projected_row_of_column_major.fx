cbuffer C : register(b0)
{
	float4 kernel[16];
	float radius;
	float4x4 proj;
};

SamplerState s;
Texture2D<float> depthTex;
Texture2D<float3> normalTex;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t0 = normalTex.Sample(s, i.texcoord);
	float3 t1 = normalize(2 * t0 - 1);
	float t2 = 0;
	[loop]
	for (int j = 0; j < 16; j++) {
		float3 t4 = (dot(kernel[j].xyz, t1) < 0 ? -kernel[j].xyz : kernel[j].xyz) * radius + i.texcoord1;
		float t5 = mul(proj, float4(t4, 1)).w;
		float t6 = depthTex.SampleLevel(s, float2(0.5, -0.5) * (mul((float2x4)proj, float4(t4, 1)) / t5) + 0.5, 0);
		t2 += smoothstep(0, 1, radius / abs(i.texcoord1.z - t6)) * step(t6, t4.z - 0.0199999996);
	}
	return -0.0625 * t2 + 1;
}
