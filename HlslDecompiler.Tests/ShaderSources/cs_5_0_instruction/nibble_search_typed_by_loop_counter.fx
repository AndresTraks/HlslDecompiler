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
	int4 r0;
	int4 r1;
	r0.x = (sv_dispatchthreadid.x >= n) ? -1 : 0;
	if (r0.x != 0) {
		return;
	}
	r0.x = inp[sv_dispatchthreadid.x];
	r0.yz = int2(-1, 0);
	while (true) {
		r0.w = ((uint)r0.z >= 32) ? -1 : 0;
		if (r0.w != 0) break;
		r0.w = (uint)r0.x >> r0.z;
		r0.w = r0.w & 15;
		r1.x = r0.z << 2;
		r1.y = r0.y;
		r1.z = 0;
		while (true) {
			r1.w = ((uint)r1.z >= 4) ? -1 : 0;
			if (r1.w != 0) break;
			r1.w = r1.z + target;
			r1.w = (r0.w == r1.w) ? -1 : 0;
			if (r1.w != 0) {
				r1.w = r1.z + r1.x;
				r1.y = r1.w;
				break;
			}
			r1.z = r1.z + 1;
		}
		r0.w = (r1.y != -1) ? -1 : 0;
		if (r0.w != 0) {
			r0.y = r1.y;
			break;
		}
		r0.z = r0.z + 1;
		r0.y = r1.y;
	}
	r0.x = (r0.y == -1) ? -1 : 0;
	if (r0.x != 0) {
		return;
	}
	outp[sv_dispatchthreadid.x] = r0.y;
}
