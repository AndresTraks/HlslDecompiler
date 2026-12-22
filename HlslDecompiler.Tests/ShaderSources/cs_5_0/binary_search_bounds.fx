cbuffer C : register(b0)
{
	uint count;
	float target;
};

StructuredBuffer<float> keys : register(t0);
RWStructuredBuffer<uint> result : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = (float)sv_dispatchthreadid.x + target;
	uint t1 = count;
	uint t2 = 0;
	while (t2 < t1) {
		uint t3 = t1 + t2 >> 1;
		float t4 = keys[t3];
		if (t4 < t0) {
			t2 = t3 + 1;
		} else {
			t1 = t3;
		}
	}
	result[sv_dispatchthreadid.x] = t2;
}
