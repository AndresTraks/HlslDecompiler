cbuffer cb : register(b0)
{
	float time;
	float3 eyePos;
	float4 tint;
};

SamplerState samp;
Texture2D normal0;
Texture2D normal1;
Texture2D reflection;
Texture2D refraction;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 texcoord : TEXCOORD;
	float4 texcoord1 : TEXCOORD1;
	float2 texcoord2 : TEXCOORD2;
};

float4 main(PS_IN i) : SV_Target
{
	float2 t0 = 0.5 * (i.texcoord1.xy / i.texcoord1.w) + 0.5;
	float3 t1 = normal0.Sample(samp, float2(0.0199999996 * time + i.texcoord2.x, i.texcoord2.y)).xyz;
	float3 t2 = normal1.Sample(samp, float2(1.70000005 * i.texcoord2.x, 1.70000005 * i.texcoord2.y - 0.0130000003 * time)).xyz;
	float3 t3 = 2 * t1 - 1 + 2 * t2 - 1;
	float3 t4 = normalize(t3);
	float3 t5 = normalize(eyePos - i.texcoord);
	float t6 = 1 - saturate(dot(t5, t4));
	float t7 = t6 * t6;
	float t8 = 0.899999976 * (t7 * t7 * t6) + 0.100000001;
	float3 t9 = reflection.Sample(samp, 0.0299999993 * t4.xz + t0).xyz;
	float3 t10 = refraction.Sample(samp, -0.0199999996 * t4.xz + t0).xyz;
	return float4(lerp(t10, t9, t8) * tint.xyz, 1);
}
