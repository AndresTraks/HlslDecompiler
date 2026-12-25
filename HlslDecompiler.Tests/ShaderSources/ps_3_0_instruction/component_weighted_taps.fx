float2 texel;
float4 w;
sampler2D scene : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0.xy = texel.xy + texcoord.xy;
	r0 = tex2D(scene, r0.xy);
	r0 = r0 * w.y;
	r1 = tex2D(scene, texcoord.xy);
	r0 = w.x * r1 + r0;
	r1.xy = texel.xy;
	r1.zw = r1.xy * 2 + texcoord.xy;
	r2 = tex2D(scene, r1.zw);
	r0 = w.z * r2 + r0;
	r1.xy = r1.xy * 3 + texcoord.xy;
	r1 = tex2D(scene, r1.xy);
	o = w.w * r1 + r0;

	return o;
}
