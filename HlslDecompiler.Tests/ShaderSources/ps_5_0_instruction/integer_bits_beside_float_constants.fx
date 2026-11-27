int selected;
float scale;

float4 main() : SV_Target
{
	float4 o;

	int4 r0;
	int2 r1;
	switch (selected) {
		case 0:
		r0.xy = int2(1065353216, 0);
		r1 = int2(1065353216, 1065353216);
		break;
		case 32:
		r1 = asint(scale + float2(1, 3));
		r0.xy = asint(scale * float2(1, 2));
		break;
		default:
		r0.xy = int2(0, 0);
		r1 = int2(0, 1065353216);
		break;
	}
	o.w = asfloat(r1.y);
	r1.y = (10 < selected) ? -1 : 0;
	r0.zw = asint(asfloat(r0.xy) + float2(0.100000001, 0.100000001));
	o.xy = (r1.yy != 0) ? asfloat(r0.zy) : asfloat(r0.xw);
	r0.x = r1.x;
	r0.y = 0;
	while (true) {
		r0.z = ((uint)r0.y >= 3) ? -1 : 0;
		if (r0.z != 0) break;
		r0.x = asint(scale * 0.0009765625 + asfloat(r0.x));
		r0.y = r0.y + 1;
	}
	o.z = asfloat(r0.x);

	return o;
}
