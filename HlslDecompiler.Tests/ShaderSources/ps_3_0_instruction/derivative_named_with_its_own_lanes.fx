sampler2D t;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float2 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0.xy = ddx(i.texcoord1.xy);
	r0.zw = r0.xy + r0.xy;
	r1.xy = ddy(i.texcoord1.xy);
	r1.zw = r1.xy + r1.xy;
	r2 = tex2Dgrad(t, i.texcoord.xy, r0.zw, r1.zw);
	r0.zw = i.texcoord.xy + i.texcoord.xy;
	r0 = tex2Dgrad(t, r0.zw, r0.xy, r1.xy);
	o = r0 + r2;

	return o;
}
