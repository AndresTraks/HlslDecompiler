float weights[5];
float2 texel;
sampler2D scene : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	float4 r4;
	r0 = tex2D(scene, texcoord.xy);
	r1.x = texel.x;
	r2 = r1.x * float4(1, 0, 2, 0) + texcoord.xyxy;
	r3 = tex2D(scene, r2.xy);
	r2 = tex2D(scene, r2.zw);
	r3 = r3 * weights[1].x;
	r0 = r0 * weights[0].x + r3;
	r3 = r1.x * float4(-1, -0, -2, -0) + texcoord.xyxy;
	r4 = tex2D(scene, r3.xy);
	r3 = tex2D(scene, r3.zw);
	r0 = r4 * weights[1].x + r0;
	r0 = r2 * weights[2].x + r0;
	r0 = r3 * weights[2].x + r0;
	r2 = r1.x * float4(3, 0, 4, 0) + texcoord.xyxy;
	r3 = tex2D(scene, r2.xy);
	r2 = tex2D(scene, r2.zw);
	r0 = r3 * weights[3].x + r0;
	r1 = r1.x * float4(-3, -0, -4, -0) + texcoord.xyxy;
	r3 = tex2D(scene, r1.xy);
	r1 = tex2D(scene, r1.zw);
	r0 = r3 * weights[3].x + r0;
	r0 = r2 * weights[4].x + r0;
	o = r1 * weights[4].x + r0;

	return o;
}
