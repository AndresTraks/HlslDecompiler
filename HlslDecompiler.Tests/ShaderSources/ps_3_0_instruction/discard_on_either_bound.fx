float4 bounds;
sampler2D t;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float2 vpos : VPOS;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	r0.xy = -bounds.xy + i.vpos.xy;
	r0.xy = (r0.xy >= 0) ? 0 : 1;
	r0.x = r0.y + r0.x;
	r0 = (-r0.x >= 0) ? -0 : -1;
	clip(r0);
	r0.xy = 0.125 * i.vpos.xy;
	r0.zw = frac(r0.xy);
	r0.xy = -r0.zw + r0.xy;
	r0.x = r0.y + r0.x;
	r0.y = r0.x * 0.5;
	r0.y = frac(abs(r0.y));
	r0.x = (r0.x >= 0) ? r0.y : -r0.y;
	r1 = tex2D(t, i.texcoord.xy);
	r0.x = r0.x + 0.5;
	o = r0.x * r1;

	return o;
}
