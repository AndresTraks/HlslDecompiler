float2 texel;
float threshold;
sampler2D hdr;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = tex2D(hdr, -0.5 * texel + texcoord);
	float4 t1 = tex2D(hdr, 1.5 * texel + texcoord);
	float4 t2 = tex2D(hdr, float2(-0.5, 1.5) * texel + texcoord);
	float4 t3 = tex2D(hdr, float2(1.5, -0.5) * texel + texcoord);
	return 0.25 * (max(t0 - threshold, 0) + max(t3 - threshold, 0) + max(t2 - threshold, 0) + max(t1 - threshold, 0));
}
