cbuffer C : register(b0)
{
	int mode;
	float4 tint;
	float threshold;
};

SamplerState s;
Texture2D tex;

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
	r0 = asint(tex.Sample(s, i.texcoord.xy));
	r1 = asfloat(r0.xwyz) * i.color.xwyz;
	switch (mode) {
		case 0:
		o = r1.xzwy;
		return o;
		case 1:
		r1.x = dot(r1.xzw, float3(0.298999995, 0.587000012, 0.114000000));
		o = r1.xxxy;
		return o;
		case 2:
		o = r1.xzwy * tint;
		return o;
		case 3:
		r0.x = asint(asfloat(r0.w) * i.color.w + -(threshold));
		r0.x = (asfloat(r0.x) < 0) ? -1 : 0;
		if (r0.x != 0) discard;
		o = r1.xzwy;
		return o;
		default:
		o = r1.xzwy * float4(-1, -1, -1, 1) + float4(1, 1, 1, 0);
		return o;
	}

	return o;
}
