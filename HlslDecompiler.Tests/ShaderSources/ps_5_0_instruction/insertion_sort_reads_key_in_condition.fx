cbuffer C : register(b0)
{
	int count;
};

SamplerState s;
Texture2D t;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	int4 r0;
	int4 r1;
	float4 x0[8];
	r0.x = asint(t.SampleLevel(s, texcoord.xy, 0).x);
	x0[0].x = asfloat(r0.x);
	r0 = asint(texcoord.xyxy + float4(0.00999999978, 0, 0.0199999996, 0));
	r0.x = asint(t.SampleLevel(s, asfloat(r0.xy), 0).x);
	x0[1].x = asfloat(r0.x);
	r0.x = asint(t.SampleLevel(s, asfloat(r0.zw), 0).x);
	x0[2].x = asfloat(r0.x);
	r0 = asint(texcoord.xyxy + float4(0.0299999993, 0, 0.0399999991, 0));
	r0.x = asint(t.SampleLevel(s, asfloat(r0.xy), 0).x);
	x0[3].x = asfloat(r0.x);
	r0.x = asint(t.SampleLevel(s, asfloat(r0.zw), 0).x);
	x0[4].x = asfloat(r0.x);
	r0 = asint(texcoord.xyxy + float4(0.0499999970, 0, 0.0599999987, 0));
	r0.x = asint(t.SampleLevel(s, asfloat(r0.xy), 0).x);
	x0[5].x = asfloat(r0.x);
	r0.x = asint(t.SampleLevel(s, asfloat(r0.zw), 0).x);
	x0[6].x = asfloat(r0.x);
	r0.xy = asint(texcoord.xy + float2(0.0700000003, 0));
	r0.x = asint(t.SampleLevel(s, asfloat(r0.xy), 0).x);
	x0[7].x = asfloat(r0.x);
	r0.x = 1;
	while (true) {
		r0.z = (r0.x >= 8) ? -1 : 0;
		if (r0.z != 0) break;
		r0.z = asint(x0[r0.x].x);
		r0.xy = r0.xx + int2(1, -1);
		r1.x = r0.y;
		while (true) {
			r0.w = (r1.x >= 0) ? -1 : 0;
			r1.z = asint(x0[r1.x].x);
			r1.w = (asfloat(r0.z) < asfloat(r1.z)) ? -1 : 0;
			r0.w = r0.w & r1.w;
			if (r0.w == 0) break;
			r1.xy = r1.xx + int2(-1, 1);
			x0[r1.y].x = asfloat(r1.z);
		}
		r0.y = r1.x + 1;
		x0[r0.y].x = asfloat(r0.z);
	}
	o.x = x0[3].x;
	o.y = x0[4].x;
	r0.x = count & 7;
	o.z = x0[r0.x].x;
	r0.x = asint(x0[0].x);
	r0.y = asint(x0[7].x);
	r0.x = asint(asfloat(r0.y) + asfloat(r0.x));
	o.w = asfloat(r0.x) * 0.5;

	return o;
}
