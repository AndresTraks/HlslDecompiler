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
	float4 t0 = tex2D(base, i.texcoord);
	float3 t1 = tex2D(detail, i.texcoord1).xyz;
	float4 t2 = t0 * i.color;
	return float4(lerp(fogColor.xyz, 2 * t1 * t2.xyz, saturate(i.texcoord2)), t2.w);
}
