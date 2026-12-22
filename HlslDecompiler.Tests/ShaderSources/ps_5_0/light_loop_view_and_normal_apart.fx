struct Light
{
	float3 pos;
	float radius;
	float3 color;
	float pad;
};

cbuffer C : register(b0)
{
	Light lights[16];
	uint lightCount;
	float3 eye;
};

SamplerState s;
Texture2D albedoTex;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 position : POSITION;
	float3 normal : NORMAL;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t0 = eye - i.position;
	float3 t1 = normalize(i.normal);
	float t2 = rsqrt(dot(t0, t0));
	float3 t3 = 0;
	for (uint t4 = 0; t4 < lightCount; t4++) {
		float3 t5 = lights[t4].pos - i.position;
		float t6 = length(t5);
		float t7 = saturate(1 - t6 / lights[t4].radius);
		float t8 = t7 * t7;
		float3 t9 = t5 / t6;
		float t10 = pow(saturate(dot(t1, normalize(t0 * t2 + t9))), 32) + saturate(dot(t1, t9));
		t3 += t8 * lights[t4].color * t10;
	}
	float3 t11 = albedoTex.Sample(s, i.texcoord).xyz;
	return float4(t3 * t11, 1);
}
