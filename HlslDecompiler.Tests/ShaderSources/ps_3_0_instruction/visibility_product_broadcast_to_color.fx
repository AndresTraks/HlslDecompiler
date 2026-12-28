float4 lights[4] : register(c0);
sampler2D tex : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	r0.xy = lights[0].xy + texcoord.xy;
	r0 = tex2D(tex, r0.xy);
	r0.x = 1;
	r0.y = saturate(r0.w * -lights[0].w + r0.x);
	r0.zw = lights[1].xy + texcoord.xy;
	r1 = tex2D(tex, r0.zw);
	r0.z = saturate(r1.w * -lights[1].w + r0.x);
	r0.y = r0.z * r0.y;
	r0.zw = lights[2].xy + texcoord.xy;
	r1 = tex2D(tex, r0.zw);
	r0.z = saturate(r1.w * -lights[2].w + r0.x);
	r0.y = r0.z * r0.y;
	r0.zw = lights[3].xy + texcoord.xy;
	r1 = tex2D(tex, r0.zw);
	r0.x = saturate(r1.w * -lights[3].w + r0.x);
	o = r0.x * r0.y;

	return o;
}
