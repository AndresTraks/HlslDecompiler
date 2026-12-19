float4 fogColor;
sampler2D base : register(s0);
sampler2D detail : register(s1);

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float2 texcoord1 : TEXCOORD1;
	float texcoord2 : TEXCOORD2;
	float4 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float3 r2;
	r0 = tex2D(detail, i.texcoord1.xy);
	r1 = tex2D(base, i.texcoord.xy);
	r1 = r1 * i.color;
	r0.xyz = r0.xyz * r1.xyz;
	r2 = fogColor.xyz;
	r0.xyz = r0.xyz * 2 + -r2.xyz;
	r0.w = saturate(i.texcoord2.x);
	r1.xyz = r0.www * r0.xyz + fogColor.xyz;
	o = r1;

	return o;
}
