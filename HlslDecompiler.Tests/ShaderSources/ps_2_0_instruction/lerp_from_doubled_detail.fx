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
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0.xy = i.texcoord.xy * detailScale.xx;
	r0 = tex2D(detail, r0.xy);
	r1 = tex2D(base, i.texcoord.xy);
	r2 = tex2D(lightmap, i.texcoord1.xy);
	r0.xyz = r0.xyz * r1.xyz;
	r1.w = r1.w * tint.w;
	r0.xyz = r0.xyz * r2.xyz;
	r0.xyz = r0.xyz * tint.xyz;
	r2.xyz = r0.xyz + r0.xyz;
	r0.xyz = r0.xyz * -2 + float3(0.5, 0.6, 0.7);
	r1.xyz = i.texcoord2.xxx * r0.xyz + r2.xyz;
	o = r1;

	return o;
}
