cbuffer C : register(b0)
{
	uint n;
	uint target;
};

StructuredBuffer<uint> inp : register(t0);
RWStructuredBuffer<uint> outp : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	if (sv_dispatchthreadid.x >= n) return;
	uint t0 = inp[sv_dispatchthreadid.x];
	uint t1 = -1;
	[loop]
	for (uint i = 0; i < 32; i++) {
		uint t3 = i * 4;
		uint t4 = (t0 >> i) & 15;
		[loop]
		for (uint j = 0; j < 4; j++) {
			if (t4 == j + target) {
				t1 = t3 + j;
				break;
			}
		}
		if (t1 != 0xffffffff) {
			break;
		}
	}
	if (t1 == 0xffffffff) return;
	outp[sv_dispatchthreadid.x] = t1;
}
