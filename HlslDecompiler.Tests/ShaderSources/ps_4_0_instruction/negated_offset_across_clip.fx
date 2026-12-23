cbuffer C : register(b0)
{
	float alphaRef;
	float2 texel;
};

SamplerState s;
Texture2D t;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float4 color : COLOR;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	int4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	r0.xy = asint(-(float2(alphaRef, texel.x)));
	r1 = t.Sample(s, i.texcoord.xy);
	r0.x = asint(r1.w * i.color.w + asfloat(r0.x));
	r0.x = (asfloat(r0.x) < 0) ? -1 : 0;
	if (r0.x != 0) discard;
	r0.z = -2147483648;
	r0.xy = asint(asfloat(r0.yz) + i.texcoord.xy);
	r0 = asint(t.Sample(s, asfloat(r0.xy)));
	r0.x = asint(-(r1.w) * i.color.w + asfloat(r0.w));
	r2.xw = texel.xy;
	r2.yz = float2(0, 0);
	r3 = r2 + i.texcoord.xyxy;
	r0.yz = asint(-(r2.zw) + i.texcoord.xy);
	r2 = t.Sample(s, asfloat(r0.yz));
	r0.y = asint(-(r1.w) * i.color.w + r2.w);
	r2 = t.Sample(s, r3.xy);
	r3 = t.Sample(s, r3.zw);
	r0.z = asint(-(r1.w) * i.color.w + r3.w);
	r0.w = asint(-(r1.w) * i.color.w + r2.w);
	r1 = r1 * i.color;
	r0.x = asint(abs(asfloat(r0.x)) + abs(asfloat(r0.w)));
	r0.x = asint(abs(asfloat(r0.z)) + asfloat(r0.x));
	r0.x = asint(abs(asfloat(r0.y)) + asfloat(r0.x));
	r0.x = asint(min(asfloat(r0.x), 1));
	r0.x = asint(-(asfloat(r0.x)) + 1);
	o.xyz = asfloat(r0.xxx) * r1.xyz;
	o.w = r1.w;

	return o;
}
