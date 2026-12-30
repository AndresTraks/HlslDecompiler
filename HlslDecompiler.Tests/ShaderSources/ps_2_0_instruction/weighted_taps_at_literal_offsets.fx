float2 texel;
sampler2D src;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	float4 r4;
	r0.xyz = float3(-1.5, 0.5, 1.5);
	r1.xy = texel.xy * r0.yz + texcoord.xy;
	r2.xy = texel.xy * r0.xy + texcoord.xy;
	r3.xy = texel.xy * -r0.xy + texcoord.xy;
	r0.xy = texel.xy * -r0.yz + texcoord.xy;
	r1 = tex2D(src, r1.xy);
	r2 = tex2D(src, r2.xy);
	r3 = tex2D(src, r3.xy);
	r0 = tex2D(src, r0.xy);
	r4 = tex2D(src, texcoord.xy);
	r1 = r1 * 0.2;
	r1 = r2 * 0.1 + r1;
	r1 = r3 * 0.4 + r1;
	r0 = r0 * 0.2 + r1;
	r0 = r4 * 0.1 + r0;
	o = r0;

	return o;
}
