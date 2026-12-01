uint c;
uint d;

RWBuffer<float> u : register(u1);

float main() : SV_Target
{
	float t0 = 0;
	for (uint t1 = 0; t1 < 4; t1 = t1 + 1) {
		float t2 = 0;
		bool t3 = t1 == c;
		if (t3) {
			u[1] = 1;
			t2 = 15;
		}
		if (t1 == d) {
			u[2] = 1;
			t2 = 30;
			t3 = true;
		}
		t0 = t0 + (t3 ? asfloat(t2) : 2);
	}
	return t0;
}
