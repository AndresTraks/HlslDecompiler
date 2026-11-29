uint c;
uint d;
float e;

RWBuffer<float> u : register(u1);

float main() : SV_Target
{
	bool t0 = c == 0;
	float t1;
	if (c == 0) {
		u[1] = 1;
		t1 = 15;
	} else {
		t1 = e;
	}
	if (d != 0) {
		u[2] = 1;
		t0 = true;
	}
	return t0 ? t1 : 2;
}
