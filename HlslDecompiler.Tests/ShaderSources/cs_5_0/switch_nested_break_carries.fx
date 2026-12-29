cbuffer C : register(b0)
{
	int mode;
};

RWStructuredBuffer<float> outbuf : register(u0);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = 0;
	[loop]
	for (int i = 0; i < 8; i++) {
		float t2;
		switch (mode) {
			case 0:
				t2 = t0 + (float)i;
				break;
			case 1:
				t2 = t0 + 100;
				break;
			case 2:
				if (i > 4) {
					t2 = t0;
					break;
				}
				t2 = t0 + 200;
				break;
			default:
				t2 = t0;
				break;
		}
		if ((i & 1) != 0) {
			t0 = t2;
			continue;
		}
		t0 = t2;
	}
	outbuf[sv_dispatchthreadid.x] = t0;
}
