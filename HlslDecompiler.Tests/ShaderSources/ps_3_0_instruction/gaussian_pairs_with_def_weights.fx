float2 texel : register(c0);
sampler2D tex : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	float4 r4;
	r0.xy = texel.xy;
	r1 = r0.xyxy * float4(0, 1, 0, 2) + texcoord.xyxy;
	r2 = tex2D(tex, r1.xy);
	r1 = tex2D(tex, r1.zw);
	r3 = r0.xyxy * float4(-0, -1, -0, -2) + texcoord.xyxy;
	r4 = tex2D(tex, r3.xy);
	r3 = tex2D(tex, r3.zw);
	r1 = r1 + r3;
	r2 = r2 + r4;
	r2 = r2 * 0.1945946;
	r3 = tex2D(tex, texcoord.xy);
	r2 = r3 * 0.227027 + r2;
	r1 = r1 * 0.1216216 + r2;
	r2 = r0.xyxy * float4(0, 3, 0, 4) + texcoord.xyxy;
	r3 = tex2D(tex, r2.xy);
	r2 = tex2D(tex, r2.zw);
	r0 = r0.xyxy * float4(-0, -3, -0, -4) + texcoord.xyxy;
	r4 = tex2D(tex, r0.xy);
	r0 = tex2D(tex, r0.zw);
	r0 = r0 + r2;
	r2 = r3 + r4;
	r1 = r2 * 0.054054 + r1;
	o = r0 * 0.016216 + r1;

	return o;
}
