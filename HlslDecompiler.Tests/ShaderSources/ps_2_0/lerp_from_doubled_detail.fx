float4 tint;
float detailScale;
sampler2D base : register(s0);
sampler2D detail : register(s1);
sampler2D lightmap : register(s2);

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float2 texcoord1 : TEXCOORD1;
	float texcoord2 : TEXCOORD2;
};

float4 main(PS_IN i) : COLOR
{
	float4 t0 = tex2D(base, i.texcoord);
	float3 t1 = tex2D(detail, i.texcoord * detailScale).xyz;
	float3 t2 = tex2D(lightmap, i.texcoord1).xyz;
	return float4(lerp(2 * t0.xyz * t1 * t2 * tint.xyz, float3(0.5, 0.600000024, 0.699999988), i.texcoord2), t0.w * tint.w);
}
