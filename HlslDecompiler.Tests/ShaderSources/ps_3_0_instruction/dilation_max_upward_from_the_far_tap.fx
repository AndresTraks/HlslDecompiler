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
	r0 = tex2D(tex, texcoord.xy);
	r1.xy = texel.xy;
	r2 = r1.xyxy * float4(-0, -1, -0, -2) + texcoord.xyxy;
	r3 = tex2D(tex, r2.xy);
	r2 = tex2D(tex, r2.zw);
	r4 = max(r0, r3);
	r0 = max(r4, r2);
	r1 = r1.xyxy * float4(-0, -3, -0, -4) + texcoord.xyxy;
	r2 = tex2D(tex, r1.xy);
	r1 = tex2D(tex, r1.zw);
	r3 = max(r0, r2);
	o = max(r3, r1);

	return o;
}
