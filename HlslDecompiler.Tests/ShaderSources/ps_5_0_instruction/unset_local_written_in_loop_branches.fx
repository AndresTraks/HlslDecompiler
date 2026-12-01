uint c;
uint d;

RWBuffer<float> u : register(u1);

float main() : SV_Target
{
	float o;

	int3 r0;
	int3 r1;
	r0.xy = int2(0, 0);
	while (true) {
		r0.z = ((uint)r0.y >= 4) ? -1 : 0;
		if (r0.z != 0) break;
		r1.yz = (r0.yy == int2(c, d)) ? -1 : 0;
		if (r1.y != 0) {
			u[1] = float4(1, 1, 1, 1);
			r1.x = 1097859072;
		}
		if (r1.z != 0) {
			u[2] = float4(1, 1, 1, 1);
			r1.xy = int2(1106247680, -1);
		}
		r0.z = (r1.y != 0) ? r1.x : 1073741824;
		r0.x = asint(asfloat(r0.z) + asfloat(r0.x));
		r0.y = r0.y + 1;
	}
	o = asfloat(r0.x);

	return o;
}
