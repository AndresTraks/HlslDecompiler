cbuffer C : register(b0)
{
	float exposure;
};

SamplerState s;
Texture2D hdr;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t0 = hdr.Sample(s, i.texcoord).xyz;
	float3 t1 = t0 * exposure;
	float3 t2 = saturate(t1 * (2.50999999 * t1 + 0.0299999993) / (t1 * (2.43000007 * t1 + 0.589999974) + 0.140000001));
	float3 t3 = 1.05499995 * pow(t2, 0.416666657) - 0.0549999997;
	float3 t4 = 0.00313080009 >= t2 ? 12.9200001 * t2 : t3;
	return float4(t4, dot(t4, float3(0.298999995, 0.587000012, 0.114000000)));
}
