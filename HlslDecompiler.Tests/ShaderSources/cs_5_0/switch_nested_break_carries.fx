cbuffer C : register(b0)
{
	int mode;
};

RWStructuredBuffer<float> outbuf : register(u0);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int t0 = 0;
	float t1 = 0;
	while (t0 < 8) {
		float t2;
		switch (mode) {
			case 0:
				t2 = t1 + (float)t0;
				break;
			case 1:
				t2 = t1 + 100;
				break;
			case 2:
				if (t0 > 4) {
					t2 = t1;
					break;
				}
				t2 = t1 + 200;
				break;
			default:
				t2 = t1;
				break;
		}
		if ((t0 & 1) != 0) {
			t0 = t0 + 1;
			t1 = t2;
			continue;
		}
		t0 = t0 + 1;
		t1 = t2;
	}
	outbuf[sv_dispatchthreadid.x] = t1;
}
