float4 c0;
sampler2D s0;
sampler2D s1;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float4 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r8;
	float3 r2;
	float4 r9;
	float4 r0;
	r8 = tex2D(s0, i.texcoord.xy);
	r2.xy = r8.wx;
	r9 = tex2D(s1, r2.xy);
	r0 = r9 * i.color;
	r2 = r0.xyz + c0.xyz;
	r0.xyz = r2.xyz * 0.5;
	o = r0;

	return o;
}
