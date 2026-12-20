cbuffer C : register(b0)
{
	float2 texel;
	float threshold;
};

SamplerState lin;
Texture2D src;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t1 = src.SampleLevel(lin, i.texcoord, 0, int2(-1, 0)).xyz;
	float3 t2 = src.SampleLevel(lin, i.texcoord, 0, int2(0, -1)).xyz;
	float3 t3 = src.SampleLevel(lin, i.texcoord, 0, int2(0, 1)).xyz;
	float3 t4 = src.SampleLevel(lin, i.texcoord, 0, int2(1, 0)).xyz;
	float3 t0 = src.SampleLevel(lin, i.texcoord, 0).xyz;
	float t5 = dot(t0, float3(0.298999995, 0.587000012, 0.114000000));
	float4 t6 = mul(float4x3(t2, t3, t4, t1), float3(0.298999995, 0.587000012, 0.114000000));
	float2 t7 = max(t6.xz, t6.yw);
	float t8 = max(t5, max(t7.x, t7.y));
	float2 t9 = min(t6.xz, t6.yw);
	if (t8 - min(t5, min(t9.x, t9.y)) < t8 * threshold) return float4(t0, 1);
	float2 t10 = t6.xz + t6.yw;
	bool t11 = abs(-2 * t5 + t10.x) >= abs(-2 * t5 + t10.y);
	float t12 = (t11 ? abs(t6.x - t5) : abs(t6.w - t5)) >= (t11 ? abs(t6.y - t5) : abs(t6.z - t5)) ? -0.5 : 0.5;
	float3 t13 = src.SampleLevel(lin, t12 * float2(t11 ? 0 : texel.x, t11 ? texel.y : 0) + i.texcoord, 0).xyz;
	return float4(lerp(t0, t13, 0.5), 1);
}
