float weights[9];
float2 texel;
sampler2D scene : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	r0.xy = -texel.xy + texcoord.xy;
	r0 = tex2D(scene, r0.xy);
	r1.xy = texel.xy;
	r2 = r1.xyxy * float4(0, -1, 1, -1) + texcoord.xyxy;
	r3 = tex2D(scene, r2.xy);
	r2 = tex2D(scene, r2.zw);
	r3 = r3 * weights[1].x;
	r0 = r0 * weights[0].x + r3;
	r0 = r2 * weights[2].x + r0;
	r2 = r1.xyxy * float4(-1, 0, 1, 0) + texcoord.xyxy;
	r3 = tex2D(scene, r2.xy);
	r2 = tex2D(scene, r2.zw);
	r0 = r3 * weights[3].x + r0;
	r3 = tex2D(scene, texcoord.xy);
	r0 = r3 * weights[4].x + r0;
	r0 = r2 * weights[5].x + r0;
	r1 = r1.xyxy * float4(-1, 1, 0, 1) + texcoord.xyxy;
	r2 = tex2D(scene, r1.xy);
	r1 = tex2D(scene, r1.zw);
	r0 = r2 * weights[6].x + r0;
	r0 = r1 * weights[7].x + r0;
	r1.xy = texel.xy + texcoord.xy;
	r1 = tex2D(scene, r1.xy);
	o = r1 * weights[8].x + r0;

	return o;
}
