float2 texel;
float threshold;
sampler2D hdr;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	float4 r4;
	r0.xzw = float3(-0.5, 1.5, -0.5);
	r1.xy = texel.xy * r0.xx + texcoord.xy;
	r0.xy = texel.xy * r0.zx + texcoord.xy;
	r2.xy = texel.xy * r0.wz + texcoord.xy;
	r3.xy = texel.xy * r0.zz + texcoord.xy;
	r1 = tex2D(hdr, r1.xy);
	r0 = tex2D(hdr, r0.xy);
	r2 = tex2D(hdr, r2.xy);
	r3 = tex2D(hdr, r3.xy);
	r1 = r1 + -threshold.x;
	r4 = max(r1, 0);
	r0 = r0 + -threshold.x;
	r1 = max(r0, 0);
	r0 = r1 + r4;
	r1 = r2 + -threshold.x;
	r2 = max(r1, 0);
	r0 = r0 + r2;
	r1 = r3 + -threshold.x;
	r2 = max(r1, 0);
	r0 = r0 + r2;
	r0 = r0 * 0.25;
	o = r0;

	return o;
}
