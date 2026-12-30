float2 texel;
sampler2D src;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0.xy = texel.xy;
	r1 = r0.xyxy * float4(-1.5, 0, -0.5, 0) + texcoord.xyxy;
	r2 = tex2D(src, r1.xy);
	r1 = tex2D(src, r1.zw);
	r1 = r1 + r2;
	r0 = r0.xyxy * float4(0.5, 0, 1.5, 0) + texcoord.xyxy;
	r2 = tex2D(src, r0.xy);
	r0 = tex2D(src, r0.zw);
	r1 = r1 + r2;
	r0 = r0 + r1;
	o = r0 * 0.25;

	return o;
}
