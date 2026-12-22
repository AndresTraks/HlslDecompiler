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
	float4 o;

	float3 r0;
	float3 r1;
	int3 r2;
	r0 = hdr.Sample(s, i.texcoord.xy).xyz;
	r0 = r0.xyz * exposure;
	r1 = r0.xyz * float3(2.50999999, 2.50999999, 2.50999999) + float3(0.0299999993, 0.0299999993, 0.0299999993);
	r1 = r0.xyz * r1.xyz;
	r2 = asint(r0.xyz * float3(2.43000007, 2.43000007, 2.43000007) + float3(0.589999974, 0.589999974, 0.589999974));
	r0 = r0.xyz * asfloat(r2.xyz) + float3(0.140000001, 0.140000001, 0.140000001);
	r0 = saturate(r1.xyz / r0.xyz);
	r1 = log2(r0.xyz);
	r1 = r1.xyz * float3(0.416666657, 0.416666657, 0.416666657);
	r1 = exp2(r1.xyz);
	r1 = r1.xyz * float3(1.05499995, 1.05499995, 1.05499995) + float3(-0.0549999997, -0.0549999997, -0.0549999997);
	r2 = (float3(0.00313080009, 0.00313080009, 0.00313080009) >= r0.xyz) ? -1 : 0;
	r0 = r0.xyz * float3(12.9200001, 12.9200001, 12.9200001);
	r0 = (r2.xyz != 0) ? r0.xyz : r1.xyz;
	o.w = dot(r0.xyz, float3(0.298999995, 0.587000012, 0.114000000));
	o.xyz = r0.xyz;

	return o;
}
