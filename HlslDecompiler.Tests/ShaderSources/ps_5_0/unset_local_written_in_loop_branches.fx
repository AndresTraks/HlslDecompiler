uint c;
uint d;

RWBuffer<float> u : register(u1);

float main() : SV_Target
{
	float t0 = 0;
	[loop]
	for (uint i = 0; i < 4; i++) {
		float t2;
		bool t3 = i == c;
		if (t3) {
			u[1] = 1;
			t2 = 15;
		}
		if (i == d) {
			u[2] = 1;
			t2 = 30;
			t3 = true;
		}
		t0 += t3 ? asfloat(t2) : 2;
	}
	return t0;
}
