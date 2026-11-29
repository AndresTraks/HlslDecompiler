uint c;
uint d;
float e;

RWBuffer<float> u : register(u1);

float main() : SV_Target
{
	float o;

	int2 r0;
	r0.x = (c == 0) ? -1 : 0;
	if (c == 0) {
		u[1] = float4(1, 1, 1, 1);
		r0.y = 1097859072;
	} else {
		r0.y = asint(e);
	}
	if (d != 0) {
		u[2] = float4(1, 1, 1, 1);
		r0.x = -1;
	}
	o = (r0.x != 0) ? asfloat(r0.y) : 2;

	return o;
}
