float2 texel;
sampler2D src;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	r0.xy = texel.xy;
	r1 = r0.xyxy * float4(-0.94, -0.4, 0.94, -0.77) + texcoord.xyxy;
	r2 = tex2D(src, r1.xy);
	r1 = tex2D(src, r1.zw);
	r1 = r1 + r2;
	r2 = r0.xyxy * float4(-0.09, -0.93, 0.34, 0.29) + texcoord.xyxy;
	r3 = tex2D(src, r2.xy);
	r2 = tex2D(src, r2.zw);
	r1 = r1 + r3;
	r1 = r2 + r1;
	r2 = r0.xyxy * float4(-0.91, 0.46, -0.81, -0.88) + texcoord.xyxy;
	r3 = tex2D(src, r2.xy);
	r2 = tex2D(src, r2.zw);
	r1 = r1 + r3;
	r1 = r2 + r1;
	r0 = r0.xyxy * float4(-0.38, 0.28, 0.97, 0.75) + texcoord.xyxy;
	r2 = tex2D(src, r0.xy);
	r0 = tex2D(src, r0.zw);
	r1 = r1 + r2;
	r0 = r0 + r1;
	o = r0 * 0.125;

	return o;
}
